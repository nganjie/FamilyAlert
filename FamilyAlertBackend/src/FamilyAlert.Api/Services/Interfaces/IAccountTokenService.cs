using FamilyAlert.Entities.Data;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Liens, codes et appareils reconnus. Rien n'est enregistré ici : l'appelant enregistre avec son opération.</summary>
public interface IAccountTokenService
{
    /// <summary>Prépare un lien et annule les précédents du même usage. Renvoie l'adresse complète, connue seulement maintenant.</summary>
    Task<string> IssueLinkAsync(Guid accountId, AccountTokenPurpose purpose, CancellationToken ct);

    /// <summary>Compte suivi, ou rien si le lien est inconnu, expiré ou déjà utilisé. Le lien est marqué utilisé.</summary>
    Task<Account?> ConsumeLinkAsync(string token, AccountTokenPurpose purpose, CancellationToken ct);

    Task<(Guid ChallengeId, string Code)> IssueCodeAsync(Guid accountId, CancellationToken ct);

    /// <summary>
    /// Vérifie un code et enregistre l'essai avant de répondre : des essais simultanés ne donnent pas de chances en plus.
    /// </summary>
    Task<Guid?> VerifyCodeAsync(Guid challengeId, string code, CancellationToken ct);

    /// <summary>Dispense de code la prochaine connexion du compte, si elle suit de peu. Réservé à la commande du serveur.</summary>
    void IssueConsolePass(Guid accountId);

    /// <summary>Vrai si le compte a une dispense valable ; elle est alors marquée utilisée.</summary>
    Task<bool> ConsumeConsolePassAsync(Guid accountId, CancellationToken ct);

    /// <summary>Reconnaît l'appareil pour 30 jours et renvoie le jeton qu'il doit garder.</summary>
    string TrustDevice(Guid accountId);

    Task<bool> IsTrustedDeviceAsync(Guid accountId, string? deviceToken, CancellationToken ct);

    /// <summary>Annule tous les liens, codes et appareils reconnus du compte.</summary>
    Task RevokeAllAsync(Guid accountId, CancellationToken ct);
}
