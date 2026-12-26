using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Ce que tout le monde peut lire, sans compte.</summary>
public interface IPublicReleaseService
{
    Task<ApiResponse<PaginatedResponse<PublicReleaseListItemDto>>> SearchAsync(PublicReleaseFilter filter, CancellationToken ct);

    Task<ApiResponse<PublicReleasePageDto>> GetAsync(string code, CancellationToken ct);

    /// <summary>Établissements qui ont au moins un avis en ligne.</summary>
    Task<ApiResponse<IReadOnlyList<PublicEstablishmentDto>>> ListEstablishmentsAsync(CancellationToken ct);
}
