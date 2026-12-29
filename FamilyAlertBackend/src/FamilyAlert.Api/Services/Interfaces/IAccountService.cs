using FamilyAlert.Entities.Data;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Ce que les autres services peuvent faire d'un compte. Rien n'est enregistré ici.</summary>
public interface IAccountService
{
    Task<bool> IsEmailTakenAsync(string email, CancellationToken ct);

    Account Create(string email, AccountKind kind, Guid? establishmentId);

    /// <summary>Prépare la fermeture des sessions et l'annulation des liens, codes et appareils reconnus.</summary>
    Task RevokeAccessAsync(Guid accountId, Guid? exceptSessionId, CancellationToken ct);

    /// <summary>Prépare une ligne du journal sur le compte.</summary>
    void Log(Account account, AuditAction action);
}
