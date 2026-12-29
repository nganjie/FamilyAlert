namespace FamilyAlert.Entities.Data;

/// <summary>Appareil sur lequel un code a déjà été saisi.</summary>
public sealed class TrustedDevice : EntityBase
{
    public required Guid AccountId { get; init; }

    public required string Hash { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
