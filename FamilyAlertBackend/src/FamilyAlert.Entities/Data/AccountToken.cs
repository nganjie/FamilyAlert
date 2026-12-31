namespace FamilyAlert.Entities.Data;

public enum AccountTokenPurpose
{
    Activation,
    PasswordReset,
    DeviceCode,

    /// <summary>Dispense de code pour une connexion, donnée par la commande du serveur.</summary>
    ConsolePass,
}

/// <summary>Lien ou code à usage unique. Seule son empreinte est stockée.</summary>
public sealed class AccountToken : EntityBase, IVersioned
{
    public required Guid AccountId { get; init; }

    public Account Account { get; private set; } = null!;

    public required AccountTokenPurpose Purpose { get; init; }

    public required string Hash { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public int Attempts { get; set; }

    public uint Version { get; private set; }
}
