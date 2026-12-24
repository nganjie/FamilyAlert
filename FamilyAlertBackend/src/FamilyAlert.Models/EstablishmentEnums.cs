namespace FamilyAlert.Models;

public enum EstablishmentStatus
{
    Pending,
    Active,
    Rejected,
    Suspended,
}

public enum EstablishmentType
{
    PublicHospital,
    PrivateHospital,
    HealthCenter,
    AttachedMorgue,
}

/// <summary>Les dix régions du Cameroun.</summary>
public enum Region
{
    Adamawa,
    Centre,
    East,
    FarNorth,
    Littoral,
    North,
    NorthWest,
    South,
    SouthWest,
    West,
}
