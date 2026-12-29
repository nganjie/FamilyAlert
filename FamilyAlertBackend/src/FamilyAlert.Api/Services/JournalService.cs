using System.Text.Json;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class JournalService(IRepository repository) : BaseRepository(repository), IJournalService
{
    private const int PageSize = 50;

    /// <summary>Entités reliées à un dossier par leur identifiant de dossier.</summary>
    private static readonly string[] CaseParts = [nameof(ReleaseVersion), nameof(CaseEvent), nameof(Feedback), nameof(MatchProposal), nameof(Publication)];

    public async Task<ApiResponse<JournalPageDto>> SearchAsync(JournalFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = Repository.Query<AuditLogEntry>().About(filter.Topic);
        if (filter.Actor is { } actor)
        {
            query = query.Where(e => e.ActorId == actor);
        }

        if (filter.From is { } from)
        {
            var start = CameroonTime.StartOf(from);
            query = query.Where(e => e.OccurredAt >= start);
        }

        if (filter.To is { } to && to < DateOnly.MaxValue)
        {
            var end = CameroonTime.StartOf(to.AddDays(1));
            query = query.Where(e => e.OccurredAt < end);
        }

        if (filter.Before is { } last)
        {
            query = query.Where(e => Repository.Query<AuditLogEntry>().Any(l =>
                l.Id == last && (e.OccurredAt < l.OccurredAt || (e.OccurredAt == l.OccurredAt && e.Id.CompareTo(l.Id) < 0))));
        }

        var found = await query.LatestFirst().Take(PageSize + 1).ToListAsync(ct);
        var entries = found.Take(PageSize).ToList();
        var names = await FindNamesAsync(entries, ct);
        var actors = await Repository.Query<User>()
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Id)
            .Select(u => new JournalActorDto(u.Id, u.Name))
            .ToListAsync(ct);
        return ApiResponse<JournalPageDto>.Ok(new JournalPageDto(entries.ConvertAll(e => ToDto(e, names)), found.Count > PageSize, actors));
    }

    private static JournalEntryDto ToDto(AuditLogEntry entry, Names names)
    {
        var caseId = names.CaseOf(entry);
        return new JournalEntryDto(
            entry.Id,
            entry.OccurredAt,
            Snake(entry.ActorType.ToString()),
            entry.ActorId,
            names.Find(entry.ActorId),
            Snake(entry.EntityType),
            Snake(entry.Action.ToString()),
            caseId,
            names.Find(caseId),
            names.Find(SubjectOf(entry)),
            entry.EntityType == nameof(UserRole) ? names.Find(ReadId(entry, "role_id")) : null,
            [.. entry.Changes.Where(IsReadable).Select(ToDto)]);
    }

    /// <summary>Un dossier est déjà nommé par sa référence.</summary>
    private static Guid? SubjectOf(AuditLogEntry entry) => entry.EntityType switch
    {
        nameof(Case) => null,
        nameof(UserRole) => ReadId(entry, "user_id"),
        _ => entry.EntityId,
    };

    /// <summary>Un identifiant ou une empreinte ne dit rien à personne.</summary>
    private static bool IsReadable(AuditChange change)
        => change.Field is "case_type_id" || !(change.Field is "fingerprint" || change.Field.EndsWith("_id", StringComparison.Ordinal));

    private static JournalChangeDto ToDto(AuditChange change) => change.Field == "case_type_id"
        ? new JournalChangeDto("case_type", true, null, null)
        : new JournalChangeDto(change.Field, change.Masked, change.OldValue, change.NewValue);

    private static string Snake(string name) => JsonNamingPolicy.SnakeCaseLower.ConvertName(name);

    private static Guid? ReadId(AuditLogEntry entry, string field)
        => entry.Changes.FirstOrDefault(c => c.Field == field) is { } change && Guid.TryParse(change.NewValue ?? change.OldValue, out var id)
            ? id
            : null;

    /// <summary>Noms actuels de ce que cite la page, lus en une requête par sorte.</summary>
    private async Task<Names> FindNamesAsync(List<AuditLogEntry> entries, CancellationToken ct)
    {
        var parts = entries.Where(e => CaseParts.Contains(e.EntityType)).Select(e => e.EntityId).Distinct().ToList();
        var cases = new Dictionary<Guid, Guid>();
        if (parts.Count > 0)
        {
            var links = await Repository.Query<ReleaseVersion>().Where(v => parts.Contains(v.Id)).Select(v => new { v.Id, v.CaseId })
                .Concat(Repository.Query<CaseEvent>().Where(v => parts.Contains(v.Id)).Select(v => new { v.Id, v.CaseId }))
                .Concat(Repository.Query<Feedback>().Where(v => parts.Contains(v.Id)).Select(v => new { v.Id, v.CaseId }))
                .Concat(Repository.Query<MatchProposal>().Where(v => parts.Contains(v.Id)).Select(v => new { v.Id, v.CaseId }))
                .Concat(Repository.Query<Publication>().Where(v => parts.Contains(v.Id)).Select(v => new { v.Id, v.CaseId }))
                .ToListAsync(ct);
            cases = links.ToDictionary(l => l.Id, l => l.CaseId);
        }

        var ids = entries
            .SelectMany(e => new[] { e.ActorId, e.EntityId, ReadId(e, "user_id"), ReadId(e, "role_id") })
            .OfType<Guid>()
            .Concat(cases.Values)
            .Distinct()
            .ToList();
        var labels = await Repository.Query<User>().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.Name })
            .Concat(Repository.Query<Role>().Where(r => ids.Contains(r.Id)).Select(r => new { r.Id, r.Name }))
            .Concat(Repository.Query<CaseType>().Where(t => ids.Contains(t.Id)).Select(t => new { t.Id, t.Name }))
            .Concat(Repository.Query<MediaContact>().Where(m => ids.Contains(m.Id)).Select(m => new { m.Id, m.Name }))
            .Concat(Repository.Query<Publication>()
                .Where(p => p.MediaName != null && ids.Contains(p.Id))
                .Select(p => new { p.Id, Name = p.MediaName! }))
            .Concat(Repository.Query<Case>().Where(c => ids.Contains(c.Id)).Select(c => new { c.Id, Name = c.Reference }))
            .ToListAsync(ct);
        return new Names(labels.ToDictionary(l => l.Id, l => l.Name), cases);
    }

    private sealed record Names(Dictionary<Guid, string> Labels, Dictionary<Guid, Guid> Cases)
    {
        public string? Find(Guid? id) => id is { } known ? Labels.GetValueOrDefault(known) : null;

        public Guid? CaseOf(AuditLogEntry entry) => entry.EntityType == nameof(Case)
            ? entry.EntityId
            : Cases.TryGetValue(entry.EntityId, out var id) ? id : null;
    }
}
