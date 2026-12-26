using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Mise en ligne et retrait d'un avis. La page publique est toujours active (RP-09).</summary>
public interface IPublicationService
{
    /// <summary>Publie une version approuvée, à la place de celle en ligne s'il y en a une.</summary>
    Task<ApiResponse<CaseDetailDto>> PublishAsync(Guid caseId, int number, bool sendToMedia, CancellationToken ct);

    Task<ApiResponse<CaseDetailDto>> WithdrawAsync(Guid caseId, int number, WithdrawReleaseRequest request, CancellationToken ct);
}
