namespace FamilyAlert.Models;

/// <summary>Ce qu'un rôle autorise (DA-02 §2.3). Le code vérifie des permissions, jamais des noms de rôles.</summary>
public enum Permission
{
    ReadCases,
    ViewCallerContacts,
    EditCases,
    SubmitReleases,
    ApproveReleases,
    PublishReleases,
    WithdrawPublications,
    RecordFeedback,
    ReviewMatches,
    CloseCases,
    Administer,
}

public static class Permissions
{
    /// <summary>Permissions qui engagent l'établissement : elles exigent un code sur un nouvel appareil.</summary>
    public static IReadOnlyList<Permission> Sensitive { get; } =
        [Permission.ApproveReleases, Permission.PublishReleases, Permission.Administer];

    /// <summary>Liste triée, sans doublon. Agir sur un dossier suppose de pouvoir le lire.</summary>
    public static List<Permission> Normalize(IEnumerable<Permission> permissions)
    {
        var set = permissions.ToHashSet();
        if (set.Any(p => p != Permission.Administer))
        {
            set.Add(Permission.ReadCases);
        }

        return [.. set.Order()];
    }
}
