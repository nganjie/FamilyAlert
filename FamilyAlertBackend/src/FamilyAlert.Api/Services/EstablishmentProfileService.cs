using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class EstablishmentProfileService(IRepository repository, ICurrentUserService currentUser)
    : BaseRepository(repository), IEstablishmentProfileService
{
    public async Task<ApiResponse<EstablishmentProfileDto>> GetAsync(CancellationToken ct)
        => ApiResponse<EstablishmentProfileDto>.Ok(await Repository.Query<Establishment>()
            .Where(e => e.Id == currentUser.EstablishmentId)
            .Select(EstablishmentExtensions.ToProfile)
            .SingleAsync(ct));

    public async Task<ApiResponse> UpdateAsync(UpdateEstablishmentProfileRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var establishment = await Repository.Track<Establishment>().SingleAsync(e => e.Id == currentUser.EstablishmentId, ct);
        Repository.ExpectVersion(establishment, request.Version);
        establishment.Region = request.Region;
        establishment.City = request.City.Trim();
        establishment.Address = Text.TrimToNull(request.Address);
        establishment.Phone = PhoneNumbers.Normalize(request.Phone)!;
        establishment.Email = AccountService.Normalize(request.Email);
        establishment.AllowsSelfApproval = request.AllowsSelfApproval;
        establishment.QuietDays = request.QuietDays;
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
    }
}
