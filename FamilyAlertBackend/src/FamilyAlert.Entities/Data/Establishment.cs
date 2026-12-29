using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

public sealed class Establishment : AuditableEntity, IVersioned, IBelongsToEstablishment
{
    public required string Name { get; set; }

    public required EstablishmentType Type { get; set; }

    public required Region Region { get; set; }

    public required string City { get; set; }

    public string? Address { get; set; }

    public required string Phone { get; set; }

    public required string Email { get; set; }

    public EstablishmentStatus Status { get; set; } = EstablishmentStatus.Pending;

    /// <summary>Une personne peut valider l'avis qu'elle a envoyé (RP-D5).</summary>
    public bool AllowsSelfApproval { get; set; }

    /// <summary>Jours sans retour ni action avant de signaler un avis en ligne.</summary>
    public int QuietDays { get; set; } = EstablishmentLimits.DefaultQuietDays;

    /// <summary>Phrase d'accompagnement des avis envoyés aux médias ; vide pour celle fournie.</summary>
    public string? MediaMessage { get; set; }

    /// <summary>Motif du dernier refus ou de la dernière suspension.</summary>
    public string? DecisionReason { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    // Demandeur : effacé dès la décision, après création de son compte en cas d'acceptation.
    public string? ApplicantName { get; set; }

    public string? ApplicantPhone { get; set; }

    public string? ApplicantEmail { get; set; }

    /// <summary>
    /// Incrémenté à chaque changement de droits. Avec le jeton de version, deux changements simultanés ne peuvent pas
    /// réussir tous les deux : il reste toujours un administrateur.
    /// </summary>
    public int RightsRevision { get; set; }

    public uint Version { get; private set; }

    public Guid? RelatedEstablishmentId => Id;
}
