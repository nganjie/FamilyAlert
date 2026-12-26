using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Avis envoyé pour validation. Son contenu ne change jamais (RG-05) ; seul son état évolue.</summary>
public sealed class ReleaseVersion : EstablishmentEntity, IVersioned
{
    public required Guid CaseId { get; init; }

    public required int Number { get; init; }

    public ReleaseStatus Status { get; set; } = ReleaseStatus.PendingApproval;

    public required ReleaseContent Content { get; init; }

    /// <summary>SHA-256 de <see cref="Content"/>.</summary>
    public required string Fingerprint { get; init; }

    /// <summary>Texte ajusté à la main : à relire avec plus d'attention (RG-08).</summary>
    public required bool IsTextAdjusted { get; init; }

    public uint Version { get; private set; }
}
