namespace FamilyAlert.Api.Extensions;

/// <summary>Compte Twilio. Section vide : aucun SMS, et les demandes de recherche restent fermées.</summary>
public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    public string AccountSid { get; init; } = string.Empty;

    public string AuthToken { get; init; } = string.Empty;

    /// <summary>Nom affiché au destinataire (11 caractères au plus) ou numéro acheté.</summary>
    public string Sender { get; init; } = string.Empty;

    public bool IsEmpty => Values.All(string.IsNullOrWhiteSpace);

    public bool IsComplete => !Values.Any(string.IsNullOrWhiteSpace);

    private string[] Values => [AccountSid, AuthToken, Sender];
}
