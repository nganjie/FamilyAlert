using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface ISessionService
{
    /// <summary>Prépare une session et supprime celles du compte qui sont finies. L'appelant enregistre.</summary>
    Task<SessionDto> OpenAsync(Guid accountId, bool isPersonalDevice, CancellationToken ct);

    /// <summary>
    /// Rétablit l'utilisateur d'un jeton, avec ses droits du moment. Faux si la session est finie, le compte désactivé
    /// ou l'établissement suspendu.
    /// </summary>
    Task<bool> RestoreAsync(Guid accountId, Guid sessionId, CancellationToken ct);

    /// <summary>Droits donnés par les rôles actifs, dans l'établissement en cours.</summary>
    Task<IReadOnlyList<Permission>> ReadPermissionsAsync(Guid accountId, CancellationToken ct);

    Task<SessionDto?> RefreshAsync(CancellationToken ct);

    /// <summary>Prépare la fermeture des sessions du compte. L'appelant enregistre.</summary>
    Task RevokeAsync(Guid accountId, Guid? exceptSessionId, CancellationToken ct);

    /// <summary>Prépare la fermeture de la session en cours. L'appelant enregistre.</summary>
    Task CloseCurrentAsync(CancellationToken ct);
}
