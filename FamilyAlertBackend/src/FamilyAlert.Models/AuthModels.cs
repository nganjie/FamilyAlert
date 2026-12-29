using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

public sealed record LoginRequest(
    [Required, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password,
    bool IsPersonalDevice = false,
    [StringLength(100)] string? DeviceToken = null);

public sealed record VerifyDeviceRequest(
    Guid ChallengeId,
    [Required, StringLength(6, MinimumLength = 6)] string Code,
    bool IsPersonalDevice = false);

public enum SignInStatus
{
    SignedIn,
    CodeRequired,
}

/// <param name="IssuedAt">Heure du serveur : celle de l'appareil peut être fausse.</param>
public sealed record SessionDto(string Token, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt, DateTimeOffset MaxExpiresAt);

/// <param name="ChallengeId">À renvoyer avec le code, si celui-ci est demandé.</param>
/// <param name="DeviceToken">À garder par l'appareil pour ne plus demander de code pendant 30 jours.</param>
public sealed record SignInDto(SignInStatus Status, SessionDto? Session = null, Guid? ChallengeId = null, string? DeviceToken = null);

public sealed record SetPasswordRequest([Required, StringLength(100)] string Token, [Required, StringLength(128)] string Password);

public sealed record ForgotPasswordRequest([Required, EmailAddress, StringLength(254)] string Email);

public sealed record ChangePasswordRequest(
    [Required, StringLength(128)] string CurrentPassword,
    [Required, StringLength(128)] string NewPassword);

public sealed record MeDto(
    Guid Id,
    bool IsSuperAdmin,
    string Email,
    string? Name,
    string? Phone,
    Guid? EstablishmentId,
    string? EstablishmentName,
    IReadOnlyList<Permission> Permissions);

public sealed record UpdateMeRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required, PhoneNumber] string Phone);
