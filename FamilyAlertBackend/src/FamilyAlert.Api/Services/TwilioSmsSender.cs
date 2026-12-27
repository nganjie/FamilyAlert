using System.Net.Http.Headers;
using System.Text;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed partial class TwilioSmsSender(
    IHttpClientFactory clients, IOptions<SmsOptions> options, ILogger<TwilioSmsSender> logger) : ISmsSender
{
    public const string ClientName = "sms";

    public bool IsAvailable => true;

    public async Task<bool> SendAsync(string phone, string text, CancellationToken ct)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(
            HttpMethod.Post, new Uri($"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(settings.AccountSid)}/Messages.json"))
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = phone,
                ["From"] = settings.Sender,
                ["Body"] = text,
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.AccountSid}:{settings.AuthToken}")));
        try
        {
            using var client = clients.CreateClient(ClientName);
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            // La réponse répète le numéro : seul son code est noté.
            LogFailure(logger, response.StatusCode.ToString());
            return false;
        }
#pragma warning disable CA1031 // Tout échec d'envoi se traite de la même façon.
        catch (Exception ex) when (!ct.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailure(logger, ex.GetType().Name);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "SMS not sent ({Error})")]
    private static partial void LogFailure(ILogger logger, string error);
}
