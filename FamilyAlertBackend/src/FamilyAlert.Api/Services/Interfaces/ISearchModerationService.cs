using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Demandes de recherche vues par le superadmin : jamais le demandeur ni les dossiers (RG-27).</summary>
public interface ISearchModerationService
{
    Task<ApiResponse<PaginatedResponse<SearchListItemDto>>> SearchAsync(SearchFilter filter, CancellationToken ct);

    Task<ApiResponse<SearchDetailDto>> GetAsync(Guid id, CancellationToken ct);

    Task<ApiResponse<SearchDetailDto>> DisableAsync(Guid id, DisableSearchRequest request, CancellationToken ct);

    /// <summary>Rien d'anormal : les signalements sont classés.</summary>
    Task<ApiResponse<SearchDetailDto>> ClearReportsAsync(Guid id, CancellationToken ct);

    Task<ApiResponse<SearchOverviewDto>> GetOverviewAsync(CancellationToken ct);

    Task<ApiResponse<SearchOverviewDto>> SaveSettingsAsync(MatchingSettingsDto request, CancellationToken ct);
}
