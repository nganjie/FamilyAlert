using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface IAuthService
{
    Task<ApiResponse<SignInDto>> LoginAsync(LoginRequest request, CancellationToken ct);

    Task<ApiResponse<SignInDto>> VerifyDeviceAsync(VerifyDeviceRequest request, CancellationToken ct);

    Task LogoutAsync(CancellationToken ct);
}
