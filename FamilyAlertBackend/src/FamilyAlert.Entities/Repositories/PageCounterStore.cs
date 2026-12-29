using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities.Repositories;

public sealed class PageCounterStore(FamilyAlertDataContext context, TimeProvider clock) : IPageCounter
{
    public Task AddAsync(Guid establishmentId, Guid caseId, DateOnly day, PageCountKind kind, CancellationToken ct)
    {
        var id = Guid.CreateVersion7();
        var name = kind.ToString();
        var now = clock.GetUtcNow();
        return context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO page_counters (id, establishment_id, case_id, day, kind, count, created_at, updated_at)
            VALUES ({id}, {establishmentId}, {caseId}, {day}, {name}, 1, {now}, {now})
            ON CONFLICT (case_id, day, kind) DO UPDATE SET count = page_counters.count + 1, updated_at = excluded.updated_at
            """,
            ct);
    }
}
