namespace FamilyAlert.Api.Services;

/// <summary>Attente avant chaque nouvel essai d'un e-mail. Après le dernier, l'envoi est abandonné.</summary>
internal static class RetryDelays
{
    private static readonly TimeSpan[] Delays =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(60)];

    public static bool IsLast(int attempts) => attempts >= Delays.Length;

    public static TimeSpan After(int attempts) => Delays[Math.Min(attempts, Delays.Length - 1)];
}
