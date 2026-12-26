using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>E-mails aux médias. L'avis est public : il y figure mot pour mot. La consigne de retrait n'en reprend rien.</summary>
internal static class MediaEmails
{
    private const string DefaultMessage = "Merci de diffuser cet avis auprès de votre public.";

    /// <param name="replaced">Date d'envoi de la version précédente au même média.</param>
    public static EmailMessage Release(
        string to, string replyTo, string? message, Poster poster, DateTimeOffset? replaced)
    {
        var content = poster.Content;
        var replacement = replaced is { } date
            ? $"IMPORTANT : cet avis remplace celui envoyé le {CameroonTime.LongDate(date)}, qui ne doit plus être diffusé.\n\n"
            : string.Empty;
        return new EmailMessage(
            to,
            $"Avis à diffuser — {content.Reference} — {content.EstablishmentName}",
            $"Bonjour,\n\n{replacement}{message ?? DefaultMessage}\n\n"
            + $"TEXTE À LIRE\n\n{content.Title}\n\n{content.Body}\n\n"
            + $"Contact : {content.EstablishmentName}, {content.EstablishmentCity}, {PhoneNumbers.ToReadable(content.EstablishmentPhone)}\n"
            + $"Référence à donner : {content.Reference}\n\n"
            + $"Avant chaque diffusion, vérifiez que l'avis est toujours en cours :\n{poster.Url}\n\n"
            + $"L'affiche est jointe à ce message.\n\n{Signature(content.EstablishmentName)}",
            content.EstablishmentName,
            replyTo,
            new EmailAttachment(PosterRenderer.FileName(content.Reference), PosterRenderer.Render(poster)));
    }

    public static EmailMessage Stop(string to, string replyTo, string establishment, string reference, DateTimeOffset sentAt) => new(
        to,
        $"Avis à ne plus diffuser — {reference}",
        $"Bonjour,\n\nL'avis {reference}, envoyé le {CameroonTime.LongDate(sentAt)}, n'est plus en cours.\n\n"
        + "Merci de ne plus le diffuser et de le retirer de vos supports : antenne, site, réseaux sociaux.\n\n" + Signature(establishment),
        establishment,
        replyTo);

    private static string Signature(string establishment)
        => $"{establishment}\nEnvoyé avec FamilyAlert. Répondez à ce message pour écrire à l'établissement.";
}
