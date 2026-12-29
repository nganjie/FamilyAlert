namespace FamilyAlert.Entities.Data;

/// <summary>Connexion ouverte sur un appareil. Le jeton JWT ne fait que la désigner.</summary>
public sealed class AccountSession : EntityBase
{
    public required Guid AccountId { get; init; }

    public Account Account { get; private set; } = null!;

    public required bool IsPersonalDevice { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>Fin en l'absence d'activité, repoussée à chaque renouvellement.</summary>
    public required DateTimeOffset ExpiresAt { get; set; }

    public required DateTimeOffset MaxExpiresAt { get; init; }

    public DateTimeOffset? RevokedAt { get; set; }
}
