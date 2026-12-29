using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

public static class EstablishmentLimits
{
    public const int DefaultQuietDays = 7;
    public const int MinQuietDays = 2;
    public const int MaxQuietDays = 90;
}

/// <param name="Website">Champ piège, invisible à l'écran : seul un robot le remplit.</param>
public sealed record EstablishmentRequest(
    [Required, StringLength(150, MinimumLength = 3)] string Name,
    EstablishmentType Type,
    Region Region,
    [Required, StringLength(100, MinimumLength = 2)] string City,
    [Required, PhoneNumber] string Phone,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(120, MinimumLength = 2)] string ApplicantName,
    [Required, PhoneNumber] string ApplicantPhone,
    [Required, EmailAddress, StringLength(254)] string ApplicantEmail,
    [StringLength(250)] string? Address = null,
    [StringLength(250)] string? Website = null);

public sealed record EstablishmentFilter(
    EstablishmentStatus? Status = null,
    string? Q = null,
    int Offset = 0,
    int Limit = PageRequest.DefaultLimit) : PageRequest(Offset, Limit);

public sealed record EstablishmentListItemDto(
    Guid Id, string Name, EstablishmentType Type, Region Region, string City, EstablishmentStatus Status, DateTimeOffset CreatedAt);

/// <summary>Vue du superadmin. Les coordonnées du demandeur sont vides après la décision.</summary>
public sealed record EstablishmentDetailDto(
    Guid Id,
    string Name,
    EstablishmentType Type,
    Region Region,
    string City,
    string? Address,
    string Phone,
    string Email,
    EstablishmentStatus Status,
    string? DecisionReason,
    DateTimeOffset? DecidedAt,
    DateTimeOffset CreatedAt,
    string? ApplicantName,
    string? ApplicantPhone,
    string? ApplicantEmail,
    uint Version);

public sealed record DecisionRequest([Required, StringLength(500, MinimumLength = 3)] string Reason);

public sealed record UpdateEstablishmentIdentityRequest(
    [Required, StringLength(150, MinimumLength = 3)] string Name, EstablishmentType Type, uint Version);

/// <summary>Résultat d'une action qui prévient quelqu'un par e-mail.</summary>
public sealed record EmailOutcomeDto(bool EmailSent);

/// <param name="ActivationLink">Montré une seule fois, pour être transmis autrement si l'e-mail n'arrive pas.</param>
public sealed record ActivationDto(Guid AccountId, string ActivationLink, bool EmailSent);

/// <summary>Établissement ajouté par le superadmin, déjà actif, et lien de son premier administrateur.</summary>
public sealed record CreatedEstablishmentDto(Guid Id, ActivationDto Activation);

/// <summary>Vue de l'établissement sur lui-même. Nom et type ont été vérifiés : seul le superadmin les modifie.</summary>
public sealed record EstablishmentProfileDto(
    Guid Id, string Name, EstablishmentType Type, Region Region, string City, string? Address, string Phone, string Email,
    bool AllowsSelfApproval, int QuietDays, uint Version);

public sealed record UpdateEstablishmentProfileRequest(
    Region Region,
    [Required, StringLength(100, MinimumLength = 2)] string City,
    [Required, PhoneNumber] string Phone,
    [Required, EmailAddress, StringLength(254)] string Email,
    bool AllowsSelfApproval,
    uint Version,
    [StringLength(250)] string? Address = null,
    [Range(EstablishmentLimits.MinQuietDays, EstablishmentLimits.MaxQuietDays)] int QuietDays = EstablishmentLimits.DefaultQuietDays);
