using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

/// <summary>Ce que le demandeur croit savoir de la personne. « Unknown » compare tous les dossiers.</summary>
public enum AssumedSituation
{
    Unknown,
    Living,
    Deceased,
}

public enum SearchStatus
{
    /// <summary>Téléphone pas encore vérifié : jamais analysée (RG-22).</summary>
    Unconfirmed,
    Active,
    Resolved,

    /// <summary>Toutes les analyses prévues ont eu lieu. Relançable une fois.</summary>
    Exhausted,
    Withdrawn,

    /// <summary>Arrêtée par le superadmin.</summary>
    Disabled,
}

public enum DisableReason
{
    Abuse,
    Fraud,
    Duplicate,
    RequesterAsked,

    /// <summary>Exige un commentaire.</summary>
    Other,
}

public enum SearchReportKind
{
    /// <summary>Signalée par un établissement qui a reçu la piste.</summary>
    Establishment,

    /// <summary>Le même numéro a voulu ouvrir trop de demandes.</summary>
    TooManyRequests,
}

public static class SearchLimits
{
    public const int City = 100;
    public const int TrackingCode = 24;
    public const int Comment = 500;
    public const int MaxActivePerPhone = 3;
    public const int MaxCodesPerDay = 6;
    public const int MinThreshold = 40;
    public const int MaxThreshold = 95;
    public const int MaxProposals = 10;
    public const int MaxAnalyses = 12;
    public const int MaxDays = 365;
}

/// <summary>Personne recherchée. Une information inconnue reste vide.</summary>
public sealed record SearchedPersonDto
{
    public AssumedSituation Situation { get; init; }

    [StringLength(CaseLimits.Name)]
    public string? FullName { get; init; }

    [StringLength(CaseLimits.Nickname)]
    public string? Nickname { get; init; }

    public Sex? Sex { get; init; }

    [Range(0, CaseLimits.MaxAge)]
    public int? Age { get; init; }

    [StringLength(CaseLimits.Name)]
    public string? Origin { get; init; }

    public DateOnly? LastNewsDate { get; init; }

    [StringLength(SearchLimits.City)]
    public string? LastCity { get; init; }

    public Region? LastRegion { get; init; }

    [StringLength(CaseLimits.Signs)]
    public string? DescriptiveSigns { get; init; }
}

/// <param name="IsOpen">Faux sans moyen d'envoyer un SMS : aucun téléphone ne pourrait être vérifié.</param>
public sealed record SearchAvailabilityDto(bool IsOpen);

/// <param name="Website">Champ piège, invisible à l'écran : seul un robot le remplit.</param>
public sealed record SubmitSearchRequest(
    [Required] SearchedPersonDto Person,
    Relationship Relationship,
    [Required, StringLength(FeedbackLimits.Name, MinimumLength = 2)] string Name,
    [Required, PhoneNumber] string Phone,
    bool Consent,
    [StringLength(250)] string? Website = null);

public sealed record SearchChallengeDto(Guid Id);

public sealed record SearchCodeRequest([Required, RegularExpression("^[0-9]{6}$")] string Code);

/// <param name="Session">À renvoyer dans l'en-tête <c>X-Search-Session</c>.</param>
public sealed record SearchSessionDto(string Session, string TrackingCode, string Reference);

/// <summary>Suivi par le demandeur. Rien n'y dit si une piste existe (DA-00 §7.6).</summary>
public sealed record MySearchDto(
    string Reference,
    SearchStatus Status,
    DateTimeOffset? NextAnalysisAt,
    bool CanReactivate,
    SearchedPersonDto Person,
    DateTimeOffset CreatedAt,
    uint Version);

public sealed record UpdateSearchRequest([Required] SearchedPersonDto Person, uint Version);

/// <param name="Reported">Seulement les demandes signalées.</param>
public sealed record SearchFilter(
    SearchStatus? Status = null, bool Reported = false, string? Q = null, int Offset = 0, int Limit = PageRequest.DefaultLimit)
    : PageRequest(Offset, Limit);

public sealed record SearchListItemDto(
    Guid Id, string Reference, SearchStatus Status, int Attempts, DateTimeOffset? NextAnalysisAt, int Reports, DateTimeOffset CreatedAt);

/// <param name="By">Nom de l'établissement ; vide pour un signalement automatique.</param>
public sealed record SearchReportDto(SearchReportKind Kind, string? By, string? Comment, DateTimeOffset At, bool IsHandled);

/// <summary>Vue du superadmin : ni demandeur, ni dossier (RG-27).</summary>
/// <param name="FromSamePhone">Autres demandes confirmées du même numéro.</param>
public sealed record SearchDetailDto(
    Guid Id,
    string Reference,
    SearchStatus Status,
    SearchedPersonDto Person,
    Relationship Relationship,
    int Attempts,
    DateTimeOffset? LastAnalyzedAt,
    DateTimeOffset? NextAnalysisAt,
    int FromSamePhone,
    int Proposals,
    DisableReason? DisableReason,
    string? DisableComment,
    IReadOnlyList<SearchReportDto> Reports,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EndedAt);

public sealed record DisableSearchRequest(DisableReason Reason, [StringLength(SearchLimits.Comment)] string? Comment = null);

/// <param name="Threshold">Score à partir duquel une piste est proposée.</param>
/// <param name="AnalysisDays">Jours après l'activation où la demande est analysée ; leur nombre est celui des tentatives.</param>
public sealed record MatchingSettingsDto(
    [Range(SearchLimits.MinThreshold, SearchLimits.MaxThreshold)] int Threshold,
    [Range(1, SearchLimits.MaxProposals)] int ProposalsPerAnalysis,
    [Required, MinLength(1), MaxLength(SearchLimits.MaxAnalyses)] IReadOnlyList<int> AnalysisDays);

/// <param name="Judged">Pistes sur lesquelles un établissement s'est prononcé.</param>
/// <param name="Plausible">Parmi elles, celles jugées plausibles ou confirmées.</param>
public sealed record SearchOverviewDto(
    int Active, int Resolved, int Reported, int Proposals, int Judged, int Plausible, MatchingSettingsDto Settings);
