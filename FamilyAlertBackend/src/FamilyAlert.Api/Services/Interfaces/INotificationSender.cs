namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Envoie les notifications en attente, tous établissements confondus. Réservé à la tâche de fond.</summary>
public interface INotificationSender
{
    Task SendDueAsync(CancellationToken ct);
}
