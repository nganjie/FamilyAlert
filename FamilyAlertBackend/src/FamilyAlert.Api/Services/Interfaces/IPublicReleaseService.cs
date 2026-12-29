using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Ce que tout le monde peut lire, sans compte.</summary>
public interface IPublicReleaseService
{
    Task<ApiResponse<PaginatedResponse<PublicReleaseListItemDto>>> SearchAsync(PublicReleaseFilter filter, CancellationToken ct);

    Task<ApiResponse<PublicReleasePageDto>> GetAsync(string code, CancellationToken ct);

    /// <summary>Compte une consultation ou un partage d'un avis en ligne, sans rien retenir du visiteur.</summary>
    Task<ApiResponse> CountAsync(string code, PageCountKind kind, CancellationToken ct);

    /// <summary>Établissements qui ont au moins un avis en ligne.</summary>
    Task<ApiResponse<IReadOnlyList<PublicEstablishmentDto>>> ListEstablishmentsAsync(CancellationToken ct);

    /// <summary>Adresses des avis en ligne, les plus récents d'abord, dans la limite d'un plan de site.</summary>
    Task<IReadOnlyList<PublicReleaseAddressDto>> ListOnlineAsync(CancellationToken ct);
}
