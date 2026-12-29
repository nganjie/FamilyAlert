namespace FamilyAlert.Api.Extensions;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumKeyBytes = 32;

    /// <summary>Clé secrète du serveur : signe les sessions et protège les codes.</summary>
    public string SigningKey { get; init; } = string.Empty;
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>Vide en développement : les messages s'affichent dans la console.</summary>
    public string Host { get; init; } = string.Empty;

    public int Port { get; init; } = 587;

    public string UserName { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string From { get; init; } = string.Empty;
}

public sealed class SiteOptions
{
    public const string SectionName = "Site";

    /// <summary>Adresse du site, utilisée dans les e-mails et sur les affiches.</summary>
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Page publique d'un avis.</summary>
    public string ReleaseUrl(string publicCode) => $"{BaseUrl.TrimEnd('/')}/avis/{publicCode}";
}

public sealed class SuperAdminOptions
{
    public const string SectionName = "SuperAdmin";

    /// <summary>Adresse du premier superadmin, créé au démarrage s'il n'en existe aucun.</summary>
    public string Email { get; init; } = string.Empty;
}

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    public int RegistrationsPerHour { get; init; } = 5;

    /// <summary>Large, car tout un hôpital peut partager une même adresse IP.</summary>
    public int AuthenticationsPerMinute { get; init; } = 30;

    /// <summary>Très large : les clients d'un opérateur mobile partagent souvent une même adresse IP.</summary>
    public int PublicReadsPerMinute { get; init; } = 600;

    /// <summary>« J'ai une information ». Au-delà, l'écran invite à appeler l'établissement.</summary>
    public int FeedbacksPerHour { get; init; } = 20;

    /// <summary>Demandes de recherche et codes SMS : chacun a un coût.</summary>
    public int SearchesPerHour { get; init; } = 10;
}

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    /// <summary>Attente avant de relancer les personnes qui peuvent valider un avis.</summary>
    public int ReminderMinutes { get; init; } = 120;
}
