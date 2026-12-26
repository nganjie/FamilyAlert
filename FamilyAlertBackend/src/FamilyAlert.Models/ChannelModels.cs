using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

/// <summary>Où un avis est diffusé, en plus de sa page publique.</summary>
public enum Channel
{
    Poster,
    Whatsapp,
    Media,
}

public enum DeliveryState
{
    Pending,
    Done,

    /// <summary>Abandonné après plusieurs essais.</summary>
    Failed,

    /// <summary>L'avis n'était plus en ligne au moment de l'envoi.</summary>
    Cancelled,
}

public static class ChannelLimits
{
    public const int MediaName = 100;
    public const int Email = 254;
    public const int MediaMessage = 500;
    public const int MediaContacts = 50;
}

/// <param name="MediaName">Vide pour l'affiche et WhatsApp.</param>
/// <param name="At">Date de la confirmation ou de l'envoi ; de la demande tant que rien n'est parti.</param>
/// <param name="Removal">Retrait demandé ou fait ; vide si rien n'a été fait.</param>
/// <param name="IsToRemove">L'avis n'est plus en cours, mais circule peut-être encore sur ce canal.</param>
/// <param name="IsFailed">Non envoyé, et encore utile à envoyer.</param>
public sealed record ChannelPublicationDto(
    Guid Id,
    int VersionNumber,
    Channel Channel,
    string? MediaName,
    DeliveryState State,
    DateTimeOffset At,
    string? By,
    DeliveryState? Removal,
    DateTimeOffset? RemovedAt,
    bool IsToRemove,
    bool IsFailed);

/// <param name="IsServed">Ce média a déjà reçu l'avis en ligne, ou va le recevoir.</param>
public sealed record MediaChoiceDto(Guid Id, string Name, bool IsServed);

/// <param name="Publications">De la plus récente à la plus ancienne.</param>
/// <param name="Audience">Consultations et partages de la page publique depuis la première publication.</param>
/// <param name="Media">Vide pour qui ne peut pas publier.</param>
public sealed record CaseChannelsDto(IReadOnlyList<ChannelPublicationDto> Publications, IReadOnlyList<MediaChoiceDto> Media, AudienceDto Audience);

public sealed record PublishReleaseRequest(bool SendToMedia = false);

public sealed record ConfirmChannelRequest(Channel Channel);

public sealed record SendToMediaRequest([Required, MinLength(1), MaxLength(ChannelLimits.MediaContacts)] IReadOnlyList<Guid> ContactIds);

public sealed record MediaContactDto(Guid Id, string Name, string Email, uint Version);

/// <param name="Message">Phrase d'accompagnement de l'établissement ; vide s'il garde celle fournie.</param>
public sealed record MediaSettingsDto(string? Message, IReadOnlyList<MediaContactDto> Contacts);

/// <param name="Version">Version lue ; sans effet à la création.</param>
public sealed record SaveMediaContactRequest(
    [Required, StringLength(ChannelLimits.MediaName, MinimumLength = 2)] string Name,
    [Required, EmailAddress, StringLength(ChannelLimits.Email)] string Email,
    uint Version = 0);

public sealed record SaveMediaMessageRequest([StringLength(ChannelLimits.MediaMessage)] string? Message);
