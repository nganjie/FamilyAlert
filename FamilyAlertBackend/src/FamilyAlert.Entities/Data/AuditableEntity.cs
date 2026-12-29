namespace FamilyAlert.Entities.Data;

/// <summary>Entité datée, attribuée et journalisée. Ces valeurs sont renseignées par le contexte, jamais par un service.</summary>
public abstract class AuditableEntity : EntityBase
{
    public DateTimeOffset CreatedAt { get; internal set; }

    public Guid? CreatedBy { get; internal set; }

    public DateTimeOffset UpdatedAt { get; internal set; }

    public Guid? UpdatedBy { get; internal set; }
}
