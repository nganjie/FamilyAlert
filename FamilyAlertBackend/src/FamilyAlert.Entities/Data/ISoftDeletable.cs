namespace FamilyAlert.Entities.Data;

/// <summary>Entité masquée au lieu d'être effacée quand on la supprime.</summary>
public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; set; }
}
