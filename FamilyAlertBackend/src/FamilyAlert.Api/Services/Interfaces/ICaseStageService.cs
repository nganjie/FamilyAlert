using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Suspension et clôture d'un dossier.</summary>
public interface ICaseStageService
{
    /// <summary>Retire l'avis en ligne et annule celui qui attend.</summary>
    Task<ApiResponse<CaseDetailDto>> CloseAsync(Guid id, CloseCaseRequest request, CancellationToken ct);

    Task<ApiResponse<CaseDetailDto>> ReopenAsync(Guid id, CancellationToken ct);

    /// <summary>Masque l'avis jusqu'à la reprise.</summary>
    Task<ApiResponse<CaseDetailDto>> SuspendAsync(Guid id, SuspendCaseRequest request, CancellationToken ct);

    Task<ApiResponse<CaseDetailDto>> ResumeAsync(Guid id, CancellationToken ct);

    /// <summary>L'avis en ligne reste d'actualité : le délai sans activité repart de zéro.</summary>
    Task<ApiResponse> ConfirmCurrentAsync(Guid id, CancellationToken ct);
}
