namespace FamilyAlert.Entities.Data;

/// <summary>Base de toutes les entités. L'identifiant est un UUID v7 généré par l'application : ordonné dans le temps.</summary>
public abstract class EntityBase
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
