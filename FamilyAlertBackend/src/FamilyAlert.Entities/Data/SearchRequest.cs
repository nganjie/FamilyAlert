using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>
/// Demande de recherche d'un visiteur. Privée : elle n'appartient à aucun établissement et n'est montrée qu'à travers
/// une <see cref="MatchProposal"/> (RG-23). Ses données personnelles sont effacées après sa fin.
/// </summary>
public sealed class SearchRequest : AuditableEntity, IVersioned, IBelongsToEstablishment
{
    /// <summary>Donnée à la confirmation du téléphone.</summary>
    public string? Reference { get; set; }

    /// <summary>Fin de l'adresse de suivi. Un code SMS reste nécessaire pour l'ouvrir.</summary>
    public required string TrackingCode { get; init; }

    public string? RequesterName { get; set; }

    public string? RequesterPhone { get; set; }

    public required Relationship Relationship { get; init; }

    public required DateTimeOffset ConsentedAt { get; init; }

    public AssumedSituation Situation { get; set; }

    public string? FullName { get; set; }

    public string? Nickname { get; set; }

    public Sex? Sex { get; set; }

    public int? Age { get; set; }

    public string? Origin { get; set; }

    public DateOnly? LastNewsDate { get; set; }

    public string? LastCity { get; set; }

    public Region? LastRegion { get; set; }

    public string? DescriptiveSigns { get; set; }

    public SearchStatus Status { get; set; } = SearchStatus.Unconfirmed;

    /// <summary>Départ du calendrier des analyses.</summary>
    public DateTimeOffset? ActivatedAt { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset? LastAnalyzedAt { get; set; }

    public DateTimeOffset? NextAnalysisAt { get; set; }

    /// <summary>Description complétée : une analyse de plus, sans consommer de tentative.</summary>
    public bool NeedsAnalysis { get; set; }

    public bool WasReactivated { get; set; }

    public DateTimeOffset? EndedAt { get; set; }

    public DisableReason? DisableReason { get; set; }

    public string? DisableComment { get; set; }

    public DateTimeOffset? ErasedAt { get; set; }

    public ICollection<SearchReport> Reports { get; } = [];

    public uint Version { get; private set; }

    /// <summary>Aucun établissement ne doit voir la vie de la demande dans son journal.</summary>
    public Guid? RelatedEstablishmentId => null;
}

public enum SearchTokenPurpose
{
    Code,
    Session,
}

/// <summary>Code SMS ou session de suivi. Seule l'empreinte est stockée.</summary>
public sealed class SearchToken : EntityBase, IVersioned
{
    public required Guid SearchRequestId { get; init; }

    public SearchRequest SearchRequest { get; private set; } = null!;

    public required SearchTokenPurpose Purpose { get; init; }

    public required string Hash { get; init; }

    public required DateTimeOffset IssuedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public int Attempts { get; set; }

    public uint Version { get; private set; }
}

public enum SearchMessageSubject
{
    /// <summary>Référence et lien de suivi.</summary>
    Confirmed,
    EndingSoon,
    Exhausted,
    Disabled,
}

/// <summary>SMS à envoyer au demandeur, préparé dans le même enregistrement que l'action qui l'explique.</summary>
public sealed class SearchMessage : EntityBase, IVersioned
{
    public required Guid SearchRequestId { get; init; }

    public SearchRequest SearchRequest { get; private set; } = null!;

    public required SearchMessageSubject Subject { get; init; }

    public NotificationState State { get; set; } = NotificationState.Pending;

    public int Attempts { get; set; }

    public required DateTimeOffset NextAttemptAt { get; set; }

    public uint Version { get; private set; }
}

/// <summary>Demande signalée au superadmin.</summary>
public sealed class SearchReport : AuditableEntity, IBelongsToEstablishment
{
    public required Guid SearchRequestId { get; init; }

    public SearchRequest SearchRequest { get; private set; } = null!;

    public required SearchReportKind Kind { get; init; }

    public Guid? EstablishmentId { get; init; }

    public Establishment? Establishment { get; private set; }

    public string? Comment { get; init; }

    public DateTimeOffset? HandledAt { get; set; }

    public Guid? RelatedEstablishmentId => EstablishmentId;
}

/// <summary>Dernier numéro de demande donné dans l'année.</summary>
public sealed class SearchCounter : EntityBase, IVersioned
{
    public required int Year { get; init; }

    public int LastNumber { get; set; }

    public uint Version { get; private set; }
}
