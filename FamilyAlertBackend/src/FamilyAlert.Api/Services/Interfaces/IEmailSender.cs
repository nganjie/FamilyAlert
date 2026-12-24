namespace FamilyAlert.Api.Services.Interfaces;

public sealed record EmailMessage(string To, string Subject, string Body);

public interface IEmailSender
{
    /// <summary>Faux si l'envoi a échoué : l'opération déjà enregistrée n'est pas annulée, l'interface propose de recommencer.</summary>
    Task<bool> SendAsync(EmailMessage message, CancellationToken ct);
}
