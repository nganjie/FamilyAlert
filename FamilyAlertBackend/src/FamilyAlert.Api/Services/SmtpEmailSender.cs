using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace FamilyAlert.Api.Services;

public sealed partial class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public async Task<bool> SendAsync(EmailMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);
        var settings = options.Value;
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limited.CancelAfter(Timeout);
        try
        {
            using var mail = new MimeMessage { Subject = message.Subject, Body = CreateBody(message) };
            var from = MailboxAddress.Parse(settings.From);
            from.Name = message.FromName ?? from.Name;
            mail.From.Add(from);
            if (message.ReplyTo is not null)
            {
                mail.ReplyTo.Add(MailboxAddress.Parse(message.ReplyTo));
            }

            mail.To.Add(MailboxAddress.Parse(message.To));

            using var client = new SmtpClient();
            var security = settings.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            await client.ConnectAsync(settings.Host, settings.Port, security, limited.Token);
            if (settings.UserName.Length > 0)
            {
                await client.AuthenticateAsync(settings.UserName, settings.Password, limited.Token);
            }

            await client.SendAsync(new SendRequest(mail), limited.Token);
            await client.DisconnectAsync(quit: true, limited.Token);
            return true;
        }
#pragma warning disable CA1031 // Tout échec d'envoi se traite de la même façon.
        catch (Exception ex) when (!ct.IsCancellationRequested)
#pragma warning restore CA1031
        {
            // Ni l'adresse, ni le contenu : ils portent une donnée personnelle ou un secret.
            LogFailure(logger, ex.GetType().Name, message.Subject);
            return false;
        }
    }

    private static MimeEntity CreateBody(EmailMessage message)
    {
        var body = new BodyBuilder { TextBody = message.Body };
        if (message.Attachment is { } file)
        {
            body.Attachments.Add(file.FileName, file.Content, new ContentType("application", "pdf"));
        }

        return body.ToMessageBody();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Email not sent ({Error}): {Subject}")]
    private static partial void LogFailure(ILogger logger, string error, string subject);
}
