using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Personne connectée. Ses droits sont relus en base à chaque requête.</summary>
public interface ICurrentUserService : ICurrentContext
{
    /// <summary>Compte connecté ; à n'appeler que dans une route qui exige une connexion.</summary>
    Guid AccountId { get; }

    Guid? SessionId { get; }

    bool IsSuperAdmin { get; }

    IReadOnlyList<Permission> Permissions { get; }

    bool Has(Permission permission);

    /// <summary>Désigne l'auteur de l'opération. Réservé aux services de compte.</summary>
    void SignIn(Guid accountId, AccountKind kind, Guid? establishmentId, Guid? sessionId = null);

    void SetPermissions(IReadOnlyList<Permission> permissions);
}
