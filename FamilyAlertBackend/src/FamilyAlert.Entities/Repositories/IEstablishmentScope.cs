namespace FamilyAlert.Entities.Repositories;

/// <summary>
/// Agit dans un établissement qui n'est pas celui de l'utilisateur. Réservé à l'acceptation d'un établissement par le
/// superadmin et à l'envoi des notifications ; ses appelants sont contrôlés par un test (docs/ARCHITECTURE.md).
/// </summary>
public interface IEstablishmentScope
{
    /// <summary>Le bloc doit contenir son enregistrement : l'isolation est vérifiée à ce moment-là.</summary>
    Task<TResult> RunAsync<TResult>(Guid establishmentId, Func<Task<TResult>> work);
}
