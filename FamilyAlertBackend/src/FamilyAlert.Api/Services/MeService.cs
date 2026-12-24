using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class MeService(IRepository repository, ICurrentUserService currentUser) : BaseRepository(repository), IMeService
{
    public async Task<ApiResponse<MeDto>> GetAsync(CancellationToken ct)
    {
        var account = await Repository.Query<Account>()
            .Where(a => a.Id == currentUser.AccountId)
            .Select(a => new { a.Email, a.EstablishmentId, EstablishmentName = a.Establishment == null ? null : a.Establishment.Name })
            .SingleAsync(ct);
        var user = await Repository.Query<User>()
            .Where(u => u.Id == currentUser.AccountId)
            .Select(u => new { u.Name, u.Phone })
            .SingleOrDefaultAsync(ct);
        return ApiResponse<MeDto>.Ok(new MeDto(
            currentUser.AccountId,
            currentUser.IsSuperAdmin,
            account.Email,
            user?.Name,
            user?.Phone,
            account.EstablishmentId,
            account.EstablishmentName,
            currentUser.Permissions));
    }

    public async Task<ApiResponse> UpdateAsync(UpdateMeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await Repository.Track<User>().SingleOrDefaultAsync(u => u.Id == currentUser.AccountId, ct) is not { } user)
        {
            // Un superadmin n'a ni nom ni téléphone.
            return ApiResponse.Fail(UserErrorCodes.NotFound);
        }

        user.Name = request.Name.Trim();
        user.Phone = PhoneNumbers.Normalize(request.Phone)!;
        await Repository.SaveAsync(ct);
        return ApiResponse.Ok();
    }
}
