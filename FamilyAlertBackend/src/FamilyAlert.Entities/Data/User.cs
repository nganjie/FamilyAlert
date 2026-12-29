namespace FamilyAlert.Entities.Data;

/// <summary>Personne d'un établissement. Même identifiant que son <see cref="Account"/>.</summary>
public sealed class User : EstablishmentEntity
{
    public User(Guid id) => Id = id;

    public Account Account { get; private set; } = null!;

    public required string Name { get; set; }

    public required string Phone { get; set; }

    public ICollection<UserRole> Roles { get; } = [];
}
