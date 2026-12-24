using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class PaginationTests(TestDatabaseFixture database)
{
    private static readonly SortMap<TestNote> Sorts = new SortMap<TestNote>("reference").Add("reference", n => n.Reference);
    private readonly Guid establishment = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(0, 2, 0, 2, "A,B")]
    [InlineData(2, 2, 2, 2, "C")]
    [InlineData(9, 2, 9, 2, "")]
    [InlineData(-5, 0, 0, 1, "A")]
    [InlineData(0, 5000, 0, 100, "A,B,C")]
    public async Task Paginate_ClampsLimitAndReturnsTotal(int offset, int limit, int usedOffset, int usedLimit, string expected)
    {
        await using var context = await CreateNotesAsync("C", "A", "B");

        var page = await Sorts.Apply(context.Set<TestNote>(), null).Select(n => n.Reference).PaginateAsync(new PageRequest(offset, limit), Ct);

        page.Meta.ShouldBe(new PageMeta(usedOffset, usedLimit, 3));
        string.Join(',', page.Data).ShouldBe(expected);
    }

    [Theory]
    [InlineData("-reference", "C,B,A")]
    [InlineData("reference", "A,B,C")]
    [InlineData("inconnu", "A,B,C")]
    [InlineData("", "A,B,C")]
    public async Task Sort_KnownOrUnknownField_AppliesOrder(string sort, string expected)
    {
        await using var context = await CreateNotesAsync("C", "A", "B");

        var query = Sorts.Apply(context.Set<TestNote>(), sort);

        string.Join(',', await query.Select(n => n.Reference).ToListAsync(Ct)).ShouldBe(expected);
        query.ToQueryString().ShouldContain("t.id");
    }

    private async Task<TestDataContext> CreateNotesAsync(params string[] references)
    {
        var context = database.CreateContext(establishment);
        context.AddRange(references.Select(r => new TestNote { Reference = r }));
        await context.SaveChangesAsync(Ct);
        return context;
    }
}
