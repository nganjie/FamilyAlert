namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Garantit qu'un établissement garde toujours une personne capable de l'administrer.</summary>
public interface IAdministratorGuard
{
    /// <summary>
    /// À appeler avant toute lecture des droits à modifier. Le changement devient exclusif : si un autre changement de
    /// droits est enregistré entre-temps, l'enregistrement échoue en <c>ConcurrentUpdate</c>.
    /// </summary>
    Task LockRightsAsync(CancellationToken ct);

    /// <summary>Reste-t-il un administrateur, sans compter cette personne ou ce rôle ?</summary>
    Task<bool> HasAnotherAsync(Guid? exceptUserId, Guid? exceptRoleId, CancellationToken ct);
}
