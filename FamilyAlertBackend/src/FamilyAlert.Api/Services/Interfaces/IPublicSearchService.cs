using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Demande de recherche : dépôt et suivi par le demandeur, sans compte.</summary>
public interface IPublicSearchService
{
    ApiResponse<SearchAvailabilityDto> GetAvailability();

    /// <summary>Enregistre la demande et envoie un code. Elle ne sera analysée qu'après sa confirmation (RG-22).</summary>
    Task<ApiResponse<SearchChallengeDto>> SubmitAsync(SubmitSearchRequest request, CancellationToken ct);

    Task<ApiResponse> ResendCodeAsync(Guid id, CancellationToken ct);

    Task<ApiResponse<SearchSessionDto>> ConfirmAsync(Guid id, string code, CancellationToken ct);

    Task<ApiResponse> SendTrackingCodeAsync(string trackingCode, CancellationToken ct);

    Task<ApiResponse<SearchSessionDto>> OpenSessionAsync(string trackingCode, string code, CancellationToken ct);

    Task<ApiResponse<MySearchDto>> GetMineAsync(string? session, CancellationToken ct);

    Task<ApiResponse<MySearchDto>> UpdateMineAsync(string? session, UpdateSearchRequest request, CancellationToken ct);

    /// <summary>« J'ai retrouvé la personne ».</summary>
    Task<ApiResponse<MySearchDto>> ResolveMineAsync(string? session, CancellationToken ct);

    Task<ApiResponse<MySearchDto>> WithdrawMineAsync(string? session, CancellationToken ct);

    /// <summary>Une seule fois, quand toutes les analyses ont eu lieu.</summary>
    Task<ApiResponse<MySearchDto>> ReactivateMineAsync(string? session, CancellationToken ct);
}
