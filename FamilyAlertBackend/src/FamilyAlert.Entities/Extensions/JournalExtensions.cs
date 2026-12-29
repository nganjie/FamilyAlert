using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Entities.Extensions;

/// <summary>Range les lignes du journal par sujet. Une entité absente d'ici n'est pas montrée.</summary>
public static class JournalExtensions
{
    /// <summary>Entités journalisées sans intérêt pour l'établissement.</summary>
    public static IReadOnlyList<string> Technical { get; } = 
        [nameof(CaseCounter), nameof(SearchRequest), nameof(SearchReport), nameof(MatchingSettings)];

    public static IReadOnlyList<string> Shown { get; } =
    [
        nameof(Account), nameof(User), nameof(Role), nameof(UserRole),
        nameof(Establishment), nameof(CaseType), nameof(MediaContact),
        nameof(Case), nameof(CaseEvent), nameof(ReleaseVersion), nameof(Feedback), nameof(MatchProposal), nameof(Publication),
    ];

    private static readonly AuditAction[] Access =
        [AuditAction.SignedIn, AuditAction.SignInFailed, AuditAction.SignedOut, AuditAction.PasswordChanged];

    public static IQueryable<AuditLogEntry> About(this IQueryable<AuditLogEntry> query, JournalTopic? topic) => topic switch
    {
        null => query.Where(e => Shown.Contains(e.EntityType)),
        JournalTopic.Access => query.Where(e => e.EntityType == nameof(Account) && Access.Contains(e.Action)),
        JournalTopic.CallerContacts => query.Where(e => e.Action == AuditAction.ContactViewed),
        JournalTopic.Releases => query.Where(e => e.EntityType == nameof(ReleaseVersion)),
        JournalTopic.Cases => query.Where(e => e.EntityType == nameof(Case) || e.EntityType == nameof(CaseEvent)),
        JournalTopic.Feedback => query.Where(e =>
            (e.EntityType == nameof(Feedback) || e.EntityType == nameof(MatchProposal)) && e.Action != AuditAction.ContactViewed),
        JournalTopic.Channels => query.Where(e => e.EntityType == nameof(Publication)),
        JournalTopic.Rights => query.Where(e =>
            e.EntityType == nameof(User) || e.EntityType == nameof(Role) || e.EntityType == nameof(UserRole)
            || (e.EntityType == nameof(Account) && !Access.Contains(e.Action))),
        _ => query.Where(e =>
            e.EntityType == nameof(Establishment) || e.EntityType == nameof(CaseType) || e.EntityType == nameof(MediaContact)),
    };

    public static IQueryable<AuditLogEntry> LatestFirst(this IQueryable<AuditLogEntry> query)
        => query.OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id);
}
