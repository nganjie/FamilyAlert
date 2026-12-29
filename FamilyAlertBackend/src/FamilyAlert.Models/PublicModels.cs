using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

/// <summary>Critères du portail. Seuls les avis en ligne sont cherchés (RP-10).</summary>
/// <param name="Q">Tous les mots doivent figurer dans l'avis.</param>
/// <param name="Days">Publié depuis ce nombre de jours au plus.</param>
public sealed record PublicReleaseFilter(
    [StringLength(100)] string? Q = null,
    Region? Region = null,
    Guid? Establishment = null,
    CaseFamily? Family = null,
    [Range(1, 366)] int? Days = null,
    int Offset = 0,
    int Limit = PageRequest.DefaultLimit) : PageRequest(Offset, Limit);

public sealed record PublicReleaseListItemDto(
    string Code,
    string Title,
    string Excerpt,
    string Reference,
    string EstablishmentName,
    string EstablishmentCity,
    Region Region,
    CaseFamily Family,
    DateTimeOffset PublishedAt);

public sealed record PublicReleaseAddressDto(string Code, DateTimeOffset PublishedAt);

public sealed record PublicReleaseDto(ReleaseContent Content, CaseFamily Family, DateTimeOffset PublishedAt);

public sealed record PublicContactDto(string EstablishmentName, string EstablishmentCity, string EstablishmentPhone);

/// <param name="Release">Vide si l'avis n'est plus en cours (RP-11).</param>
/// <param name="Contact">Contact actuel d'un avis fermé ; vide si l'établissement est suspendu.</param>
public sealed record PublicReleasePageDto(PublicReleaseDto? Release, PublicContactDto? Contact);

public sealed record PublicEstablishmentDto(Guid Id, string Name, string City);
