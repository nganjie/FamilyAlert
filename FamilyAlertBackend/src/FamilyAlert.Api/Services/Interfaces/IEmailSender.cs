namespace FamilyAlert.Api.Services.Interfaces;

public sealed record EmailAttachment(string FileName, byte[] Content);

/// <param name="FromName">Nom affiché de l'expéditeur ; l'adresse reste celle de la plateforme.</param>
/// <param name="ReplyTo">Adresse qui reçoit les réponses.</param>
/// <param name="Attachment">Pièce jointe, toujours un PDF.</param>
public sealed record EmailMessage(
    string To, string Subject, string Body, string? FromName = null, string? ReplyTo = null, EmailAttachment? Attachment = null);

public interface IEmailSender
{
    /// <summary>Faux si l'envoi a échoué : l'opération déjà enregistrée n'est pas annulée, l'interface propose de recommencer.</summary>
    Task<bool> SendAsync(EmailMessage message, CancellationToken ct);
}
