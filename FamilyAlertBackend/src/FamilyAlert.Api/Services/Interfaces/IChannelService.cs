using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public sealed record PosterFile(string Name, byte[] Content);

/// <summary>Diffusion d'un avis hors du site.</summary>
public interface IChannelService
{
    Task<ApiResponse<CaseChannelsDto>> GetAsync(Guid caseId, CancellationToken ct);

    /// <summary>Affiche de la version en ligne.</summary>
    Task<ApiResponse<PosterFile>> GetPosterAsync(Guid caseId, CancellationToken ct);

    /// <summary>L'avis est affiché, ou partagé sur WhatsApp.</summary>
    Task<ApiResponse<CaseChannelsDto>> ConfirmAsync(Guid caseId, Channel channel, CancellationToken ct);

    Task<ApiResponse<CaseChannelsDto>> SendToMediaAsync(Guid caseId, SendToMediaRequest request, CancellationToken ct);

    Task<ApiResponse<CaseChannelsDto>> RetryAsync(Guid caseId, Guid publicationId, CancellationToken ct);

    /// <summary>Retiré à la main, ou échec ignoré.</summary>
    Task<ApiResponse<CaseChannelsDto>> RemoveAsync(Guid caseId, Guid publicationId, CancellationToken ct);

    /// <summary>Demande à tous les médias servis de ne plus diffuser l'avis.</summary>
    Task<ApiResponse<CaseChannelsDto>> StopMediaAsync(Guid caseId, CancellationToken ct);

    /// <summary>Prépare l'envoi à tous les médias, dans l'enregistrement de la publication.</summary>
    Task PrepareAllMediaAsync(ReleaseVersion release, CancellationToken ct);

    /// <summary>À appeler après l'enregistrement.</summary>
    void SendSoon();
}
