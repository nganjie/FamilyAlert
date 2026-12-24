using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

public enum UserState
{
    /// <summary>N'a pas encore choisi son mot de passe.</summary>
    Invited,
    Active,
    Disabled,
}

/// <param name="Q">Nom ou e-mail.</param>
/// <param name="Role">Identifiant d'un rôle.</param>
public sealed record UserFilter(
    string? Q = null,
    Guid? Role = null,
    UserState? State = null,
    string? Sort = null,
    int Offset = 0,
    int Limit = PageRequest.DefaultLimit) : PageRequest(Offset, Limit);

public sealed record RoleRefDto(Guid Id, string Name, bool IsActive);

public sealed record UserListItemDto(
    Guid Id, string Name, string Phone, string Email, UserState State, DateTimeOffset? LastSignInAt, IReadOnlyList<RoleRefDto> Roles);

public sealed record CreateUserRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required, PhoneNumber] string Phone,
    [Required, EmailAddress, StringLength(254)] string Email,
    IReadOnlyList<Guid> RoleIds);

/// <param name="Email">Modifiable tant que le compte n'est pas activé.</param>
public sealed record UpdateUserRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required, PhoneNumber] string Phone,
    [Required, EmailAddress, StringLength(254)] string Email);

public sealed record SetUserRolesRequest(IReadOnlyList<Guid> RoleIds);

public sealed record SetUserDisabledRequest(bool IsDisabled);

public sealed record RoleDto(
    Guid Id, string Name, IReadOnlyList<Permission> Permissions, bool IsActive, int UserCount, uint Version);

public sealed record CreateRoleRequest(
    [Required, StringLength(60, MinimumLength = 2)] string Name,
    [MinLength(1)] IReadOnlyList<Permission> Permissions);

public sealed record UpdateRoleRequest(
    [Required, StringLength(60, MinimumLength = 2)] string Name,
    [MinLength(1)] IReadOnlyList<Permission> Permissions,
    bool IsActive,
    uint Version);
