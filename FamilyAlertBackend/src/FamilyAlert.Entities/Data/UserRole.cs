namespace FamilyAlert.Entities.Data;

/// <summary>Rôle tenu par un utilisateur. Les deux doivent être relus dans l'établissement avant d'être reliés.</summary>
public sealed class UserRole : EstablishmentEntity
{
    public required Guid UserId { get; init; }

    public User User { get; private set; } = null!;

    public required Guid RoleId { get; init; }

    public Role Role { get; private set; } = null!;
}
