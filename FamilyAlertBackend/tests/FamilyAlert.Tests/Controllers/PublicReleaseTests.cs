using System.Net;
using System.Xml.Linq;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

/// <summary>Le portail lit tous les établissements : chaque test se limite aux siens.</summary>
public sealed class PublicReleaseTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    [Fact]
    public async Task Portal_ShowsOnlyOnlineNotices()
    {
        var team = await TeamAsync();
        await team.SubmitNewAsync();
        await team.ApproveNewAsync();
        var withdrawn = await team.PublishNewAsync();
        await team.WithdrawAsync(withdrawn.Id, WithdrawalReason.NoLongerNeeded);
        var online = await team.PublishNewAsync();

        var found = await SearchAsync(team);

        var item = found.Data.ShouldHaveSingleItem();
        (item.Code, item.Reference, item.Region, item.Family).ShouldBe((online.PublicCode, online.Reference, Region.Littoral, CaseFamily.Living));
        item.Title.ShouldBe(online.Versions[0].Content.Title);
    }

    [Fact]
    public async Task PublicReplies_NeverCarryInternalInformation()
    {
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();
        var client = api.Anonymous();

        foreach (var path in new[] { $"?establishment={team.Hospital.Id}", $"/{online.PublicCode}", "/establishments" })
        {
            var reply = await AccountApi.SendAsync(client, HttpMethod.Get, $"/api/public/releases{path}");
            reply.Status.ShouldBe(HttpStatusCode.OK);
            var body = reply.Body.ToString();
            foreach (var secret in new[] { "Note fictive", "Personne fictive", "fingerprint", "internal", online.Id.ToString(), team.Editor.Email })
            {
                body.ShouldNotContain(secret, Shouldly.Case.Insensitive, path);
            }
        }
    }

    [Fact]
    public async Task Sitemap_ListsOnlyOnlineNotices()
    {
        var team = await TeamAsync();
        var approved = await team.ApproveNewAsync();
        var withdrawn = await team.PublishNewAsync();
        await team.WithdrawAsync(withdrawn.Id, WithdrawalReason.NoLongerNeeded);
        var online = await team.PublishNewAsync();

        using var response = await api.Anonymous().GetAsync(
            new Uri("/api/public/sitemap.xml", UriKind.Relative), TestContext.Current.CancellationToken);

        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/xml");
        var map = XDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var addresses = map.Descendants().Where(e => e.Name.LocalName == "loc").Select(e => e.Value).ToList();
        addresses[0].ShouldBe("https://site.test/");
        addresses.ShouldContain($"https://site.test/avis/{online.PublicCode}");
        addresses.ShouldNotContain($"https://site.test/avis/{withdrawn.PublicCode}");
        addresses.ShouldAllBe(a => !a.EndsWith("/avis/", StringComparison.Ordinal));
        addresses.Count(a => a.Contains(approved.Reference, StringComparison.Ordinal)).ShouldBe(0);
    }

    [Fact]
    public async Task Search_NeedsEveryWordAndIgnoresAccents()
    {
        var team = await TeamAsync();
        await team.PublishNewAsync();

        (await SearchAsync(team, "&q=ROBE%20bleue")).Meta.Total.ShouldBe(1);
        (await SearchAsync(team, "&q=hopital%20robe")).Meta.Total.ShouldBe(1);
        (await SearchAsync(team, "&q=robe%20rouge")).Meta.Total.ShouldBe(0);
        (await SearchAsync(team, "&q=%25")).Meta.Total.ShouldBe(1);
        (await SearchAsync(team, "&q=Note%20fictive")).Meta.Total.ShouldBe(0);
    }

    [Fact]
    public async Task Filters_NarrowTheList()
    {
        var team = await TeamAsync();
        await team.PublishNewAsync();
        api.Factory.Clock.Advance(TimeSpan.FromDays(10));
        await team.SignInAgainAsync();
        var recent = await team.PublishNewAsync();

        var all = await SearchAsync(team);
        (all.Meta.Total, all.Data[0].Code).ShouldBe((2, recent.PublicCode));
        (await SearchAsync(team, "&days=7")).Data.ShouldHaveSingleItem().Code.ShouldBe(recent.PublicCode);
        (await SearchAsync(team, "&region=littoral")).Meta.Total.ShouldBe(2);
        (await SearchAsync(team, "&region=centre")).Meta.Total.ShouldBe(0);
        (await SearchAsync(team, "&family=living")).Meta.Total.ShouldBe(2);
        (await SearchAsync(team, "&family=deceased")).Meta.Total.ShouldBe(0);
        var second = await SearchAsync(team, "&offset=1&limit=1");
        (second.Meta.Total, second.Data.ShouldHaveSingleItem().Code == recent.PublicCode).ShouldBe((2, false));

        var invalid = await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Get, "/api/public/releases?days=0");
        invalid.Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SuspendedEstablishment_DisappearsWithItsContact()
    {
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();
        (await EstablishmentsAsync()).ShouldContain(e => e.Id == team.Hospital.Id);

        await team.ChangeAsync(database, e => e.Status = EstablishmentStatus.Suspended);

        (await SearchAsync(team)).Meta.Total.ShouldBe(0);
        (await EstablishmentsAsync()).ShouldNotContain(e => e.Id == team.Hospital.Id);
        var page = await team.GetPageAsync(online.PublicCode!);
        (page.Release, page.Contact).ShouldBe((null, null));
    }

    [Fact]
    public async Task UnknownCode_Returns404()
    {
        var reply = await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Get, "/api/public/releases/inconnu");
        (reply.Status, reply.ErrorCode).ShouldBe((HttpStatusCode.NotFound, "release.not_found"));
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private async Task<PaginatedResponse<PublicReleaseListItemDto>> SearchAsync(ReviewTeam team, string more = "")
        => ReviewTeam.Read<PaginatedResponse<PublicReleaseListItemDto>>(await AccountApi.SendAsync(
            api.Anonymous(), HttpMethod.Get, $"/api/public/releases?establishment={team.Hospital.Id}{more}"));

    private async Task<List<PublicEstablishmentDto>> EstablishmentsAsync()
        => ReviewTeam.Read<List<PublicEstablishmentDto>>(
            await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Get, "/api/public/releases/establishments"));

    private Task<ReviewTeam> TeamAsync()
        => ReviewTeam.CreateAsync(database, api, Permission.PublishReleases, Permission.WithdrawPublications);
}
