using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Coordonnées de l'établissement de l'utilisateur connecté.</summary>
public interface IEstablishmentProfileService
{
    Task<ApiResponse<EstablishmentProfileDto>> GetAsync(CancellationToken ct);

    Task<ApiResponse> UpdateAsync(UpdateEstablishmentProfileRequest request, CancellationToken ct);
}
