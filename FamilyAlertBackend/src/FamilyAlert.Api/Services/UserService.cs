using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

/// <summary>Un compte n'est jamais cherché directement, seulement à travers son <see cref="User"/>, qui est isolé.</summary>
public sealed class UserService(
    IRepository repository,
    ICurrentUserService currentUser,
    IAdministratorGuard administrators,
    IAccountService accounts,
    IAccountTokenService tokens,
    IEmailSender email,
    TimeProvider clock)
    : BaseRepository(repository), IUserService
{
    public async Task<ApiResponse<PaginatedResponse<UserListItemDto>>> SearchAsync(UserFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var page = await Repository.Query<User>()
            .Search(filter.Q)
            .WithRole(filter.Role)
            .InState(filter.State)
            .Sort(filter.Sort)
            .Select(UserExtensions.ToListItem)
            .PaginateAsync(filter, ct);
        return ApiResponse<PaginatedResponse<UserListItemDto>>.Ok(page);
    }

    public async Task<ApiResponse<ActivationDto>> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var roleIds = request.RoleIds.Distinct().ToList();
        if (await FindRoleRefusalAsync(roleIds, heldRoleIds: [], ct) is { } code)
        {
            return Fail(code);
        }

        if (await accounts.IsEmailTakenAsync(request.Email, ct))
        {
            return Fail(AccountErrorCodes.EmailUnavailable);
        }

        var account = accounts.Create(request.Email, AccountKind.User, currentUser.EstablishmentId);
        Repository.Add(new User(account.Id) { Name = request.Name.Trim(), Phone = PhoneNumbers.Normalize(request.Phone)! });
        Repository.AddRange(roleIds.Select(roleId => new UserRole { UserId = account.Id, RoleId = roleId }));
        return await SaveWithLinkAsync(account, ct);
    }

    public async Task<ApiResponse<ActivationDto>> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await FindAsync(id, ct) is not { } user)
        {
            return Fail(UserErrorCodes.NotFound);
        }

        user.Name = request.Name.Trim();
        user.Phone = PhoneNumbers.Normalize(request.Phone)!;

        var address = AccountService.Normalize(request.Email);
        if (address == user.Account.Email)
        {
            await Repository.SaveAsync(ct);
            return new ApiResponse<ActivationDto> { Success = true };
        }

        if (user.Account.ActivatedAt is not null)
        {
            return Fail(AccountErrorCodes.EmailLocked);
        }

        if (user.Account.DisabledAt is not null)
        {
            return Fail(AuthErrorCodes.AccountDisabled);
        }

        if (await accounts.IsEmailTakenAsync(address, ct))
        {
            return Fail(AccountErrorCodes.EmailUnavailable);
        }

        user.Account.Email = address;
        return await SaveWithLinkAsync(user.Account, ct);
    }

    public async Task<ApiResponse> SetRolesAsync(Guid id, IReadOnlyList<Guid> roleIds, CancellationToken ct)
    {
        await administrators.LockRightsAsync(ct);
        var user = await Repository.Track<User>().Include(u => u.Roles).SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return ApiResponse.Fail(UserErrorCodes.NotFound);
        }

        var wanted = roleIds.ToHashSet();
        var held = user.Roles.Select(r => r.RoleId).ToHashSet();
        if (await FindRoleRefusalAsync([.. wanted], held, ct) is { } code)
        {
            return ApiResponse.Fail(code);
        }

        var administers = await Repository.Query<Role>()
            .AnyAsync(r => wanted.Contains(r.Id) && r.IsActive && r.Permissions.Contains(Permission.Administer), ct);
        if (!administers && !await administrators.HasAnotherAsync(exceptUserId: id, exceptRoleId: null, ct))
        {
            return ApiResponse.Fail(UserErrorCodes.LastAdministrator);
        }

        foreach (var removed in user.Roles.Where(r => !wanted.Contains(r.RoleId)).ToList())
        {
            Repository.Remove(removed);
        }

        Repository.AddRange(wanted.Except(held).Select(roleId => new UserRole { UserId = id, RoleId = roleId }));
        return await SaveRightsAsync(ct);
    }

    public async Task<ApiResponse> SetDisabledAsync(Guid id, bool isDisabled, CancellationToken ct)
    {
        await administrators.LockRightsAsync(ct);
        if (await FindAsync(id, ct) is not { } user)
        {
            return ApiResponse.Fail(UserErrorCodes.NotFound);
        }

        if (isDisabled == (user.Account.DisabledAt is not null))
        {
            return ApiResponse.Ok();
        }

        if (isDisabled)
        {
            if (id == currentUser.AccountId)
            {
                return ApiResponse.Fail(UserErrorCodes.CannotDisableSelf);
            }

            if (!await administrators.HasAnotherAsync(exceptUserId: id, exceptRoleId: null, ct))
            {
                return ApiResponse.Fail(UserErrorCodes.LastAdministrator);
            }

            await accounts.RevokeAccessAsync(id, exceptSessionId: null, ct);
        }

        user.Account.DisabledAt = isDisabled ? clock.GetUtcNow() : null;
        return await SaveRightsAsync(ct);
    }

    public async Task<ApiResponse<ActivationDto>> RenewActivationLinkAsync(Guid id, CancellationToken ct)
    {
        if (await FindAsync(id, ct) is not { } user)
        {
            return Fail(UserErrorCodes.NotFound);
        }

        if (user.Account.DisabledAt is not null)
        {
            return Fail(AuthErrorCodes.AccountDisabled);
        }

        return user.Account.ActivatedAt is null ? await SaveWithLinkAsync(user.Account, ct) : Fail(AccountErrorCodes.AlreadyActivated);
    }

    private static ApiResponse<ActivationDto> Fail(string code) => ApiResponse<ActivationDto>.Fail(code);

    private Task<User?> FindAsync(Guid id, CancellationToken ct)
        => Repository.Track<User>().Include(u => u.Account).SingleOrDefaultAsync(u => u.Id == id, ct);

    /// <summary>Un rôle désactivé peut être conservé, mais pas donné.</summary>
    private async Task<string?> FindRoleRefusalAsync(List<Guid> roleIds, HashSet<Guid> heldRoleIds, CancellationToken ct)
    {
        if (roleIds.Count == 0)
        {
            return UserErrorCodes.RoleRequired;
        }

        var found = await Repository.Query<Role>().Where(r => roleIds.Contains(r.Id)).Select(r => new { r.Id, r.IsActive }).ToListAsync(ct);
        if (found.Count != roleIds.Count)
        {
            return RoleErrorCodes.NotFound;
        }

        return found.Any(r => !r.IsActive && !heldRoleIds.Contains(r.Id)) ? RoleErrorCodes.Inactive : null;
    }

    private async Task<ApiResponse> SaveRightsAsync(CancellationToken ct)
        => await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);

    private async Task<ApiResponse<ActivationDto>> SaveWithLinkAsync(Account account, CancellationToken ct)
    {
        var (id, address) = (account.Id, account.Email);
        var link = await tokens.IssueLinkAsync(id, AccountTokenPurpose.Activation, ct);
        return await Repository.SaveAsync(ct) switch
        {
            SaveOutcome.Saved => ApiResponse<ActivationDto>.Ok(
                new ActivationDto(id, link, await email.SendAsync(EmailTemplates.Activation(address, link), ct))),
            SaveOutcome.UniqueViolation => Fail(AccountErrorCodes.EmailUnavailable),
            _ => Fail(CommonErrorCodes.ConcurrentUpdate),
        };
    }
}
