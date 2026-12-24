using FamilyAlert.Entities.Data;

namespace FamilyAlert.Api.Services;

/// <summary>
/// Version provisoire : personne n'est connecté, donc aucune donnée d'établissement n'est accessible.
/// La fonctionnalité « comptes-etablissements » y lira l'utilisateur.
/// </summary>
public sealed class CurrentContext(IHttpContextAccessor accessor) : ICurrentContext
{
    public Guid? EstablishmentId => null;

    public Guid? ActorId => null;

    public ActorType ActorType => accessor.HttpContext is null ? ActorType.System : ActorType.Public;
}
