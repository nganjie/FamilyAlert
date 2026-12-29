using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class AdministratorGuard(IRepository repository, ICurrentUserService currentUser)
    : BaseRepository(repository), IAdministratorGuard
{
    public async Task LockRightsAsync(CancellationToken ct)
        => (await Repository.Track<Establishment>().SingleAsync(e => e.Id == currentUser.EstablishmentId, ct)).RightsRevision++;

    public Task<bool> HasAnotherAsync(Guid? exceptUserId, Guid? exceptRoleId, CancellationToken ct)
        => Repository.Query<User>().Administrators(exceptRoleId).AnyAsync(u => u.Id != exceptUserId, ct);
}
