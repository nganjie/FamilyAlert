using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Examen d'une piste par l'établissement du dossier (DA-02 §4.14).</summary>
public interface IMatchService
{
    Task<ApiResponse<PaginatedResponse<MatchListItemDto>>> SearchAsync(MatchFilter filter, CancellationToken ct);

    /// <summary>Premières pistes à examiner ; vide sans la permission.</summary>
    Task<MatchToDoDto> ListToDoAsync(int count, CancellationToken ct);

    Task<ApiResponse<MatchDetailDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Piste sérieuse : une information à vérifier s'ajoute au dossier.</summary>
    Task<ApiResponse<MatchDetailDto>> AcceptAsync(Guid id, CancellationToken ct);

    /// <summary>Vérifiée par l'établissement : la demande est résolue et ses analyses s'arrêtent.</summary>
    Task<ApiResponse<MatchDetailDto>> ConfirmAsync(Guid id, CancellationToken ct);

    /// <summary>Ce dossier ne sera plus proposé pour cette demande (RG-26).</summary>
    Task<ApiResponse<MatchDetailDto>> DismissAsync(Guid id, string? comment, CancellationToken ct);

    /// <summary>Coordonnées du demandeur. Chaque lecture est journalisée (RG-24).</summary>
    Task<ApiResponse<CallerContactDto>> ViewContactAsync(Guid id, CancellationToken ct);

    /// <summary>Signale la demande au superadmin.</summary>
    Task<ApiResponse> ReportAsync(Guid id, string comment, CancellationToken ct);
}
