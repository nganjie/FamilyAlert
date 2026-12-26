using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

/// <summary>Des pistes, il ne lit que des nombres.</summary>
public sealed class SearchModerationService(IRepository repository, NotificationSignal signal, TimeProvider clock)
    : BaseRepository(repository), ISearchModerationService
{
    public async Task<ApiResponse<PaginatedResponse<SearchListItemDto>>> SearchAsync(SearchFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = Confirmed();
        if (filter.Status is { } status)
        {
            query = query.Where(s => s.Status == status);
        }

        if (filter.Reported)
        {
            query = query.Where(s => s.Reports.Any(r => r.HandledAt == null));
        }

        if (Text.TrimToNull(filter.Q)?.ToUpperInvariant() is { } reference)
        {
            query = query.Where(s => s.Reference!.Contains(reference));
        }

        return ApiResponse<PaginatedResponse<SearchListItemDto>>.Ok(await query
            .OrderByDescending(s => s.CreatedAt)
            .ThenByDescending(s => s.Id)
            .Select(s => new SearchListItemDto(
                s.Id, s.Reference!, s.Status, s.Attempts, s.NextAnalysisAt, s.Reports.Count(r => r.HandledAt == null), s.CreatedAt))
            .PaginateAsync(filter, ct));
    }

    public async Task<ApiResponse<SearchDetailDto>> GetAsync(Guid id, CancellationToken ct)
    {
        if (await Confirmed().SingleOrDefaultAsync(s => s.Id == id, ct) is not { } search)
        {
            return Fail(SearchErrorCodes.NotFound);
        }

        var reports = await Repository.Query<SearchReport>()
            .Where(r => r.SearchRequestId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new SearchReportDto(
                r.Kind, r.Establishment == null ? null : r.Establishment.Name, r.Comment, r.CreatedAt, r.HandledAt != null))
            .ToListAsync(ct);
        return ApiResponse<SearchDetailDto>.Ok(new SearchDetailDto(
            id,
            search.Reference!,
            search.Status,
            await Repository.Query<SearchRequest>().Where(s => s.Id == id).Select(SearchExtensions.ToPerson).SingleAsync(ct),
            search.Relationship,
            search.Attempts,
            search.LastAnalyzedAt,
            search.NextAnalysisAt,
            search.RequesterPhone is { } phone ? await Confirmed().CountAsync(s => s.RequesterPhone == phone && s.Id != id, ct) : 0,
            await Repository.QueryAcrossEstablishments<MatchProposal>().CountAsync(p => p.SearchRequestId == id, ct),
            search.DisableReason,
            search.DisableComment,
            reports,
            search.CreatedAt,
            search.EndedAt));
    }

    public async Task<ApiResponse<SearchDetailDto>> DisableAsync(Guid id, DisableSearchRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var comment = Text.TrimToNull(request.Comment);
        if (request.Reason == DisableReason.Other && comment is null)
        {
            return Fail(SearchErrorCodes.CommentRequired);
        }

        if (await Repository.Track<SearchRequest>().SingleOrDefaultAsync(s => s.Id == id && s.Status != SearchStatus.Unconfirmed, ct) is not { } search)
        {
            return Fail(SearchErrorCodes.NotFound);
        }

        if (search.Status is not (SearchStatus.Active or SearchStatus.Exhausted))
        {
            return Fail(SearchErrorCodes.Closed);
        }

        var now = clock.GetUtcNow();
        search.Status = SearchStatus.Disabled;
        search.DisableReason = request.Reason;
        search.DisableComment = comment;
        search.NextAnalysisAt = null;
        search.EndedAt = now;
        Repository.Add(new SearchMessage { SearchRequestId = id, Subject = SearchMessageSubject.Disabled, NextAttemptAt = now });
        await HandleReportsAsync(id, now, ct);
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return Fail(CommonErrorCodes.ConcurrentUpdate);
        }

        signal.Raise();
        return await GetAsync(id, ct);
    }

    public async Task<ApiResponse<SearchDetailDto>> ClearReportsAsync(Guid id, CancellationToken ct)
    {
        await HandleReportsAsync(id, clock.GetUtcNow(), ct);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? await GetAsync(id, ct) : Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<SearchOverviewDto>> GetOverviewAsync(CancellationToken ct)
    {
        var proposals = Repository.QueryAcrossEstablishments<MatchProposal>();
        return ApiResponse<SearchOverviewDto>.Ok(new SearchOverviewDto(
            await Confirmed().CountAsync(s => s.Status == SearchStatus.Active, ct),
            await Confirmed().CountAsync(s => s.Status == SearchStatus.Resolved, ct),
            await Confirmed().CountAsync(s => s.Reports.Any(r => r.HandledAt == null), ct),
            await proposals.CountAsync(ct),
            await proposals.CountAsync(p => p.Status != MatchStatus.Proposed, ct),
            await proposals.CountAsync(p => p.Status == MatchStatus.Plausible || p.Status == MatchStatus.Confirmed, ct),
            await MatchingRules.ReadAsync(Repository, ct)));
    }

    public async Task<ApiResponse<SearchOverviewDto>> SaveSettingsAsync(MatchingSettingsDto request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!MatchingRules.IsValid(request))
        {
            return ApiResponse<SearchOverviewDto>.Fail(CommonErrorCodes.InvalidRequest);
        }

        if (await Repository.Track<MatchingSettings>().SingleOrDefaultAsync(ct) is { } settings)
        {
            settings.Threshold = request.Threshold;
            settings.ProposalsPerAnalysis = request.ProposalsPerAnalysis;
            settings.AnalysisDays = [.. request.AnalysisDays];
        }
        else
        {
            Repository.Add(new MatchingSettings
            {
                Id = MatchingSettings.SingleId,
                Threshold = request.Threshold,
                ProposalsPerAnalysis = request.ProposalsPerAnalysis,
                AnalysisDays = [.. request.AnalysisDays],
            });
        }

        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? await GetOverviewAsync(ct)
            : ApiResponse<SearchOverviewDto>.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    private static ApiResponse<SearchDetailDto> Fail(string code) => ApiResponse<SearchDetailDto>.Fail(code);

    /// <summary>Une demande sans téléphone vérifié n'existe pas encore pour la plateforme.</summary>
    private IQueryable<SearchRequest> Confirmed() => Repository.Query<SearchRequest>().Where(s => s.Status != SearchStatus.Unconfirmed);

    private async Task HandleReportsAsync(Guid id, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var report in await Repository.Track<SearchReport>().Where(r => r.SearchRequestId == id && r.HandledAt == null).ToListAsync(ct))
        {
            report.HandledAt = now;
        }
    }
}
