namespace FamilyAlert.Api.Services.Interfaces;

public interface ISearchMessageSender
{
    /// <summary>Envoie les SMS arrivés à échéance.</summary>
    Task SendDueAsync(CancellationToken ct);
}
