using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class RepositoryTests(TestDatabaseFixture database)
{
    private readonly Guid establishment = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_BeforeSave_WritesNothing()
    {
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);

        repository.AddRange([new TestNote { Reference = "A" }, new TestNote { Reference = "B" }]);
        (await ReadReferencesAsync()).ShouldBeEmpty();

        (await repository.SaveAsync(Ct)).ShouldBe(SaveOutcome.Saved);
        (await ReadReferencesAsync()).ShouldBe(["A", "B"]);
    }

    [Fact]
    public async Task Save_ModifiedField_UpdatesOnlyChangedColumns()
    {
        await CreateNotesAsync("A");
        var sql = new SqlCapture();
        await using var context = database.CreateContext(establishment, null, sql);
        var repository = new Repository(context);
        (await repository.Track<TestNote>().SingleAsync(Ct)).Reference = "B";

        await repository.SaveAsync(Ct);

        var update = sql.Commands.ShouldHaveSingleItemMatching("UPDATE test_notes");
        update.ShouldContain("reference =");
        update.ShouldNotContain("person_name");
        update.ShouldNotContain("created_at");
    }

    [Fact]
    public async Task Save_StaleVersion_ReturnsConcurrentUpdate()
    {
        await CreateNotesAsync("A");
        await using var firstContext = database.CreateContext(establishment);
        await using var secondContext = database.CreateContext(establishment);
        var (first, second) = (new Repository(firstContext), new Repository(secondContext));
        (await first.Track<TestNote>().SingleAsync(Ct)).Reference = "premier";
        (await second.Track<TestNote>().SingleAsync(Ct)).Reference = "second";

        (await first.SaveAsync(Ct)).ShouldBe(SaveOutcome.Saved);
        (await second.SaveAsync(Ct)).ShouldBe(SaveOutcome.ConcurrentUpdate);

        (await ReadReferencesAsync()).ShouldBe(["premier"]);
    }

    [Fact]
    public async Task ExpectVersion_OlderThanCurrent_ReturnsConcurrentUpdate()
    {
        await CreateNotesAsync("A");
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);
        var seenByUser = await repository.Query<TestNote>().Select(n => n.Version).SingleAsync(Ct);
        var note = await repository.Track<TestNote>().SingleAsync(Ct);
        note.Reference = "B";
        await repository.SaveAsync(Ct);

        note.Reference = "C";
        repository.ExpectVersion(note, seenByUser);

        (await repository.SaveAsync(Ct)).ShouldBe(SaveOutcome.ConcurrentUpdate);
        (await ReadReferencesAsync()).ShouldBe(["B"]);
    }

    [Fact]
    public async Task Save_Duplicate_ReturnsUniqueViolation()
    {
        await CreateNotesAsync("A");
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);
        repository.Add(new TestNote { Reference = "A" });

        (await repository.SaveAsync(Ct)).ShouldBe(SaveOutcome.UniqueViolation);

        // Le doublon est abandonné : l'opération suivante n'est pas bloquée.
        repository.Add(new TestNote { Reference = "B" });
        (await repository.SaveAsync(Ct)).ShouldBe(SaveOutcome.Saved);
    }

    [Fact]
    public async Task InTransaction_WhenWorkSucceeds_CommitsEverything()
    {
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);

        await repository.InTransactionAsync(
            async ct =>
            {
                repository.Add(new TestNote { Reference = "A" });
                await repository.SaveAsync(ct);
                repository.Add(new TestNote { Reference = "B" });
                return await repository.SaveAsync(ct);
            },
            Ct);

        (await ReadReferencesAsync()).ShouldBe(["A", "B"]);
    }

    [Fact]
    public async Task InTransaction_WhenWorkThrows_RollsBackEverything()
    {
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);

        await Should.ThrowAsync<InvalidOperationException>(() => repository.InTransactionAsync<int>(
            async ct =>
            {
                repository.Add(new TestNote { Reference = "A" });
                await repository.SaveAsync(ct);
                throw new InvalidOperationException("Erreur volontaire de test.");
            },
            Ct));

        (await ReadReferencesAsync()).ShouldBeEmpty();
        (await ReadLogCountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InTransaction_WhenOneSaveFails_RollsBackEverything()
    {
        await CreateNotesAsync("A");
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);

        var outcome = await repository.InTransactionAsync(
            async ct =>
            {
                repository.Add(new TestNote { Reference = "B" });
                await repository.SaveAsync(ct);
                repository.Add(new TestNote { Reference = "A" });
                return await repository.SaveAsync(ct);
            },
            Ct);

        outcome.ShouldBe(SaveOutcome.UniqueViolation);
        (await ReadReferencesAsync()).ShouldBe(["A"]);
    }

    [Fact]
    public async Task InTransaction_WhenReplayed_StartsFromCleanTracker()
    {
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);
        var attempts = 0;

        await repository.InTransactionAsync(
            async ct =>
            {
                attempts++;
                repository.Add(new TestNote { Reference = "A" });
                await repository.SaveAsync(ct);

                if (attempts == 1)
                {
                    // Préparé mais pas enregistré : ne doit pas réapparaître au second essai.
                    // TimeoutException est traitée par Npgsql comme une coupure passagère.
                    repository.Add(new TestNote { Reference = "fantôme" });
                    throw new TimeoutException("Coupure simulée.");
                }

                repository.Add(new TestNote { Reference = "B" });
                return await repository.SaveAsync(ct);
            },
            Ct);

        attempts.ShouldBe(2);
        (await ReadReferencesAsync()).ShouldBe(["A", "B"]);
        (await ReadLogCountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task InTransaction_WithPendingChanges_IsRefused()
    {
        await using var context = database.CreateContext(establishment);
        var repository = new Repository(context);
        repository.Add(new TestNote { Reference = "A" });

        await Should.ThrowAsync<InvalidOperationException>(() => repository.InTransactionAsync(_ => Task.FromResult(0), Ct));
    }

    [Fact]
    public async Task Query_WithProjection_SelectsOnlyDtoColumns()
    {
        var sql = new SqlCapture();
        await using var context = database.CreateContext(establishment, null, sql);

        await new Repository(context).Query<TestNote>().Select(n => new { n.Id, n.Reference }).ToListAsync(Ct);

        var select = sql.Commands.ShouldHaveSingleItem();
        select[..select.IndexOf("FROM", StringComparison.Ordinal)].ShouldBe("SELECT t.id AS \"Id\", t.reference AS \"Reference\"\n", StringCompareShould.IgnoreLineEndings);
    }

    [Fact]
    public async Task QueryAcrossEstablishments_ReadsOthersButNotDeleted()
    {
        await CreateNotesAsync("visible", "supprimée");
        await using (var owner = database.CreateContext(establishment))
        {
            owner.Remove(await owner.Set<TestNote>().SingleAsync(n => n.Reference == "supprimée", Ct));
            await owner.SaveChangesAsync(Ct);
        }

        await using var other = database.CreateContext(Guid.CreateVersion7());
        var found = await new Repository(other).QueryAcrossEstablishments<TestNote>()
            .Where(n => n.EstablishmentId == establishment)
            .Select(n => n.Reference)
            .ToListAsync(Ct);

        found.ShouldBe(["visible"]);
    }

    private async Task CreateNotesAsync(params string[] references)
    {
        await using var context = database.CreateContext(establishment);
        context.AddRange(references.Select(r => new TestNote { Reference = r }));
        await context.SaveChangesAsync(Ct);
    }

    private async Task<List<string>> ReadReferencesAsync()
    {
        await using var context = database.CreateContext(establishment);
        return await context.Set<TestNote>().OrderBy(n => n.Reference).Select(n => n.Reference).ToListAsync(Ct);
    }

    private async Task<int> ReadLogCountAsync()
    {
        await using var context = database.CreateContext(establishment);
        return await context.Set<AuditLogEntry>().CountAsync(Ct);
    }
}

internal static class SqlAssertions
{
    public static string ShouldHaveSingleItemMatching(this IEnumerable<string> commands, string text)
        => commands.Where(c => c.Contains(text, StringComparison.Ordinal)).ShouldHaveSingleItem();
}
