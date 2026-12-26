using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface ICaseTypeService
{
    Task<ApiResponse<CaseTypeListDto>> ListAsync(CancellationToken ct);

    /// <summary>Champs, repères et motifs que les types de cas peuvent utiliser.</summary>
    ApiResponse<CaseDictionaryDto> GetDictionary();

    Task<ApiResponse> UpdateAsync(Guid id, UpdateCaseTypeRequest request, CancellationToken ct);

    /// <summary>Compose le modèle avec une fiche fictive. N'enregistre rien.</summary>
    ApiResponse<ReleasePreviewDto> Preview(PreviewReleaseRequest request);

    /// <summary>Ajoute les types du catalogue que l'établissement n'a pas encore. Sans effet s'il les a tous.</summary>
    Task<ApiResponse> AddMissingAsync(CancellationToken ct);
}
