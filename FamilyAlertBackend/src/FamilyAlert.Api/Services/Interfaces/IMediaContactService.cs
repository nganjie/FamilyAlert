using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface IMediaContactService
{
    Task<ApiResponse<MediaSettingsDto>> GetAsync(CancellationToken ct);

    Task<ApiResponse> CreateAsync(SaveMediaContactRequest request, CancellationToken ct);

    Task<ApiResponse> UpdateAsync(Guid id, SaveMediaContactRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct);

    Task<ApiResponse> SaveMessageAsync(SaveMediaMessageRequest request, CancellationToken ct);
}
