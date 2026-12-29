using System.Net;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using static FamilyAlert.Tests.Fixtures.AccountApi;

namespace FamilyAlert.Tests.Controllers;

public sealed class StatisticsTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private static readonly Permission[] Publishing =
        [Permission.PublishReleases, Permission.WithdrawPublications, Permission.CloseCases, Permission.RecordFeedback];

    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Count_ManyVisitorsAtOnce_LosesNone()
    {
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => CountAsync(online.PublicCode!)));
        await CountAsync(online.PublicCode!, PageCountKind.WhatsappShare);
        await CountAsync(online.PublicCode!, PageCountKind.LinkCopy);

        (await ReadAsync(team)).Audience.ShouldBe(new AudienceDto(20, 2));
        var channels = ReviewTeam.Read<CaseChannelsDto>(await SendAsync(team.EditorClient, HttpMethod.Get, $"/api/cases/{online.Id}/publications"));
        channels.Audience.ShouldBe(new AudienceDto(20, 2));
        (await api.ReadAsync(c => c.Set<PageCounter>().CountAsync(Ct), team.Hospital.Id)).ShouldBe(3);
    }

    [Fact]
    public async Task Count_ClosedUnknownOrStaff_CountsNothingAndSaysNothing()
    {
        var team = await TeamAsync();
        var withdrawn = await team.PublishNewAsync();
        await team.WithdrawAsync(withdrawn.Id, WithdrawalReason.NoLongerNeeded);
        var suspended = await team.PublishNewAsync();
        await team.ChangeStageAsync(suspended.Id, "suspend", new SuspendCaseRequest("Vérification"));
        var online = await team.PublishNewAsync();

        await CountAsync(withdrawn.PublicCode!);
        await CountAsync(suspended.PublicCode!);
        await CountAsync("inconnu234");
        await CountAsync(online.PublicCode!, client: team.EditorClient);

        (await ReadAsync(team)).Audience.ShouldBe(new AudienceDto(0, 0));
    }

    [Fact]
    public async Task Get_MeasuresDelaysReturnsAndFeedback()
    {
        var team = await TeamAsync();
        var clock = api.Factory.Clock;

        // Premier dossier : décision en 2 h, publication en 3 h, puis une visite et deux informations.
        var first = await team.SubmitNewAsync();
        clock.Advance(TimeSpan.FromHours(2));
        await team.SignInAgainAsync();
        await ReviewTeam.ApproveAsync(team.FirstClient, first.Id);
        clock.Advance(TimeSpan.FromHours(1));
        await team.SignInAgainAsync();
        var online = ReviewTeam.Read<CaseDetailDto>(await team.PublishAsync(first.Id));
        await CountAsync(online.PublicCode!);
        await team.InformAsync(online.PublicCode!, new PublicFeedbackRequest(
            Relationship.Family, "Message fictif", "Personne fictive", "+237600000002", Consent: true));
        await team.RecordAsync(first.Id, new RecordFeedbackRequest(FeedbackChannel.Call, "Appel fictif", FollowUp.CallBack));

        // Second dossier : retourné tout de suite.
        var second = await team.SubmitNewAsync();
        await ReviewTeam.ReturnAsync(team.FirstClient, second.Id, CorrectionReason.Wording);

        var found = await ReadAsync(team);

        (found.CasesOpened, found.CasesPublished, found.CasesOnline).ShouldBe((2, 1, 1));
        found.PublicationHours!.Value.ShouldBe(3, 0.01);
        (found.Decisions, found.Returns).ShouldBe((2, 1));
        found.DecisionHours!.Value.ShouldBe(1, 0.01);
        (found.FeedbackReceived, found.FeedbackFromForm).ShouldBe((2, 1));
        found.TopReleases.ShouldBe([new TopReleaseDto(first.Id, first.Reference, 1, 0)]);
        found.Trend.Count.ShouldBe(30);
        found.Trend[^1].Views.ShouldBe(1);
    }

    [Fact]
    public async Task Get_CountsMediaFailuresAndClosuresStillClosed()
    {
        var team = await TeamAsync();
        await using (var context = database.CreateContext(team.Hospital.Id, api.Factory.Clock))
        {
            var online = await team.PublishNewAsync();
            var release = await context.Set<ReleaseVersion>().SingleAsync(v => v.CaseId == online.Id, Ct);
            foreach (var (name, state) in new[] { ("a", DeliveryState.Done), ("b", DeliveryState.Failed), ("c", DeliveryState.Cancelled) })
            {
                context.Add(new Publication
                {
                    CaseId = online.Id, ReleaseId = release.Id, Channel = Channel.Media, MediaName = name, MediaEmail = $"{name}@media.test", State = state,
                });
            }

            await context.SaveChangesAsync(Ct);
        }

        var closed = await team.PublishNewAsync();
        await CloseAsync(team, closed.Id, ClosureReason.NoFollowUp);
        await team.ChangeStageAsync(closed.Id, "reopen");
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await CloseAsync(team, closed.Id, ClosureReason.RelativesFound);
        var reopened = await team.PublishNewAsync();
        await CloseAsync(team, reopened.Id, ClosureReason.RelativesFound);
        await team.ChangeStageAsync(reopened.Id, "reopen");

        var found = await ReadAsync(team);

        (found.MediaSent, found.MediaFailed).ShouldBe((2, 1));
        found.Closures.ShouldBe([new ClosureCountDto(ClosureReason.RelativesFound, 1)]);
    }

    [Fact]
    public async Task Get_LimitsToPeriodAndGroupsDays()
    {
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();
        await CountAsync(online.PublicCode!);
        api.Factory.Clock.Advance(TimeSpan.FromDays(40));
        await team.SignInAgainAsync();
        await CountAsync(online.PublicCode!);

        var month = await ReadAsync(team);
        (month.Audience.Views, month.CasesOpened, month.CasesPublished, month.CasesOnline).ShouldBe((1, 0, 0, 1));
        month.PublicationHours.ShouldBeNull();
        var quarter = await ReadAsync(team, "quarter");
        (quarter.Audience.Views, quarter.CasesPublished, quarter.Trend.Count, quarter.Trend.Sum(t => t.Views)).ShouldBe((2, 1, 13, 2));
        var year = await ReadAsync(team, "year");
        (year.Trend.Count, year.Trend.Sum(t => t.Views), year.From.Day).ShouldBe((12, 2, 1));
    }

    [Fact]
    public async Task Get_IsLimitedToEstablishmentAndToAllowedRoles()
    {
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();
        await CountAsync(online.PublicCode!);
        var other = await api.AddHospitalAsync();

        var empty = await ReadAsync(await api.SignedInAsync(other.Admin));
        (empty.CasesOpened, empty.CasesOnline, empty.Audience.Views, empty.TopReleases.Count).ShouldBe((0, 0, 0, 0));
        (await ReadAsync(await api.SignedInAsync(await api.AddMemberAsync(team.Hospital.Id, team.Hospital.ReadingRoleId)))).CasesOpened.ShouldBe(1);
        var none = await api.SignedInAsync(await api.AddMemberAsync(team.Hospital.Id));
        (await SendAsync(none, HttpMethod.Get, "/api/statistics")).Status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Platform_AddsUpEstablishmentsWithoutNamingThem()
    {
        var superAdmin = await api.SignedInAsync(await api.AddSuperAdminAsync());
        var before = await PlatformAsync(superAdmin);

        // Une vraie horloge avance entre deux lectures de la même requête.
        api.Factory.Clock.AutoAdvanceAmount = TimeSpan.FromMilliseconds(1);
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();
        await CountAsync(online.PublicCode!);
        var closed = await team.PublishNewAsync();
        await CloseAsync(team, closed.Id, ClosureReason.RelativesFound);
        await (await TeamAsync()).PublishNewAsync();

        var after = await PlatformAsync(superAdmin);

        (after.ActiveEstablishments - before.ActiveEstablishments).ShouldBe(2);
        (after.ReleasesOnline - before.ReleasesOnline).ShouldBe(2);
        (after.CasesPublished - before.CasesPublished).ShouldBe(3);
        (after.CasesClosed - before.CasesClosed, after.RelativesFound - before.RelativesFound).ShouldBe((1, 1));
        (after.Audience.Views - before.Audience.Views).ShouldBe(1);
        var reply = await SendAsync(superAdmin, HttpMethod.Get, "/api/super-admin/statistics");
        reply.Body.ToString().ShouldNotContain(online.Reference);
    }

    [Fact]
    public async Task Quiet_ListsForgottenNoticesUntilSomethingHappens()
    {
        var team = await TeamAsync();
        var online = await team.PublishNewAsync();
        await team.ApproveNewAsync();
        (await QuietAsync(team)).ShouldBeEmpty();

        await WaitAsync(team, days: 8);
        (await QuietAsync(team)).ShouldBe([online.Id]);

        (await ConfirmAsync(team, online.Id)).Status.ShouldBe(HttpStatusCode.OK);
        (await QuietAsync(team)).ShouldBeEmpty();

        await WaitAsync(team, days: 8);
        await team.RecordAsync(online.Id, new RecordFeedbackRequest(FeedbackChannel.Call, "Appel fictif", FollowUp.CallBack));
        (await QuietAsync(team)).ShouldBeEmpty();

        await WaitAsync(team, days: 8);
        await SendAsync(team.EditorClient, HttpMethod.Post, $"/api/cases/{online.Id}/publications", new ConfirmChannelRequest(Channel.Poster));
        (await QuietAsync(team)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Quiet_FollowsEstablishmentDelayAndPermission()
    {
        var team = await TeamAsync();
        await team.PublishNewAsync();
        await team.ChangeAsync(database, e => e.QuietDays = 30);

        await WaitAsync(team, days: 8);
        (await QuietAsync(team)).ShouldBeEmpty();
        await WaitAsync(team, days: 23);
        (await QuietAsync(team)).Count.ShouldBe(1);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).Quiet.Total.ShouldBe(0);
    }

    [Fact]
    public async Task ConfirmCurrent_NotOnlineOrElsewhere_IsRefused()
    {
        var team = await TeamAsync();
        var waiting = await team.SubmitNewAsync();
        var online = await team.PublishNewAsync();
        var other = await TeamAsync();

        (await ConfirmAsync(team, waiting.Id)).ShouldFail(HttpStatusCode.Conflict, CaseErrorCodes.NotOnline);
        (await ConfirmAsync(other, online.Id)).ShouldFail(HttpStatusCode.NotFound, CaseErrorCodes.NotFound);
        await team.ChangeStageAsync(online.Id, "suspend", new SuspendCaseRequest("Vérification"));
        (await ConfirmAsync(team, online.Id)).ShouldFail(HttpStatusCode.Conflict, CaseErrorCodes.NotOnline);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static async Task<StatisticsDto> ReadAsync(HttpClient client, string period = "month")
        => ReviewTeam.Read<StatisticsDto>(await SendAsync(client, HttpMethod.Get, $"/api/statistics?period={period}"));

    private static Task<StatisticsDto> ReadAsync(ReviewTeam team, string period = "month") => ReadAsync(team.EditorClient, period);

    private static async Task<PlatformStatisticsDto> PlatformAsync(HttpClient client)
        => ReviewTeam.Read<PlatformStatisticsDto>(await SendAsync(client, HttpMethod.Get, "/api/super-admin/statistics"));

    private static async Task<List<Guid>> QuietAsync(ReviewTeam team)
        => [.. (await ReviewTeam.GetToDoAsync(team.EditorClient)).Quiet.Cases.Select(c => c.Id)];

    private static Task<ApiReply> ConfirmAsync(ReviewTeam team, Guid id)
        => SendAsync(team.EditorClient, HttpMethod.Post, $"/api/cases/{id}/still-current");

    private static async Task CloseAsync(ReviewTeam team, Guid id, ClosureReason reason)
        => (await team.ChangeStageAsync(id, "close", new CloseCaseRequest(reason))).Status.ShouldBe(HttpStatusCode.OK);

    private Task WaitAsync(ReviewTeam team, int days)
    {
        api.Factory.Clock.Advance(TimeSpan.FromDays(days));
        return team.SignInAgainAsync();
    }

    private async Task CountAsync(string code, PageCountKind kind = PageCountKind.View, HttpClient? client = null)
        => (await SendAsync(client ?? api.Anonymous(), HttpMethod.Post, $"/api/public/releases/{code}/count", new CountRequest(kind)))
            .Status.ShouldBe(HttpStatusCode.OK);

    private Task<ReviewTeam> TeamAsync() => ReviewTeam.CreateAsync(database, api, Publishing);
}
