using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Décisions du superadmin sur les établissements.</summary>
public interface IEstablishmentReviewService
{
    Task<ApiResponse<PaginatedResponse<EstablishmentListItemDto>>> SearchAsync(EstablishmentFilter filter, CancellationToken ct);

    Task<ApiResponse<EstablishmentDetailDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Active l'établissement et crée ses rôles et son premier administrateur : tout, ou rien.</summary>
    Task<ApiResponse<ActivationDto>> ApproveAsync(Guid id, CancellationToken ct);

    /// <summary>Ajoute un établissement sans demande préalable : il est actif aussitôt, comme après une acceptation.</summary>
    Task<ApiResponse<CreatedEstablishmentDto>> CreateAsync(EstablishmentRequest request, CancellationToken ct);

    Task<ApiResponse<EmailOutcomeDto>> RejectAsync(Guid id, string reason, CancellationToken ct);

    Task<ApiResponse> SuspendAsync(Guid id, string reason, CancellationToken ct);

    Task<ApiResponse> ReactivateAsync(Guid id, CancellationToken ct);

    Task<ApiResponse> UpdateIdentityAsync(Guid id, UpdateEstablishmentIdentityRequest request, CancellationToken ct);
}
