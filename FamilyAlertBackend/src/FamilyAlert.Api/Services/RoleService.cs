using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class RoleService(IRepository repository, IAdministratorGuard administrators) : BaseRepository(repository), IRoleService
{
    public async Task<ApiResponse<IReadOnlyList<RoleDto>>> ListAsync(CancellationToken ct)
        => ApiResponse<IReadOnlyList<RoleDto>>.Ok(await Repository.Query<Role>()
            .OrderByDescending(r => r.IsActive)
            .ThenBy(r => r.NormalizedName)
            .Select(r => new RoleDto(r.Id, r.Name, r.Permissions, r.IsActive, r.Users.Count, r.Version))
            .ToListAsync(ct));

    public async Task<ApiResponse<Guid>> CreateAsync(CreateRoleRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var role = new Role { Name = request.Name.Trim(), Permissions = Permissions.Normalize(request.Permissions) };
        Repository.Add(role);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<Guid>.Ok(role.Id)
            : ApiResponse<Guid>.Fail(RoleErrorCodes.NameTaken);
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await administrators.LockRightsAsync(ct);
        if (await Repository.Track<Role>().SingleOrDefaultAsync(r => r.Id == id, ct) is not { } role)
        {
            return ApiResponse.Fail(RoleErrorCodes.NotFound);
        }

        var permissions = Permissions.Normalize(request.Permissions);
        var administers = request.IsActive && permissions.Contains(Permission.Administer);
        if (!administers && !await administrators.HasAnotherAsync(exceptUserId: null, exceptRoleId: id, ct))
        {
            return ApiResponse.Fail(UserErrorCodes.LastAdministrator);
        }

        Repository.ExpectVersion(role, request.Version);
        role.Name = request.Name.Trim();
        role.Permissions = permissions;
        role.IsActive = request.IsActive;
        return await Repository.SaveAsync(ct) switch
        {
            SaveOutcome.Saved => ApiResponse.Ok(),
            SaveOutcome.UniqueViolation => ApiResponse.Fail(RoleErrorCodes.NameTaken),
            _ => ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate),
        };
    }
}
