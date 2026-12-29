using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface IEstablishmentRegistrationService
{
    Task<ApiResponse> RegisterAsync(EstablishmentRequest request, CancellationToken ct);
}
