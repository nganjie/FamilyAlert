using FamilyAlert.Entities;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class IsolationTests(TestDatabaseFixture database)
{
    private readonly Guid establishmentA = Guid.CreateVersion7();
    private readonly Guid establishmentB = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_SetsEstablishmentFromContext()
    {
        var id = await CreateNoteAsync(establishmentA);

        await using var context = database.CreateContext(establishmentA);
        (await context.Set<TestNote>().SingleAsync(n => n.Id == id, Ct)).EstablishmentId.ShouldBe(establishmentA);
    }

    [Fact]
    public async Task Query_OtherEstablishment_ReturnsNothing()
    {
        var id = await CreateNoteAsync(establishmentA);

        await using var context = database.CreateContext(establishmentB);
        (await context.Set<TestNote>().AnyAsync(n => n.Id == id, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Query_WithoutEstablishment_ReturnsNothing()
    {
        await CreateNoteAsync(establishmentA);

        await using var context = database.CreateContext(establishmentId: null);
        (await context.Set<TestNote>().AnyAsync(Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Query_SameModelForTwoEstablishments_UsesCurrentOne()
    {
        // Le modèle EF est mis en cache entre contextes : le filtre ne doit pas figer le premier établissement.
        var a = await CreateNoteAsync(establishmentA);
        var b = await CreateNoteAsync(establishmentB);

        await using var contextA = database.CreateContext(establishmentA);
        await using var contextB = database.CreateContext(establishmentB);

        (await contextA.Set<TestNote>().Select(n => n.Id).ToListAsync(Ct)).ShouldBe([a]);
        (await contextB.Set<TestNote>().Select(n => n.Id).ToListAsync(Ct)).ShouldBe([b]);
    }

    [Fact]
    public async Task Add_WithoutEstablishment_IsRefused()
    {
        await using var context = database.CreateContext(establishmentId: null);
        context.Add(new TestNote { Reference = "A" });

        await Should.ThrowAsync<CrossEstablishmentWriteException>(() => context.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Save_EntityOfOtherEstablishment_IsRefusedAndNothingIsSaved()
    {
        var id = await CreateNoteAsync(establishmentA);
        await using var context = database.CreateContext(establishmentB);
        var foreign = await context.Set<TestNote>().IgnoreQueryFilters().SingleAsync(n => n.Id == id, Ct);
        foreign.Reference = "volée";
        context.Add(new TestNote { Reference = "légitime" });

        await Should.ThrowAsync<CrossEstablishmentWriteException>(() => context.SaveChangesAsync(Ct));

        await using var check = database.CreateContext(establishmentA);
        (await check.Set<TestNote>().SingleAsync(n => n.Id == id, Ct)).Reference.ShouldBe("A");
        await using var checkB = database.CreateContext(establishmentB);
        (await checkB.Set<TestNote>().AnyAsync(Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Remove_EntityOfOtherEstablishment_IsRefused()
    {
        var id = await CreateNoteAsync(establishmentA);
        await using var context = database.CreateContext(establishmentB);
        context.Remove(await context.Set<TestNote>().IgnoreQueryFilters().SingleAsync(n => n.Id == id, Ct));

        await Should.ThrowAsync<CrossEstablishmentWriteException>(() => context.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Save_ChangedEstablishment_IsRefused()
    {
        var id = await CreateNoteAsync(establishmentA);
        await using var context = database.CreateContext(establishmentA);
        var note = await context.Set<TestNote>().SingleAsync(n => n.Id == id, Ct);
        context.Entry(note).Property(n => n.EstablishmentId).CurrentValue = establishmentB;

        await Should.ThrowAsync<CrossEstablishmentWriteException>(() => context.SaveChangesAsync(Ct));
    }

    private async Task<Guid> CreateNoteAsync(Guid establishmentId)
    {
        await using var context = database.CreateContext(establishmentId);
        var note = new TestNote { Reference = "A" };
        context.Add(note);
        await context.SaveChangesAsync(Ct);
        return note.Id;
    }
}
