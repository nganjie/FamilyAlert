namespace FamilyAlert.Api.Services.Interfaces;

public enum SuperAdminChange
{
    Done,
    UsedByEstablishment,
    WeakPassword,
    NotFound,
    LastActive,
    Conflict,
}

public sealed record SuperAdminSummary(string Email, bool IsActivated, bool IsDisabled, DateTimeOffset? LastSignInAt);

public interface ISuperAdminService
{
    /// <summary>Crée le premier superadmin, ou lui renvoie un lien si le précédent a expiré sans servir.</summary>
    Task EnsureFirstAsync(string address, CancellationToken ct);

    /// <summary>
    /// Commande du serveur : crée ou rouvre un superadmin avec ce mot de passe, ferme ses sessions
    /// et dispense de code sa prochaine connexion, pour peu de temps.
    /// </summary>
    Task<SuperAdminChange> SetPasswordAsync(string address, string password, CancellationToken ct);

    /// <summary>Commande du serveur : ferme un compte, sauf s'il est le seul superadmin actif.</summary>
    Task<SuperAdminChange> DisableAsync(string address, CancellationToken ct);

    Task<IReadOnlyList<SuperAdminSummary>> ListAsync(CancellationToken ct);
}
