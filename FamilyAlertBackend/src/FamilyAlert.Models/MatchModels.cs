using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

public enum MatchCriterionKind
{
    Sex,
    Situation,
    FullName,
    Nickname,
    Age,
    Origin,
    Timing,
    Place,
    Signs,
}

public enum MatchResult
{
    Match,
    Partial,
    Different,
}

/// <summary>Un critère comparé. Une information absente d'un côté n'en produit pas.</summary>
public sealed record MatchCriterion(MatchCriterionKind Kind, MatchResult Result, int Points, int MaxPoints);

/// <summary>Une piste n'est jamais une identification (RC-05).</summary>
public enum MatchStatus
{
    Proposed,
    Plausible,
    Confirmed,
    Dismissed,

    /// <summary>Déduite, jamais enregistrée : la demande est close ou le dossier est clôturé.</summary>
    Expired,
}

/// <param name="Pending">Seulement ce qui attend une décision.</param>
public sealed record MatchFilter(bool Pending = true, int Offset = 0, int Limit = PageRequest.DefaultLimit) : PageRequest(Offset, Limit);

/// <param name="SearchReference">Référence de la demande.</param>
public sealed record MatchListItemDto(
    Guid Id, CaseSummaryDto Case, string SearchReference, int Score, MatchStatus Status, DateTimeOffset CreatedAt);

/// <summary>Côté dossier, seulement les champs comparés.</summary>
public sealed record ComparedCaseDto(
    string? Origin, DateOnly? AdmissionDate, DateOnly? DeathOrDepositDate, string? DescriptiveSigns, string City);

/// <param name="Person">Personne recherchée ; vide si la piste a expiré.</param>
/// <param name="CanViewContact">Les coordonnées du demandeur se demandent à part, après la décision « plausible ».</param>
public sealed record MatchDetailDto(
    Guid Id,
    CaseSummaryDto Case,
    ComparedCaseDto Compared,
    string SearchReference,
    Relationship? Relationship,
    SearchedPersonDto? Person,
    int Score,
    IReadOnlyList<MatchCriterion> Criteria,
    MatchStatus Status,
    bool CanViewContact,
    string? DecidedBy,
    DateTimeOffset? DecidedAt,
    string? Comment,
    DateTimeOffset CreatedAt);

public sealed record DismissMatchRequest([StringLength(SearchLimits.Comment)] string? Comment = null);

public sealed record ReportSearchRequest([Required, StringLength(SearchLimits.Comment, MinimumLength = 5)] string Comment);

public sealed record MatchToDoDto(int Total, IReadOnlyList<MatchListItemDto> Matches);
