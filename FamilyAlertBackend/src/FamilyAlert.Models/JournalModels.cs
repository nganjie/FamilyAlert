namespace FamilyAlert.Models;

public enum JournalTopic
{
    Access,
    CallerContacts,
    Releases,
    Cases,
    Feedback,
    Channels,
    Rights,
    Settings,
}

/// <param name="To">Dernier jour compris.</param>
/// <param name="Before">Dernière ligne déjà lue : la suite reprend juste après, même si de nouvelles actions arrivent.</param>
public sealed record JournalFilter(
    JournalTopic? Topic = null, Guid? Actor = null, DateOnly? From = null, DateOnly? To = null, Guid? Before = null);

/// <param name="IsMasked">La valeur a changé, sans être gardée dans le journal.</param>
public sealed record JournalChangeDto(string Field, bool IsMasked, string? OldValue, string? NewValue);

/// <param name="ActorType"><c>user</c>, <c>super_admin</c>, <c>public</c> ou <c>system</c>.</param>
/// <param name="Actor">Vide si l'action ne vient pas d'une personne de l'établissement.</param>
/// <param name="Subject">Nom de la personne, du rôle, du type de cas ou du média concerné.</param>
/// <param name="Role">Rôle donné ou retiré.</param>
public sealed record JournalEntryDto(
    Guid Id,
    DateTimeOffset At,
    string ActorType,
    Guid? ActorId,
    string? Actor,
    string EntityType,
    string Action,
    Guid? CaseId,
    string? Reference,
    string? Subject,
    string? Role,
    IReadOnlyList<JournalChangeDto> Changes);

public sealed record JournalActorDto(Guid Id, string Name);

/// <param name="Actors">Personnes de l'établissement, pour le filtre.</param>
public sealed record JournalPageDto(IReadOnlyList<JournalEntryDto> Entries, bool HasMore, IReadOnlyList<JournalActorDto> Actors);
