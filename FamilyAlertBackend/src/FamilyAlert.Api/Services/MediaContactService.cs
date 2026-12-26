using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class MediaContactService(IRepository repository, ICurrentUserService currentUser)
    : BaseRepository(repository), IMediaContactService
{
    public async Task<ApiResponse<MediaSettingsDto>> GetAsync(CancellationToken ct)
    {
        var message = await Repository.Query<Establishment>()
            .Where(e => e.Id == currentUser.EstablishmentId)
            .Select(e => e.MediaMessage)
            .SingleAsync(ct);
        var contacts = await Repository.Query<MediaContact>()
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Id)
            .Select(m => new MediaContactDto(m.Id, m.Name, m.Email, m.Version))
            .ToListAsync(ct);
        return ApiResponse<MediaSettingsDto>.Ok(new MediaSettingsDto(message, contacts));
    }

    public async Task<ApiResponse> CreateAsync(SaveMediaContactRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await Repository.Query<MediaContact>().CountAsync(ct) >= ChannelLimits.MediaContacts)
        {
            return ApiResponse.Fail(MediaContactErrorCodes.TooMany);
        }

        Repository.Add(new MediaContact { Name = request.Name.Trim(), Email = AccountService.Normalize(request.Email) });
        return await SaveAsync(ct);
    }

    public async Task<ApiResponse> UpdateAsync(Guid id, SaveMediaContactRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await Repository.Track<MediaContact>().SingleOrDefaultAsync(m => m.Id == id, ct) is not { } contact)
        {
            return ApiResponse.Fail(MediaContactErrorCodes.NotFound);
        }

        Repository.ExpectVersion(contact, request.Version);
        contact.Name = request.Name.Trim();
        contact.Email = AccountService.Normalize(request.Email);
        return await SaveAsync(ct);
    }

    public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Track<MediaContact>().SingleOrDefaultAsync(m => m.Id == id, ct) is not { } contact)
        {
            return ApiResponse.Fail(MediaContactErrorCodes.NotFound);
        }

        Repository.Remove(contact);
        return await SaveAsync(ct);
    }

    public async Task<ApiResponse> SaveMessageAsync(SaveMediaMessageRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var establishment = await Repository.Track<Establishment>().SingleAsync(e => e.Id == currentUser.EstablishmentId, ct);
        establishment.MediaMessage = Text.TrimToNull(request.Message);
        return await SaveAsync(ct);
    }

    private async Task<ApiResponse> SaveAsync(CancellationToken ct) => await Repository.SaveAsync(ct) switch
    {
        SaveOutcome.Saved => ApiResponse.Ok(),
        SaveOutcome.UniqueViolation => ApiResponse.Fail(MediaContactErrorCodes.EmailTaken),
        _ => ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate),
    };
}
