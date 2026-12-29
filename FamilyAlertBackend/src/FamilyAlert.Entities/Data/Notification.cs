namespace FamilyAlert.Entities.Data;

public enum NotificationSubject
{
    ReleaseSubmitted,

    /// <summary>Relance, si rien n'est décidé.</summary>
    ReleaseReminder,
    ReleaseApproved,
    ReleaseReturned,

    /// <summary>Information envoyée par le formulaire public.</summary>
    FeedbackReceived,

    /// <summary>Demande de recherche qui ressemble à un dossier.</summary>
    MatchProposed,
}

public enum NotificationState
{
    Pending,
    Sent,

    /// <summary>Plus vraie, ou sans destinataire valable, au moment de l'envoi.</summary>
    Skipped,

    /// <summary>Abandonnée après plusieurs essais.</summary>
    Failed,
}

/// <summary>E-mail à envoyer à une personne, préparé dans le même enregistrement que l'action qui l'explique.</summary>
public sealed class Notification : EstablishmentEntity, IVersioned
{
    public required NotificationSubject Subject { get; init; }

    public required Guid RecipientId { get; init; }

    public User Recipient { get; private set; } = null!;

    public required Guid CaseId { get; init; }

    public Case Case { get; private set; } = null!;

    public Guid? ReleaseId { get; init; }

    public ReleaseVersion? Release { get; private set; }

    public Guid? FeedbackId { get; init; }

    public Feedback? Feedback { get; private set; }

    public Guid? MatchProposalId { get; init; }

    public MatchProposal? MatchProposal { get; private set; }

    public Establishment Establishment { get; private set; } = null!;

    public NotificationState State { get; set; } = NotificationState.Pending;

    public int Attempts { get; set; }

    public required DateTimeOffset NextAttemptAt { get; set; }

    public uint Version { get; private set; }
}
