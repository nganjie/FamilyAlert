namespace FamilyAlert.Entities.Data;

/// <summary>
/// Donnée appartenant à un seul établissement (RG-16). Le contexte renseigne <see cref="EstablishmentId"/>
/// à la création, filtre les lectures et refuse toute écriture visant un autre établissement.
/// </summary>
public abstract class EstablishmentEntity : AuditableEntity
{
    public Guid EstablishmentId { get; internal set; }
}
