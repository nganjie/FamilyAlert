using System.Net;
using System.Text.Json;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class PublicSearchTests : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private static readonly SearchedPersonDto Person = new() { FullName = "Personne Fictive", Age = 40 };

    private readonly TestDatabaseFixture database;
    private readonly AccountApi api;
    private readonly SearchDesk desk;

    public PublicSearchTests(TestDatabaseFixture database)
    {
        this.database = database;
        api = new AccountApi(database);
        desk = new SearchDesk(database, api);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_IsActiveOnlyOnceThePhoneIsVerified()
    {
        var id = await desk.SubmitAsync(Person);
        (await StatusAsync(id)).ShouldBe(SearchStatus.Unconfirmed);

        var session = ReviewTeam.Read<SearchSessionDto>(await desk.ConfirmAsync(id));

        session.Reference.ShouldStartWith("DR-");
        var mine = await desk.ReadMineAsync(session.Session);
        (mine.Reference, mine.Status, mine.Person).ShouldBe((session.Reference, SearchStatus.Active, Person));
        (await desk.ConfirmAsync(id)).ErrorCode.ShouldBe("search.code_invalid");

        await desk.RunAsync();
        api.Factory.Sms.To(desk.Phone)[^1].ShouldBe(
            $"FamilyAlert : demande {session.Reference} enregistrée. Un établissement vous appellera si une piste est sérieuse. "
            + $"Suivi : https://site.test/ma-recherche/{session.TrackingCode}");
        await desk.RunAsync();
        api.Factory.Sms.To(desk.Phone).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Code_StopsAfterFiveTriesOrTenMinutes()
    {
        var id = await desk.SubmitAsync(Person);
        var code = api.Factory.Sms.LastCode(desk.Phone);
        var wrong = code == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++)
        {
            (await desk.ConfirmAsync(id, wrong)).ErrorCode.ShouldBe("search.code_invalid");
        }

        (await desk.ConfirmAsync(id, code)).ErrorCode.ShouldBe("search.code_invalid");

        (await desk.PostAsync($"/{id}/code")).Status.ShouldBe(HttpStatusCode.OK);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(11));
        (await desk.ConfirmAsync(id)).ErrorCode.ShouldBe("search.code_invalid");
        (await desk.PostAsync($"/{id}/code")).Status.ShouldBe(HttpStatusCode.OK);
        (await desk.ConfirmAsync(id)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Codes_AreLimitedPerPhoneAndDay()
    {
        var id = await desk.SubmitAsync(Person);
        for (var i = 1; i < SearchLimits.MaxCodesPerDay; i++)
        {
            await desk.PostAsync($"/{id}/code");
        }

        (await desk.PostAsync($"/{id}/code")).ErrorCode.ShouldBe("search.too_many_codes");
        (await desk.PostAsync(string.Empty, desk.Ask(Person))).ErrorCode.ShouldBe("search.too_many_codes");
        api.Factory.Sms.To(desk.Phone).Count.ShouldBe(SearchLimits.MaxCodesPerDay);
        api.Factory.Clock.Advance(TimeSpan.FromHours(25));
        (await desk.PostAsync($"/{id}/code")).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Submit_RefusesWhatCannotBeSearched()
    {
        var ask = desk.Ask(Person);
        (await desk.PostAsync(string.Empty, ask with { Consent = false })).ErrorCode.ShouldBe("search.consent_required");
        (await desk.PostAsync(string.Empty, ask with { Phone = "12" })).ErrorCode.ShouldBe("request.invalid");
        (await desk.PostAsync(string.Empty, ask with { Person = new SearchedPersonDto { FullName = "  ", Age = 40 } }))
            .ErrorCode.ShouldBe("search.too_vague");
        var tomorrow = DateOnly.FromDateTime(api.Factory.Clock.GetUtcNow().UtcDateTime.AddDays(2));
        (await desk.PostAsync(string.Empty, ask with { Person = Person with { LastNewsDate = tomorrow } })).ErrorCode.ShouldBe("request.invalid");
        (await desk.PostAsync(string.Empty, ask with { Website = "x" })).Status.ShouldBe(HttpStatusCode.OK);
        api.Factory.Sms.IsAvailable = false;
        (await desk.PostAsync(string.Empty, ask)).ShouldFail(HttpStatusCode.ServiceUnavailable, "search.not_available");
        (await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Get, $"{SearchDesk.Route}/availability"))
            .Data.GetProperty("is_open").GetBoolean().ShouldBeFalse();

        api.Factory.Sms.To(desk.Phone).ShouldBeEmpty();
        (await api.ReadAsync(c => c.Set<SearchRequest>().CountAsync(s => s.RequesterPhone == desk.Phone, Ct))).ShouldBe(0);
    }

    [Fact]
    public async Task FourthActiveSearch_IsRefusedAndReported()
    {
        for (var i = 0; i < 3; i++)
        {
            await desk.OpenAsync(Person);
        }

        var fourth = await desk.SubmitAsync(Person);
        (await desk.ConfirmAsync(fourth)).ErrorCode.ShouldBe("search.too_many");

        (await api.ReadAsync(c => c.Set<SearchRequest>().CountAsync(s => s.Id == fourth, Ct))).ShouldBe(0);
        (await api.ReadAsync(c => c.Set<SearchReport>().SingleAsync(r => r.SearchRequest.RequesterPhone == desk.Phone, Ct)))
            .Kind.ShouldBe(SearchReportKind.TooManyRequests);
    }

    [Fact]
    public async Task Tracking_NeedsACodeSentToTheSamePhone()
    {
        var (_, first) = await desk.OpenAsync(Person);
        (await desk.PostAsync("/track/inconnu/code")).ErrorCode.ShouldBe("search.not_found");
        (await desk.PostAsync($"/track/{first.TrackingCode}/code")).Status.ShouldBe(HttpStatusCode.OK);

        var again = ReviewTeam.Read<SearchSessionDto>(await desk.PostAsync(
            $"/track/{first.TrackingCode}/session", new SearchCodeRequest(api.Factory.Sms.LastCode(desk.Phone))));

        again.Session.ShouldNotBe(first.Session);

        // Un code lu par-dessus l'épaule ne sert pas une seconde fois.
        (await desk.PostAsync(
            $"/track/{first.TrackingCode}/session", new SearchCodeRequest(api.Factory.Sms.LastCode(desk.Phone)))).ErrorCode.ShouldBe("search.code_invalid");
        (await desk.ReadMineAsync(again.Session)).Reference.ShouldBe(first.Reference);
        (await desk.MineAsync("faux", HttpMethod.Get)).ShouldFail(HttpStatusCode.Unauthorized, "search.session_expired");
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(31));
        (await desk.MineAsync(again.Session, HttpMethod.Get)).ErrorCode.ShouldBe("search.session_expired");
    }

    [Fact]
    public async Task Requester_CompletesThenEndsTheSearch()
    {
        var (id, session) = await desk.OpenAsync(Person);
        await desk.RunAsync();
        var seen = await desk.ReadMineAsync(session.Session);

        var changed = ReviewTeam.Read<MySearchDto>(await desk.MineAsync(
            session.Session, HttpMethod.Put, body: new UpdateSearchRequest(Person with { Nickname = " Tonton " }, seen.Version)));
        changed.Person.Nickname.ShouldBe("Tonton");
        (await desk.MineAsync(session.Session, HttpMethod.Put, body: new UpdateSearchRequest(Person with { Age = 41 }, seen.Version)))
            .ErrorCode.ShouldBe("data.concurrent_update");
        (await desk.MineAsync(session.Session, HttpMethod.Post, "/reactivate")).ErrorCode.ShouldBe("search.closed");

        ReviewTeam.Read<MySearchDto>(await desk.MineAsync(session.Session, HttpMethod.Post, "/resolve")).Status.ShouldBe(SearchStatus.Resolved);
        (await desk.MineAsync(session.Session, HttpMethod.Post, "/resolve")).Status.ShouldBe(HttpStatusCode.OK);
        (await desk.MineAsync(session.Session, HttpMethod.Post, "/withdraw")).ErrorCode.ShouldBe("search.closed");

        var log = JsonSerializer.Serialize(await api.ReadLogAsync(id));
        foreach (var secret in new[] { "Fictive", "Demandeur", desk.Phone, "Tonton", session.TrackingCode })
        {
            log.ShouldNotContain(secret);
        }
    }

    [Fact]
    public async Task Data_IsErasedWhenItIsNoLongerNeeded()
    {
        var forgotten = await desk.SubmitAsync(Person);
        var (id, session) = await desk.OpenAsync(Person);
        await desk.MineAsync(session.Session, HttpMethod.Post, "/withdraw");

        api.Factory.Clock.Advance(TimeSpan.FromDays(2));
        await desk.RunAsync();
        (await api.ReadAsync(c => c.Set<SearchRequest>().CountAsync(s => s.Id == forgotten, Ct))).ShouldBe(0);
        (await ReadAsync(id)).RequesterPhone.ShouldBe(desk.Phone);

        api.Factory.Clock.Advance(TimeSpan.FromDays(89));
        await desk.RunAsync();
        var erased = await ReadAsync(id);
        (erased.RequesterName, erased.RequesterPhone, erased.FullName, erased.Age, erased.Status)
            .ShouldBe((null, null, null, null, SearchStatus.Withdrawn));
        (await api.ReadAsync(c => c.Set<SearchToken>().CountAsync(t => t.SearchRequestId == id, Ct))).ShouldBe(0);
    }

    [Fact]
    public async Task Submit_IsLimitedPerAddress()
    {
        await using var limited = new AccountApi(database, ("RateLimits:SearchesPerHour", "1"));
        var client = limited.Anonymous();
        await AccountApi.SendAsync(client, HttpMethod.Post, SearchDesk.Route, desk.Ask(Person));
        (await AccountApi.SendAsync(client, HttpMethod.Post, SearchDesk.Route, desk.Ask(Person))).Status.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private async Task<SearchStatus> StatusAsync(Guid id) => (await ReadAsync(id)).Status;

    private Task<SearchRequest> ReadAsync(Guid id) => api.ReadAsync(c => c.Set<SearchRequest>().AsNoTracking().SingleAsync(s => s.Id == id, Ct));
}
