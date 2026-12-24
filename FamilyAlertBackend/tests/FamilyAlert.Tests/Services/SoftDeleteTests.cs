using FamilyAlert.Entities;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace FamilyAlert.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class SoftDeleteTests(TestDatabaseFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);
    private readonly Guid establishment = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Remove_SoftDeletable_HidesRowAndKeepsIt()
    {
        var id = await CreateDeletedNoteAsync();

        await using var context = database.CreateContext(establishment);
        (await context.Set<TestNote>().AnyAsync(n => n.Id == id, Ct)).ShouldBeFalse();
        var kept = await context.Set<TestNote>().IgnoreQueryFilters([QueryFilters.SoftDelete]).SingleAsync(n => n.Id == id, Ct);
        kept.DeletedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task IgnoreSoftDelete_KeepsEstablishmentFilter()
    {
        var id = await CreateDeletedNoteAsync();

        await using var other = database.CreateContext(Guid.CreateVersion7());
        (await other.Set<TestNote>().IgnoreQueryFilters([QueryFilters.SoftDelete]).AnyAsync(n => n.Id == id, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Save_SetsDatesAndActor()
    {
        var clock = new FakeTimeProvider(Now);
        var current = new TestCurrentContext(establishment);
        await using var context = database.CreateContext(current, clock);
        var note = new TestNote { Reference = "A" };
        context.Add(note);
        await context.SaveChangesAsync(Ct);
        clock.Advance(TimeSpan.FromHours(1));
        note.Reference = "B";
        await context.SaveChangesAsync(Ct);

        note.CreatedAt.ShouldBe(Now);
        note.CreatedBy.ShouldBe(current.ActorId);
        note.UpdatedAt.ShouldBe(Now.AddHours(1));
        note.UpdatedBy.ShouldBe(current.ActorId);
    }

    private async Task<Guid> CreateDeletedNoteAsync()
    {
        await using var context = database.CreateContext(establishment, new FakeTimeProvider(Now));
        var note = new TestNote { Reference = "A" };
        context.Add(note);
        await context.SaveChangesAsync(Ct);
        context.Remove(note);
        await context.SaveChangesAsync(Ct);
        return note.Id;
    }
}
