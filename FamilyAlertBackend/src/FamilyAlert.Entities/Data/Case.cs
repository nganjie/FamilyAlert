using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>
/// Un cas suivi : type, fiche de la personne et brouillon de l'avis. Les versions envoyées sont dans <see cref="ReleaseVersion"/>.
/// Champs de la fiche : voir <see cref="PersonInfoDto"/>.
/// </summary>
public sealed class Case : EstablishmentEntity, IVersioned
{
    /// <summary>Jamais réutilisée (RG-01).</summary>
    public required string Reference { get; init; }

    public required Guid CaseTypeId { get; set; }

    public CaseType CaseType { get; private set; } = null!;

    public string? FullName { get; set; }

    public string? Nickname { get; set; }

    public Sex? Sex { get; set; }

    public int? AgeFrom { get; set; }

    public int? AgeTo { get; set; }

    public bool IsAgeEstimated { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Origin { get; set; }

    public DateOnly? AdmissionDate { get; set; }

    public DateOnly? CareEndDate { get; set; }

    public DateOnly? DeathOrDepositDate { get; set; }

    public bool IsDeposit { get; set; }

    public DateOnly? DispositionDeadline { get; set; }

    public Circumstance? Circumstance { get; set; }

    public string? DescriptiveSigns { get; set; }

    public bool? CompanionPresent { get; set; }

    public string? DepositingAuthority { get; set; }

    public string? OriginService { get; set; }

    public InformationSource? InformationSource { get; set; }

    public string? InternalNotes { get; set; }

    /// <summary>Texte ajusté à la main. Vide : l'avis suit la fiche.</summary>
    public string? AdjustedTitle { get; set; }

    public string? AdjustedBody { get; set; }

    /// <summary>Empreinte du texte automatique lors de l'ajustement : si elle ne correspond plus, la fiche a changé.</summary>
    public string? AdjustedFrom { get; set; }

    /// <summary>Numéro de la dernière version. Le changer à l'envoi protège d'une modification simultanée de la fiche.</summary>
    public int VersionCount { get; set; }

    /// <summary>Adresse de la page publique, donnée à la première publication puis conservée (RP-V1).</summary>
    public string? PublicCode { get; set; }

    public CaseStage Stage { get; set; }

    public DateTimeOffset? StageChangedAt { get; set; }

    /// <summary>Dernière fois qu'une personne a confirmé que l'avis reste d'actualité.</summary>
    public DateTimeOffset? CheckedAt { get; set; }

    public ICollection<ReleaseVersion> Releases { get; } = [];

    public ICollection<Feedback> Feedbacks { get; } = [];

    public ICollection<Publication> Publications { get; } = [];

    public uint Version { get; private set; }
}
