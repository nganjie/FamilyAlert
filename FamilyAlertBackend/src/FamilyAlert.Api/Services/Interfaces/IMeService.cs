using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Compte de la personne connectée.</summary>
public interface IMeService
{
    Task<ApiResponse<MeDto>> GetAsync(CancellationToken ct);

    Task<ApiResponse> UpdateAsync(UpdateMeRequest request, CancellationToken ct);
}
