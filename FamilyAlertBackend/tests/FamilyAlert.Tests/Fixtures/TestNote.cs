using FamilyAlert.Entities.Data;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>Entité fictive : elle porte les mécanismes communs sans dépendre d'une fonctionnalité.</summary>
public sealed class TestNote : EstablishmentEntity, ISoftDeletable, IVersioned
{
    /// <summary>Unique dans l'établissement ; valeur écrite dans le journal.</summary>
    public required string Reference { get; set; }

    /// <summary>Donnée personnelle : seul le nom du champ va dans le journal.</summary>
    public string? PersonName { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public uint Version { get; private set; }
}
