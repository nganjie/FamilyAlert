using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Entities.Extensions;

/// <summary>Demande réduite à ce que le moteur compare.</summary>
public sealed record ComparableSearch(Guid Id, SearchedPersonDto Person, uint Version);

public static class SearchExtensions
{
    public static Expression<Func<SearchRequest, SearchedPersonDto>> ToPerson { get; } = s => new SearchedPersonDto
    {
        Situation = s.Situation,
        FullName = s.FullName,
        Nickname = s.Nickname,
        Sex = s.Sex,
        Age = s.Age,
        Origin = s.Origin,
        LastNewsDate = s.LastNewsDate,
        LastCity = s.LastCity,
        LastRegion = s.LastRegion,
        DescriptiveSigns = s.DescriptiveSigns,
    };

    public static Expression<Func<SearchRequest, ComparableSearch>> ToComparable { get; } = s => new ComparableSearch(
        s.Id,
        new SearchedPersonDto
        {
            Situation = s.Situation,
            FullName = s.FullName,
            Nickname = s.Nickname,
            Sex = s.Sex,
            Age = s.Age,
            Origin = s.Origin,
            LastNewsDate = s.LastNewsDate,
            LastCity = s.LastCity,
            LastRegion = s.LastRegion,
            DescriptiveSigns = s.DescriptiveSigns,
        },
        s.Version);

    /// <summary>Demandes à analyser maintenant : relance prévue ou description complétée.</summary>
    public static IQueryable<SearchRequest> Due(this IQueryable<SearchRequest> query, DateTimeOffset now)
        => query.Where(s => s.Status == SearchStatus.Active && (s.NeedsAnalysis || s.NextAnalysisAt <= now));
}

public static class MatchExtensions
{
    /// <summary>Ni expirée ni conclue : la demande court encore et le dossier est ouvert.</summary>
    public static IQueryable<MatchProposal> StillOpen(this IQueryable<MatchProposal> query) => query.Where(p =>
        (p.SearchRequest.Status == SearchStatus.Active || p.SearchRequest.Status == SearchStatus.Exhausted)
        && p.Case.Stage != CaseStage.Closed);

    public static IQueryable<MatchProposal> Pending(this IQueryable<MatchProposal> query)
        => query.StillOpen().Where(p => p.Status == MatchStatus.Proposed || p.Status == MatchStatus.Plausible);

    public static Expression<Func<MatchProposal, MatchListItemDto>> ToListItem { get; } = p => new MatchListItemDto(
        p.Id,
        new CaseSummaryDto(
            p.CaseId,
            p.Case.Reference,
            p.Case.CaseType.Name,
            p.Case.CaseType.Family,
            p.Case.FullName,
            p.Case.Nickname,
            p.Case.Sex,
            p.Case.AgeFrom,
            p.Case.AgeTo,
            p.Case.IsAgeEstimated),
        p.SearchRequest.Reference!,
        p.Score,
        (p.Status == MatchStatus.Proposed || p.Status == MatchStatus.Plausible)
            && ((p.SearchRequest.Status != SearchStatus.Active && p.SearchRequest.Status != SearchStatus.Exhausted)
                || p.Case.Stage == CaseStage.Closed)
            ? MatchStatus.Expired
            : p.Status,
        p.CreatedAt);
}
