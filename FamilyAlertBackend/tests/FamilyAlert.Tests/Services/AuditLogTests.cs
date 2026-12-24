using FamilyAlert.Entities.Data;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FamilyAlert.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AuditLogTests(TestDatabaseFixture database)
{
    private readonly Guid establishment = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Save_WritesAuditEntryWithAction()
    {
        var current = new TestCurrentContext(establishment);
        var note = await CreateNoteAsync(current);

        var entry = (await ReadLogAsync()).ShouldHaveSingleItem();
        entry.Action.ShouldBe(AuditAction.Created);
        entry.ActorType.ShouldBe(ActorType.User);
        entry.ActorId.ShouldBe(current.ActorId);
        entry.EstablishmentId.ShouldBe(establishment);
        entry.EntityType.ShouldBe(nameof(TestNote));
        entry.EntityId.ShouldBe(note.Id);
    }

    [Fact]
    public async Task Save_WhenSaveFails_WritesNoAuditEntry()
    {
        await CreateNoteAsync(new TestCurrentContext(establishment));
        await using var context = database.CreateContext(establishment);
        var duplicate = new TestNote { Reference = "A" };
        context.Add(duplicate);

        await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync(Ct));
        (await ReadLogAsync()).Count.ShouldBe(1);

        // Un nouvel essai sur le même contexte n'écrit l'action qu'une fois.
        duplicate.Reference = "B";
        await context.SaveChangesAsync(Ct);
        (await ReadLogAsync()).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Save_AuditedField_LogsOldAndNewValue()
    {
        await UpdateNoteAsync(note => note.Reference = "B");

        (await ReadLogAsync())[^1].Changes.ShouldBe([new AuditChange("reference", false, "A", "B")]);
    }

    [Fact]
    public async Task Save_PersonalField_LogsNameWithoutValue()
    {
        await UpdateNoteAsync(note => note.PersonName = "Personne fictive");

        var log = await ReadLogAsync();
        log.Count.ShouldBe(2);
        log[^1].Changes.ShouldBe([new AuditChange("person_name", true)]);
    }

    [Fact]
    public async Task Remove_SoftDeletable_LogsDeletion()
    {
        await using var context = database.CreateContext(establishment);
        var note = new TestNote { Reference = "A" };
        context.Add(note);
        await context.SaveChangesAsync(Ct);
        context.Remove(note);
        await context.SaveChangesAsync(Ct);

        (await ReadLogAsync()).Select(e => e.Action).ShouldBe([AuditAction.Created, AuditAction.Deleted]);
    }

    [Fact]
    public async Task Query_LogOfOtherEstablishment_ReturnsNothing()
    {
        await CreateNoteAsync(new TestCurrentContext(establishment));

        await using var other = database.CreateContext(Guid.CreateVersion7());
        (await other.Set<AuditLogEntry>().AnyAsync(Ct)).ShouldBeFalse();
        await using var none = database.CreateContext(establishmentId: null);
        (await none.Set<AuditLogEntry>().AnyAsync(Ct)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("UPDATE audit_log SET entity_type = 'x'")]
    [InlineData("DELETE FROM audit_log")]
    [InlineData("TRUNCATE audit_log")]
    public async Task AuditLog_UpdateOrDelete_IsRefusedByDatabase(string sql)
    {
        await CreateNoteAsync(new TestCurrentContext(establishment));

        var error = await Should.ThrowAsync<PostgresException>(() => TestDatabaseFixture.ExecuteAsync(database.ConnectionString, sql));

        error.MessageText.ShouldContain("audit_log");
        (await ReadLogAsync()).Count.ShouldBe(1);
    }

    private async Task<TestNote> CreateNoteAsync(TestCurrentContext current)
    {
        await using var context = database.CreateContext(current);
        var note = new TestNote { Reference = "A" };
        context.Add(note);
        await context.SaveChangesAsync(Ct);
        return note;
    }

    private async Task UpdateNoteAsync(Action<TestNote> change)
    {
        await using var context = database.CreateContext(establishment);
        var note = new TestNote { Reference = "A" };
        context.Add(note);
        await context.SaveChangesAsync(Ct);
        change(note);
        await context.SaveChangesAsync(Ct);
    }

    private async Task<List<AuditLogEntry>> ReadLogAsync()
    {
        await using var context = database.CreateContext(establishment);
        return await context.Set<AuditLogEntry>().AsNoTracking().OrderBy(e => e.Id).ToListAsync(Ct);
    }
}
