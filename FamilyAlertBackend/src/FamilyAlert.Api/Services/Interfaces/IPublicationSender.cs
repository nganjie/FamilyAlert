namespace FamilyAlert.Api.Services.Interfaces;

public interface IPublicationSender
{
    /// <summary>Envoie aux médias les avis et les consignes de retrait dont l'heure est venue.</summary>
    Task SendDueAsync(CancellationToken ct);
}
