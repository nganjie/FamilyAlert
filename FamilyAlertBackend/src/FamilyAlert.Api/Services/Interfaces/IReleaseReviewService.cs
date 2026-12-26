using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Décision sur un avis en attente. La première fait foi (RP-D2).</summary>
public interface IReleaseReviewService
{
    /// <param name="number">Version lue par la personne : une autre version n'est jamais approuvée à sa place.</param>
    Task<ApiResponse<CaseDetailDto>> ApproveAsync(Guid caseId, int number, CancellationToken ct);

    Task<ApiResponse<CaseDetailDto>> ReturnAsync(Guid caseId, int number, ReturnReleaseRequest request, CancellationToken ct);
}
