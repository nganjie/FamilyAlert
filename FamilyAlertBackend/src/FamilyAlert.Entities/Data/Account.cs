namespace FamilyAlert.Entities.Data;

public enum AccountKind
{
    User,
    SuperAdmin,
}

/// <summary>
/// Moyen de connexion, de niveau plateforme : aucun filtre ne l'isole, donc seuls les services de compte l'interrogent
/// (docs/ARCHITECTURE.md). Le nom et les droits d'un utilisateur sont dans <see cref="User"/>.
/// </summary>
public sealed class Account : AuditableEntity, IVersioned, IBelongsToEstablishment
{
    public required AccountKind Kind { get; init; }

    /// <summary>Vide pour un superadmin.</summary>
    public Guid? EstablishmentId { get; init; }

    public Establishment? Establishment { get; private set; }

    /// <summary>En minuscules, unique sur la plateforme.</summary>
    public required string Email { get; set; }

    public string? PasswordHash { get; set; }

    public DateTimeOffset? ActivatedAt { get; set; }

    public DateTimeOffset? DisabledAt { get; set; }

    public int FailedSignIns { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public DateTimeOffset? LastSignInAt { get; set; }

    public uint Version { get; private set; }

    public Guid? RelatedEstablishmentId => EstablishmentId;
}
