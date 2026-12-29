using FamilyAlert.Entities.Data;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Prépare les notifications d'une action ; elles partent avec son enregistrement.</summary>
public interface INotificationService
{
    /// <summary>Prévient ceux qui peuvent valider, puis les relance si rien n'est décidé.</summary>
    Task PrepareSubmittedAsync(ReleaseVersion release, CancellationToken ct);

    Task PrepareDecidedAsync(ReleaseVersion release, CancellationToken ct);

    /// <summary>Prévient ceux qui traitent les retours. Pas plus d'un e-mail par dossier et par quart d'heure.</summary>
    Task PrepareFeedbackAsync(Feedback feedback, CancellationToken ct);

    /// <summary>À appeler après l'enregistrement, pour ne pas attendre le prochain passage de la tâche de fond.</summary>
    /// <summary>Prévient les personnes qui examinent les pistes.</summary>
    Task PrepareMatchAsync(MatchProposal proposal, CancellationToken ct);

    void SendSoon();
}
