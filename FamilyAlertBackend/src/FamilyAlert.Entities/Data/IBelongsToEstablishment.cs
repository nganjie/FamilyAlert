namespace FamilyAlert.Entities.Data;

/// <summary>Entité de plateforme dont les actions figurent dans le journal d'un établissement.</summary>
public interface IBelongsToEstablishment
{
    Guid? RelatedEstablishmentId { get; }
}
