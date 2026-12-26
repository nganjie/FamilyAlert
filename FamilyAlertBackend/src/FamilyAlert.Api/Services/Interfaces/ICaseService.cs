using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface ICaseService
{
    Task<ApiResponse<PaginatedResponse<CaseListItemDto>>> SearchAsync(CaseFilter filter, CancellationToken ct);

    /// <summary>Ce qui attend la personne connectée, selon ses permissions.</summary>
    Task<ApiResponse<ToDoDto>> GetToDoAsync(CancellationToken ct);

    /// <summary>Types qu'il est possible de choisir pour un nouveau dossier.</summary>
    Task<ApiResponse<IReadOnlyList<CaseSheetTypeDto>>> ListTypesAsync(CancellationToken ct);

    Task<ApiResponse<CaseDetailDto>> GetAsync(Guid id, CancellationToken ct);

    Task<ApiResponse<CaseDetailDto>> CreateAsync(SaveCaseRequest request, CancellationToken ct);

    /// <summary>Enregistre le brouillon, même incomplet.</summary>
    Task<ApiResponse<CaseDetailDto>> SaveAsync(Guid id, SaveCaseRequest request, CancellationToken ct);

    /// <summary>Fige l'avis dans une nouvelle version, qui attend une décision.</summary>
    Task<ApiResponse<CaseDetailDto>> SubmitAsync(Guid id, SubmitCaseRequest request, CancellationToken ct);

    /// <summary>Reprend un avis en attente ou approuvé, pour le modifier. Une approbation est alors annulée.</summary>
    Task<ApiResponse<CaseDetailDto>> RecallAsync(Guid id, CancellationToken ct);
}
