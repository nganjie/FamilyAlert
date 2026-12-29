using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface IRoleService
{
    Task<ApiResponse<IReadOnlyList<RoleDto>>> ListAsync(CancellationToken ct);

    Task<ApiResponse<Guid>> CreateAsync(CreateRoleRequest request, CancellationToken ct);

    Task<ApiResponse> UpdateAsync(Guid id, UpdateRoleRequest request, CancellationToken ct);
}
