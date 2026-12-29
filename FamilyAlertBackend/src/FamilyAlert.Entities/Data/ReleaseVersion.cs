using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Avis envoyé pour validation. Son contenu ne change jamais (RG-05) ; seul son état évolue.</summary>
public sealed class ReleaseVersion : EstablishmentEntity, IVersioned
{
    public required Guid CaseId { get; init; }

    public Case Case { get; private set; } = null!;

    public Establishment Establishment { get; private set; } = null!;

    public required int Number { get; init; }

    public ReleaseStatus Status { get; set; } = ReleaseStatus.PendingApproval;

    public required ReleaseContent Content { get; init; }

    /// <summary>SHA-256 de <see cref="Content"/>.</summary>
    public required string Fingerprint { get; init; }

    /// <summary>Texte ajusté à la main : à relire avec plus d'attention (RG-08).</summary>
    public required bool IsTextAdjusted { get; init; }

    // Décision : vide tant que l'avis attend.
    public DateTimeOffset? DecidedAt { get; set; }

    public Guid? DecidedBy { get; set; }

    /// <summary>Motif d'un retour ; vide pour une approbation.</summary>
    public CorrectionReason? CorrectionReason { get; set; }

    public string? CorrectionComment { get; set; }

    /// <summary>Approuvé par la personne qui l'a envoyé (RP-D5).</summary>
    public bool IsSelfApproved { get; set; }

    // Publication : la date reste après un retrait.
    public DateTimeOffset? PublishedAt { get; set; }

    public Guid? PublishedBy { get; set; }

    /// <summary>Texte simplifié pour la recherche du portail ; vide dès que l'avis n'est plus en ligne.</summary>
    public string? SearchText { get; set; }

    public DateTimeOffset? WithdrawnAt { get; set; }

    public Guid? WithdrawnBy { get; set; }

    public WithdrawalReason? WithdrawalReason { get; set; }

    public string? WithdrawalComment { get; set; }

    public uint Version { get; private set; }
}
