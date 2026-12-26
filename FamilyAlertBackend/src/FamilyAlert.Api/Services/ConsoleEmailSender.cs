using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Services;

/// <summary>Développement seulement : affiche le message, avec ses liens et ses codes.</summary>
public sealed partial class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task<bool> SendAsync(EmailMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);
        LogMessage(logger, message.To, message.Subject, message.Attachment is { } file ? $"{message.Body}\n[{file.FileName}, {file.Content.Length} octets]" : message.Body);
        return Task.FromResult(true);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "E-mail pour {To} : {Subject}\n{Body}")]
    private static partial void LogMessage(ILogger logger, string to, string subject, string body);
}
