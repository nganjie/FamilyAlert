using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

/// <summary>
/// Compare les demandes actives aux dossiers ouverts de tous les établissements. Seuls les champs comparés sont lus, et
/// une piste est écrite dans le périmètre de l'établissement du dossier.
/// </summary>
public sealed class MatchingService(
    IRepository repository, IEstablishmentScope scope, INotificationService notifications, TimeProvider clock)
    : BaseRepository(repository), IMatchingService
{
    private const int BatchSize = 100;

    /// <summary>Une fiche s'enregistre pendant la saisie : on attend qu'elle se stabilise.</summary>
    private static readonly TimeSpan CaseSettling = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ReminderLead = TimeSpan.FromDays(7);
    private static readonly TimeSpan UnconfirmedLifetime = TimeSpan.FromDays(1);
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(2);
    private static readonly TimeSpan Retention = TimeSpan.FromDays(90);

    public async Task RunDueAsync(CancellationToken ct)
    {
        var settings = await MatchingRules.ReadAsync(Repository, ct);
        await AnalyzeDueAsync(settings, ct);
        await CompareRecentCasesAsync(settings, ct);
        await EraseAsync(ct);
    }

    private async Task AnalyzeDueAsync(MatchingSettingsDto settings, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var due = await Repository.Query<SearchRequest>().Due(now).OrderBy(s => s.NextAnalysisAt).ThenBy(s => s.Id).Select(s => s.Id).ToListAsync(ct);
        if (due.Count == 0)
        {
            return;
        }

        var cases = await ReadCasesAsync(OpenCases(), ct);
        foreach (var id in due)
        {
            await AnalyzeAsync(id, cases, settings, ct);
        }
    }

    private async Task AnalyzeAsync(Guid id, List<ComparableCase> cases, MatchingSettingsDto settings, CancellationToken ct)
    {
        var (_, person, version) = await Repository.Query<SearchRequest>()
            .Where(s => s.Id == id)
            .Select(SearchExtensions.ToComparable)
            .SingleAsync(ct);
        var known = await Repository.QueryAcrossEstablishments<MatchProposal>()
            .Where(p => p.SearchRequestId == id)
            .Select(p => new { p.Id, p.CaseId, p.EstablishmentId, p.Status, p.Score })
            .ToDictionaryAsync(p => p.CaseId, ct);
        var today = CameroonTime.Today(clock);
        var scores = cases
            .Select(c => (Case: c, Result: MatchScorer.Compare(person, c, today)))
            .Where(x => x.Result is not null)
            .Select(x => (x.Case, Result: x.Result!))
            .ToList();

        // Une description complétée change aussi les pistes que personne n'a encore examinées.
        foreach (var (candidate, result) in scores)
        {
            if (known.TryGetValue(candidate.Id, out var proposal) && proposal.Status == MatchStatus.Proposed && proposal.Score != result.Score)
            {
                await scope.RunAsync(proposal.EstablishmentId, () => RefreshAsync(proposal.Id, result, ct));
            }
        }

        // Un établissement reçoit au plus une piste par demande et par analyse (DA-03 §11.4).
        var best = scores
            .Where(x => x.Result.Score >= settings.Threshold && !known.ContainsKey(x.Case.Id))
            .OrderByDescending(x => x.Result.Score)
            .ThenBy(x => x.Case.Id)
            .DistinctBy(x => x.Case.EstablishmentId)
            .Take(settings.ProposalsPerAnalysis);
        foreach (var (candidate, result) in best)
        {
            await ProposeAsync(id, candidate, result, ct);
        }

        await PlanNextAsync(id, version, settings, ct);
    }

    /// <summary>Si la demande a changé pendant l'analyse, rien n'est enregistré : elle reste à analyser.</summary>
    private async Task PlanNextAsync(Guid id, uint version, MatchingSettingsDto settings, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var search = await Repository.Track<SearchRequest>().SingleAsync(s => s.Id == id, ct);
        if (search.Version != version || search.Status != SearchStatus.Active)
        {
            return;
        }

        search.NeedsAnalysis = false;
        search.LastAnalyzedAt = now;
        if (search.NextAnalysisAt <= now)
        {
            search.Attempts++;
            if (search.Attempts >= settings.AnalysisDays.Count)
            {
                search.Status = SearchStatus.Exhausted;
                search.NextAnalysisAt = null;
                search.EndedAt = now;
                AddMessage(id, SearchMessageSubject.Exhausted, now);
            }
            else
            {
                // Après une panne, une relance manquée ne fait pas partir toutes les autres d'un coup.
                var next = search.ActivatedAt!.Value.AddDays(settings.AnalysisDays[search.Attempts]);
                search.NextAnalysisAt = next > now ? next : now.AddDays(1);
                if (search.Attempts == settings.AnalysisDays.Count - 1 && search.NextAnalysisAt - ReminderLead > now)
                {
                    AddMessage(id, SearchMessageSubject.EndingSoon, search.NextAnalysisAt.Value - ReminderLead);
                }
            }
        }

        await Repository.SaveAsync(ct);
    }

    private void AddMessage(Guid searchId, SearchMessageSubject subject, DateTimeOffset at)
        => Repository.Add(new SearchMessage { SearchRequestId = searchId, Subject = subject, NextAttemptAt = at });

    /// <summary>Un dossier nouveau ou modifié n'attend pas la prochaine relance, et ne consomme pas de tentative.</summary>
    private async Task CompareRecentCasesAsync(MatchingSettingsDto settings, CancellationToken ct)
    {
        var until = clock.GetUtcNow() - CaseSettling;
        if (await Repository.Track<MatchingCursor>().SingleOrDefaultAsync(ct) is not { } cursor)
        {
            Repository.Add(new MatchingCursor { Id = MatchingCursor.SingleId, CasesUntil = until });
            await Repository.SaveAsync(ct);
            return;
        }

        var from = cursor.CasesUntil;
        var latest = await Repository.QueryAcrossEstablishments<Case>()
            .Where(c => c.UpdatedAt > from && c.UpdatedAt <= until)
            .MaxAsync(c => (DateTimeOffset?)c.UpdatedAt, ct);
        if (latest is null)
        {
            return;
        }

        var cases = await ReadCasesAsync(OpenCases().Where(c => c.UpdatedAt > from && c.UpdatedAt <= latest), ct);
        if (cases.Count > 0)
        {
            await CompareAsync(cases, settings, ct);
        }

        cursor.CasesUntil = latest.Value;
        await Repository.SaveAsync(ct);
    }

    private async Task CompareAsync(List<ComparableCase> cases, MatchingSettingsDto settings, CancellationToken ct)
    {
        // Une demande jamais analysée le sera sur tous les dossiers.
        var searches = await Repository.Query<SearchRequest>()
            .Where(s => s.Status == SearchStatus.Active && s.LastAnalyzedAt != null)
            .Select(SearchExtensions.ToComparable)
            .ToListAsync(ct);
        var caseIds = cases.ConvertAll(c => c.Id);
        var known = (await Repository.QueryAcrossEstablishments<MatchProposal>()
                .Where(p => caseIds.Contains(p.CaseId))
                .Select(p => new { p.SearchRequestId, p.CaseId })
                .ToListAsync(ct))
            .Select(p => (p.SearchRequestId, p.CaseId))
            .ToHashSet();
        var today = CameroonTime.Today(clock);
        var found = cases
            .SelectMany(c => searches
                .Where(s => !known.Contains((s.Id, c.Id)))
                .Select(s => (Search: s.Id, Case: c, Result: MatchScorer.Compare(s.Person, c, today)))
                .Where(x => x.Result is not null && x.Result.Score >= settings.Threshold)
                .OrderByDescending(x => x.Result!.Score)
                .ThenBy(x => x.Search)
                .Take(settings.ProposalsPerAnalysis))
            .OrderByDescending(x => x.Result!.Score)
            .DistinctBy(x => (x.Search, x.Case.EstablishmentId))
            .ToList();
        foreach (var (search, candidate, result) in found)
        {
            await ProposeAsync(search, candidate, result!, ct);
        }
    }

    /// <summary>Si la même piste vient d'être créée ailleurs, l'enregistrement échoue sans rien changer.</summary>
    private Task<bool> ProposeAsync(Guid searchId, ComparableCase candidate, MatchScore result, CancellationToken ct)
        => scope.RunAsync(candidate.EstablishmentId, async () =>
        {
            var proposal = new MatchProposal
            {
                SearchRequestId = searchId,
                CaseId = candidate.Id,
                Score = result.Score,
                Criteria = result.Criteria,
            };
            Repository.Add(proposal);
            await notifications.PrepareMatchAsync(proposal, ct);
            return await Repository.SaveAsync(ct) == SaveOutcome.Saved;
        });

    private async Task<bool> RefreshAsync(Guid proposalId, MatchScore result, CancellationToken ct)
    {
        var proposal = await Repository.Track<MatchProposal>().SingleAsync(p => p.Id == proposalId, ct);
        proposal.Score = result.Score;
        proposal.Criteria = result.Criteria;
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved;
    }

    /// <summary>Publiés ou non (D-10 de DA-00), dans un établissement actif.</summary>
    private IQueryable<Case> OpenCases()
    {
        var active = Repository.Query<Establishment>().Where(e => e.Status == EstablishmentStatus.Active);
        return Repository.QueryAcrossEstablishments<Case>()
            .Where(c => c.Stage != CaseStage.Closed && active.Any(e => e.Id == c.EstablishmentId));
    }

    private Task<List<ComparableCase>> ReadCasesAsync(IQueryable<Case> cases, CancellationToken ct)
        => cases
            .Join(
                Repository.Query<Establishment>(),
                c => c.EstablishmentId,
                e => e.Id,
                (c, e) => new ComparableCase(
                    c.Id,
                    c.EstablishmentId,
                    c.CaseType.Family,
                    c.FullName,
                    c.Nickname,
                    c.Sex,
                    c.AgeFrom,
                    c.AgeTo,
                    c.BirthDate,
                    c.Origin,
                    c.AdmissionDate,
                    c.DeathOrDepositDate,
                    c.DescriptiveSigns,
                    e.City,
                    e.Region))
            .ToListAsync(ct);

    /// <summary>Aucune donnée d'une demande ne reste au-delà de sa durée (RC-09).</summary>
    private async Task EraseAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var (unconfirmedBefore, tokensBefore, endedBefore) = (now - UnconfirmedLifetime, now - TokenLifetime, now - Retention);
        var unconfirmed = await Repository.Track<SearchRequest>()
            .Where(s => s.Status == SearchStatus.Unconfirmed && s.CreatedAt < unconfirmedBefore)
            .OrderBy(s => s.CreatedAt).Take(BatchSize).ToListAsync(ct);
        var tokens = await Repository.Track<SearchToken>()
            .Where(t => t.IssuedAt < tokensBefore && t.SearchRequest.Status != SearchStatus.Unconfirmed)
            .OrderBy(t => t.IssuedAt).Take(BatchSize).ToListAsync(ct);
        var ended = await Repository.Track<SearchRequest>()
            .Where(s => s.EndedAt < endedBefore && s.ErasedAt == null)
            .OrderBy(s => s.EndedAt).Take(BatchSize).ToListAsync(ct);
        if (unconfirmed.Count + tokens.Count + ended.Count == 0)
        {
            return;
        }

        unconfirmed.ForEach(Repository.Remove);
        tokens.ForEach(Repository.Remove);
        foreach (var search in ended)
        {
            search.RequesterName = null;
            search.RequesterPhone = null;
            search.FullName = null;
            search.Nickname = null;
            search.Sex = null;
            search.Age = null;
            search.Origin = null;
            search.LastNewsDate = null;
            search.LastCity = null;
            search.LastRegion = null;
            search.DescriptiveSigns = null;
            search.DisableComment = null;
            search.ErasedAt = now;
        }

        await Repository.SaveAsync(ct);
    }
}
