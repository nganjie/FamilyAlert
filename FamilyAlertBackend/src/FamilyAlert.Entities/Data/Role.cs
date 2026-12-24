using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Ensemble nommé de permissions, propre à un établissement.</summary>
public sealed class Role : EstablishmentEntity, IVersioned
{
    public required string Name { get; set; }

    /// <summary>Calculé par la base : unicité sans tenir compte de la casse.</summary>
    public string NormalizedName { get; private set; } = null!;

    /// <summary>À remplacer, jamais à modifier sur place. Voir <see cref="FamilyAlert.Models.Permissions.Normalize"/>.</summary>
    public required List<Permission> Permissions { get; set; }

    /// <summary>Un rôle désactivé ne donne plus aucune permission.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<UserRole> Users { get; } = [];

    public uint Version { get; private set; }
}
