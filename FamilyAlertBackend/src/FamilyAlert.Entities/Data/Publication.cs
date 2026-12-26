using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Une version diffusée hors du site : sur une affiche, sur WhatsApp, ou envoyée à un média.</summary>
public sealed class Publication : EstablishmentEntity, IVersioned
{
    public required Guid CaseId { get; init; }

    public Case Case { get; private set; } = null!;

    public required Guid ReleaseId { get; init; }

    public ReleaseVersion Release { get; private set; } = null!;

    public Establishment Establishment { get; private set; } = null!;

    public required Channel Channel { get; init; }

    /// <summary>Copié du contact, comme l'adresse : la trace survit à sa suppression.</summary>
    public string? MediaName { get; init; }

    public string? MediaEmail { get; init; }

    public required DeliveryState State { get; set; }

    public DateTimeOffset? DoneAt { get; set; }

    /// <summary>Retrait de ce canal. Pour un média, c'est la consigne de ne plus diffuser.</summary>
    public DeliveryState? RemovalState { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public int Attempts { get; set; }

    /// <summary>Prochain e-mail à envoyer, l'avis ou la consigne ; vide s'il n'y en a pas.</summary>
    public DateTimeOffset? NextAttemptAt { get; set; }

    public uint Version { get; private set; }
}
