using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class MatchService(IRepository repository, ICurrentUserService currentUser, TimeProvider clock)
    : BaseRepository(repository), IMatchService
{
    public async Task<ApiResponse<PaginatedResponse<MatchListItemDto>>> SearchAsync(MatchFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return ApiResponse<PaginatedResponse<MatchListItemDto>>.Ok(await ReadPageAsync(filter.Pending, filter, ct));
    }

    public async Task<MatchToDoDto> ListToDoAsync(int count, CancellationToken ct)
    {
        if (!currentUser.Has(Permission.ReviewMatches))
        {
            return new MatchToDoDto(0, []);
        }

        var page = await ReadPageAsync(isPending: true, new PageRequest(0, count), ct);
        return new MatchToDoDto(page.Meta.Total, page.Data);
    }

    public async Task<ApiResponse<MatchDetailDto>> GetAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Query<MatchProposal>().Where(p => p.Id == id).Select(MatchExtensions.ToListItem).SingleOrDefaultAsync(ct) is not { } item)
        {
            return Fail(MatchErrorCodes.NotFound);
        }

        var facts = await Repository.Query<MatchProposal>()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                Compared = new ComparedCaseDto(
                    p.Case.Origin,
                    p.Case.AdmissionDate,
                    p.Case.DeathOrDepositDate,
                    p.Case.DescriptiveSigns,
                    Repository.Query<Establishment>().Where(e => e.Id == p.EstablishmentId).Select(e => e.City).Single()),
                p.SearchRequestId,
                p.SearchRequest.Relationship,
                p.SearchRequest.ErasedAt,
                p.Criteria,
                DecidedBy = Repository.Query<User>().Where(u => u.Id == p.DecidedBy).Select(u => u.Name).FirstOrDefault(),
                p.DecidedAt,
                p.Comment,
            })
            .SingleAsync(ct);

        // La description ne sert qu'à examiner cette piste (RG-23) : elle disparaît avec elle.
        var isShown = facts.ErasedAt is null && item.Status is not (MatchStatus.Expired or MatchStatus.Dismissed);
        var person = isShown
            ? await Repository.Query<SearchRequest>().Where(s => s.Id == facts.SearchRequestId).Select(SearchExtensions.ToPerson).SingleAsync(ct)
            : null;
        return ApiResponse<MatchDetailDto>.Ok(new MatchDetailDto(
            item.Id,
            item.Case,
            facts.Compared,
            item.SearchReference,
            isShown ? facts.Relationship : null,
            person,
            item.Score,
            facts.Criteria,
            item.Status,
            isShown && item.Status is MatchStatus.Plausible or MatchStatus.Confirmed,
            facts.DecidedBy,
            facts.DecidedAt,
            facts.Comment,
            item.CreatedAt));
    }

    public Task<ApiResponse<MatchDetailDto>> AcceptAsync(Guid id, CancellationToken ct) => DecideAsync(
        id,
        MatchStatus.Plausible,
        comment: null,
        proposal =>
        {
            Repository.Add(new Feedback
            {
                CaseId = proposal.CaseId,
                MatchProposalId = proposal.Id,
                Channel = FeedbackChannel.Match,
                Summary = $"Demande de recherche {proposal.SearchRequest.Reference} jugée plausible.",
                FollowUp = FollowUp.CallBack,
                Status = FeedbackStatus.ToVerify,
            });
            return Task.CompletedTask;
        },
        ct);

    public Task<ApiResponse<MatchDetailDto>> ConfirmAsync(Guid id, CancellationToken ct) => DecideAsync(
        id,
        MatchStatus.Confirmed,
        comment: null,
        async proposal =>
        {
            var search = proposal.SearchRequest;
            search.Status = SearchStatus.Resolved;
            search.NextAnalysisAt = null;
            search.EndedAt = clock.GetUtcNow();
            await ConcludeAsync(proposal.Id, FeedbackStatus.Conclusive, ct);
        },
        ct);

    public Task<ApiResponse<MatchDetailDto>> DismissAsync(Guid id, string? comment, CancellationToken ct) => DecideAsync(
        id, MatchStatus.Dismissed, Text.TrimToNull(comment), proposal => ConcludeAsync(proposal.Id, FeedbackStatus.Inconclusive, ct), ct);

    public async Task<ApiResponse<CallerContactDto>> ViewContactAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Query<MatchProposal>()
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    p.EstablishmentId,
                    p.Status,
                    IsOpen = p.Status == MatchStatus.Confirmed || Repository.Query<MatchProposal>().StillOpen().Any(o => o.Id == p.Id),
                    p.SearchRequest.RequesterName,
                    p.SearchRequest.RequesterPhone,
                })
                .SingleOrDefaultAsync(ct) is not { } found)
        {
            return ApiResponse<CallerContactDto>.Fail(MatchErrorCodes.NotFound);
        }

        if (found.Status is not (MatchStatus.Plausible or MatchStatus.Confirmed))
        {
            return ApiResponse<CallerContactDto>.Fail(MatchErrorCodes.ContactHidden);
        }

        if (!found.IsOpen)
        {
            return ApiResponse<CallerContactDto>.Fail(MatchErrorCodes.Expired);
        }

        Repository.Add(new AuditLogEntry
        {
            OccurredAt = clock.GetUtcNow(),
            ActorType = currentUser.ActorType,
            ActorId = currentUser.ActorId,
            EstablishmentId = found.EstablishmentId,
            EntityType = nameof(MatchProposal),
            EntityId = id,
            Action = AuditAction.ContactViewed,
            Changes = [],
        });

        // Sans trace, pas de coordonnées.
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<CallerContactDto>.Ok(new CallerContactDto(found.RequesterName, found.RequesterPhone))
            : ApiResponse<CallerContactDto>.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse> ReportAsync(Guid id, string comment, CancellationToken ct)
    {
        if (Text.TrimToNull(comment) is not { } text)
        {
            return ApiResponse.Fail(CommonErrorCodes.InvalidRequest);
        }

        if (await Repository.Query<MatchProposal>().Where(p => p.Id == id).Select(p => (Guid?)p.SearchRequestId).SingleOrDefaultAsync(ct) is not { } search)
        {
            return ApiResponse.Fail(MatchErrorCodes.NotFound);
        }

        Repository.Add(new SearchReport
        {
            SearchRequestId = search,
            Kind = SearchReportKind.Establishment,
            EstablishmentId = currentUser.EstablishmentId,
            Comment = text,
        });
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    private static ApiResponse<MatchDetailDto> Fail(string code) => ApiResponse<MatchDetailDto>.Fail(code);

    private static bool IsAllowed(MatchStatus from, MatchStatus to) => to switch
    {
        MatchStatus.Plausible => from == MatchStatus.Proposed,
        MatchStatus.Confirmed => from == MatchStatus.Plausible,
        _ => from is MatchStatus.Proposed or MatchStatus.Plausible,
    };

    private Task<PaginatedResponse<MatchListItemDto>> ReadPageAsync(bool isPending, PageRequest request, CancellationToken ct)
    {
        var proposals = Repository.Query<MatchProposal>();

        // À examiner : la plus forte d'abord. Sinon, la plus récente.
        var sorted = isPending
            ? proposals.Pending().OrderByDescending(p => p.Score).ThenBy(p => p.CreatedAt).ThenBy(p => p.Id)
            : proposals.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id);
        return sorted.Select(MatchExtensions.ToListItem).PaginateAsync(request, ct);
    }

    private async Task<ApiResponse<MatchDetailDto>> DecideAsync(
        Guid id, MatchStatus status, string? comment, Func<MatchProposal, Task> apply, CancellationToken ct)
    {
        if (await Repository.Track<MatchProposal>()
                .Include(p => p.SearchRequest)
                .Include(p => p.Case)
                .SingleOrDefaultAsync(p => p.Id == id, ct) is not { } proposal)
        {
            return Fail(MatchErrorCodes.NotFound);
        }

        // Demande renvoyée après une réponse perdue : elle a déjà abouti.
        if (proposal.Status == status && proposal.DecidedBy == currentUser.AccountId)
        {
            return await GetAsync(id, ct);
        }

        if (!IsAllowed(proposal.Status, status))
        {
            return Fail(MatchErrorCodes.AlreadyDecided);
        }

        if (proposal.SearchRequest.Status is not (SearchStatus.Active or SearchStatus.Exhausted) || proposal.Case.Stage == CaseStage.Closed)
        {
            return Fail(MatchErrorCodes.Expired);
        }

        proposal.Status = status;
        proposal.DecidedBy = currentUser.AccountId;
        proposal.DecidedAt = clock.GetUtcNow();
        proposal.Comment = comment;
        await apply(proposal);

        // Le jeton de la demande départage deux établissements qui confirment en même temps.
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? await GetAsync(id, ct) : Fail(MatchErrorCodes.AlreadyDecided);
    }

    private async Task ConcludeAsync(Guid proposalId, FeedbackStatus status, CancellationToken ct)
    {
        if (await Repository.Track<Feedback>().SingleOrDefaultAsync(f => f.MatchProposalId == proposalId, ct) is { } feedback)
        {
            feedback.Status = status;
        }
    }
}
