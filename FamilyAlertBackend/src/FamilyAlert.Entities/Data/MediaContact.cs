namespace FamilyAlert.Entities.Data;

/// <summary>Radio, journal ou autre média à qui l'établissement envoie ses avis.</summary>
public sealed class MediaContact : EstablishmentEntity, IVersioned
{
    public required string Name { get; set; }

    public required string Email { get; set; }

    public uint Version { get; private set; }
}
