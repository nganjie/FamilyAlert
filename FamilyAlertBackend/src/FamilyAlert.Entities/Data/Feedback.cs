using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Information reçue au sujet d'un dossier. Elle ne confirme jamais une identité (RG-07) et n'est jamais publiée.</summary>
public sealed class Feedback : EstablishmentEntity, IVersioned
{
    public required Guid CaseId { get; init; }

    public Case Case { get; private set; } = null!;

    public required FeedbackChannel Channel { get; init; }

    public required string Summary { get; init; }

    public FollowUp? FollowUp { get; set; }

    public FeedbackStatus Status { get; set; } = FeedbackStatus.New;

    /// <summary>Ce qui a été vérifié ou conclu.</summary>
    public string? Note { get; set; }

    public string? CallerName { get; init; }

    public string? CallerPhone { get; init; }

    /// <summary>Piste jugée plausible dont vient cette information.</summary>
    public Guid? MatchProposalId { get; init; }

    // Formulaire public seulement.
    public Relationship? Relationship { get; init; }

    public DateTimeOffset? ConsentedAt { get; init; }

    public uint Version { get; private set; }
}
