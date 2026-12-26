using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>« J'ai une information », sans compte.</summary>
public interface IPublicFeedbackService
{
    Task<ApiResponse> SendAsync(string code, PublicFeedbackRequest request, CancellationToken ct);
}
