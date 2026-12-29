using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Utilisateurs de l'établissement, gérés par un administrateur.</summary>
public interface IUserService
{
    Task<ApiResponse<PaginatedResponse<UserListItemDto>>> SearchAsync(UserFilter filter, CancellationToken ct);

    Task<ApiResponse<ActivationDto>> CreateAsync(CreateUserRequest request, CancellationToken ct);

    /// <summary>Si l'adresse d'un compte pas encore activé change, un nouveau lien est envoyé et l'ancien annulé.</summary>
    Task<ApiResponse<ActivationDto>> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct);

    Task<ApiResponse> SetRolesAsync(Guid id, IReadOnlyList<Guid> roleIds, CancellationToken ct);

    Task<ApiResponse> SetDisabledAsync(Guid id, bool isDisabled, CancellationToken ct);

    Task<ApiResponse<ActivationDto>> RenewActivationLinkAsync(Guid id, CancellationToken ct);
}
