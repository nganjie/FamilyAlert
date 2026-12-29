namespace FamilyAlert.Entities.Data;

public enum AuditAction
{
    Created,
    Updated,
    Deleted,
    SignedIn,
    SignInFailed,
    SignedOut,
    PasswordChanged,

    /// <summary>Coordonnées d'un appelant affichées.</summary>
    ContactViewed,
}

/// <summary>
/// Champ modifié. <see cref="Masked"/> indique que la valeur a changé sans être écrite : c'est le cas par défaut,
/// pour que les données d'une personne ne survivent pas dans le journal après leur suppression (RG-12).
/// </summary>
public sealed record AuditChange(string Field, bool Masked, string? OldValue = null, string? NewValue = null);

/// <summary>Ligne du journal des actions (RG-10). Écrite par le contexte ; la base refuse de la modifier.</summary>
public sealed class AuditLogEntry : EntityBase
{
    public required DateTimeOffset OccurredAt { get; init; }

    public required ActorType ActorType { get; init; }

    public Guid? ActorId { get; init; }

    /// <summary>Vide pour une action de niveau plateforme.</summary>
    public Guid? EstablishmentId { get; init; }

    public required string EntityType { get; init; }

    public required Guid EntityId { get; init; }

    public required AuditAction Action { get; init; }

    public required IReadOnlyList<AuditChange> Changes { get; init; }
}
