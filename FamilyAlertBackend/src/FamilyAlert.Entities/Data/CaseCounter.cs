namespace FamilyAlert.Entities.Data;

/// <summary>Dernier numéro de dossier donné dans l'année. Le jeton de version empêche de donner deux fois le même.</summary>
public sealed class CaseCounter : EstablishmentEntity, IVersioned
{
    public required int Year { get; init; }

    public int LastNumber { get; set; }

    public uint Version { get; private set; }
}
