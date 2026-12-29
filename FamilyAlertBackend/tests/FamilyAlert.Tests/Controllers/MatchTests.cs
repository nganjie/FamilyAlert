using System.Net;
using System.Text.Json;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class MatchTests : IClassFixture<TestDatabaseFixture>, IAsyncLifetime
{
    private readonly TestDatabaseFixture database;
    private readonly AccountApi api;
    private readonly SearchDesk desk;
    private readonly string name = SearchDesk.NewName();

    public MatchTests(TestDatabaseFixture database)
    {
        this.database = database;
        api = new AccountApi(database);
        desk = new SearchDesk(database, api);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private SearchedPersonDto Person => new() { FullName = name, Age = 41, DescriptiveSigns = "Signe confidentiel" };

    public async ValueTask InitializeAsync() => await desk.ResetAsync();

    [Fact]
    public async Task NewSearch_IsProposedWithoutTellingAnything()
    {
        var team = await TeamAsync();
        var draft = await AddCaseAsync(team);
        var (_, session) = await desk.OpenAsync(Person);

        await desk.RunAsync();
        await desk.RunAsync();

        var match = (await SearchDesk.ListAsync(team.EditorClient)).ShouldHaveSingleItem();
        (match.Case.Id, match.SearchReference, match.Status).ShouldBe((draft.Id, session.Reference, MatchStatus.Proposed));
        match.Score.ShouldBeGreaterThanOrEqualTo(60);
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).Matches.Total.ShouldBe(1);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).Matches.Total.ShouldBe(0);
        var detail = await SearchDesk.GetAsync(team.EditorClient, match.Id);
        (detail.Person, detail.CanViewContact).ShouldBe((Person, false));
        detail.Criteria.ShouldContain(new MatchCriterion(MatchCriterionKind.Age, MatchResult.Match, 15, 15));

        await team.SendNotificationsAsync();
        var message = api.Emails.To(team.Editor.Email)[^1];
        message.Subject.ShouldBe($"Piste à examiner — {draft.Reference}");
        message.Body.ShouldContain($"https://site.test/espace/pistes/{match.Id}");
        foreach (var secret in new[] { name, "confidentiel", "Demandeur", desk.Phone, session.Reference })
        {
            message.Body.ShouldNotContain(secret);
        }

        api.Emails.To(team.First.Email).ShouldNotContain(m => m.Subject.StartsWith("Piste"));

        // Le demandeur n'apprend rien (DA-00 §7.6).
        (await desk.MineAsync(session.Session, HttpMethod.Get)).Body.ToString().ShouldNotContain("match");
    }

    [Fact]
    public async Task Analysis_LooksAtEveryOpenCaseOfActiveEstablishmentsOnly()
    {
        var (near, suspended, closed) = (await TeamAsync(), await TeamAsync(), await TeamAsync());
        await AddCaseAsync(near);
        await AddCaseAsync(near);
        await AddCaseAsync(suspended);
        var gone = await AddCaseAsync(closed);
        await suspended.ChangeAsync(database, e => e.Status = EstablishmentStatus.Suspended);
        (await closed.ChangeStageAsync(gone.Id, "close", new CloseCaseRequest(ClosureReason.RelativesFound))).Status.ShouldBe(HttpStatusCode.OK);

        var (id, _) = await desk.OpenAsync(Person);
        await desk.RunAsync();

        // Deux dossiers semblables dans le même établissement : une seule piste par analyse, l'autre à la suivante.
        (await ProposalsAsync(id)).ShouldBe([near.Hospital.Id]);
        api.Factory.Clock.Advance(TimeSpan.FromDays(1));
        await desk.RunAsync();
        (await ProposalsAsync(id)).ShouldBe([near.Hospital.Id, near.Hospital.Id]);
    }

    [Fact]
    public async Task NewCase_IsComparedOnceItHasSettled()
    {
        var (id, _) = await desk.OpenAsync(Person);
        await desk.RunAsync();
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var team = await TeamAsync();
        await AddCaseAsync(team);

        await desk.RunAsync();
        (await ProposalsAsync(id)).ShouldBeEmpty();
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(11));
        await desk.RunAsync();

        (await ProposalsAsync(id)).ShouldBe([team.Hospital.Id]);
        (await ReadSearchAsync(id)).Attempts.ShouldBe(1);
        await desk.RunAsync();
        (await ProposalsAsync(id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Calendar_EndsThenRestartsOnce()
    {
        var (id, session) = await desk.OpenAsync(Person);
        foreach (var days in new[] { 0, 1, 2, 4, 7, 16, 30 })
        {
            api.Factory.Clock.Advance(TimeSpan.FromDays(days));
            await desk.RunAsync();
        }

        (await ReadSearchAsync(id)).Attempts.ShouldBe(7);
        api.Factory.Clock.Advance(TimeSpan.FromDays(23));
        await desk.RunAsync();
        api.Factory.Sms.To(desk.Phone)[^1].ShouldContain("s'arrête dans quelques jours");
        api.Factory.Clock.Advance(TimeSpan.FromDays(7));
        await desk.RunAsync();

        var search = await ReadSearchAsync(id);
        (search.Status, search.Attempts, search.NextAnalysisAt).ShouldBe((SearchStatus.Exhausted, 8, null));
        api.Factory.Sms.To(desk.Phone)[^1].ShouldContain("sont terminées");

        var session2 = await TrackAsync(session.TrackingCode);
        (await desk.ReadMineAsync(session2)).CanReactivate.ShouldBeTrue();
        ReviewTeam.Read<MySearchDto>(await desk.MineAsync(session2, HttpMethod.Post, "/reactivate")).Status.ShouldBe(SearchStatus.Active);
        await desk.RunAsync();
        (await ReadSearchAsync(id)).Attempts.ShouldBe(1);

        // Une seule relance.
        await api.ReadAsync(c => c.Set<SearchRequest>().Where(s => s.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SearchStatus.Exhausted), Ct));
        (await desk.ReadMineAsync(session2)).CanReactivate.ShouldBeFalse();
        (await desk.MineAsync(session2, HttpMethod.Post, "/reactivate")).ErrorCode.ShouldBe("search.closed");
    }

    [Fact]
    public async Task CompletedDescription_IsAnalysedAgainWithoutUsingAnAttempt()
    {
        var team = await TeamAsync();
        await AddCaseAsync(team);
        var (id, session) = await desk.OpenAsync(new SearchedPersonDto { FullName = SearchDesk.NewName(), Age = 41 });
        await desk.RunAsync();
        (await ProposalsAsync(id)).ShouldBeEmpty();
        var seen = await desk.ReadMineAsync(session.Session);

        await desk.MineAsync(session.Session, HttpMethod.Put, body: new UpdateSearchRequest(Person with { Age = 47 }, seen.Version));
        await desk.RunAsync();
        var first = (await SearchDesk.ListAsync(team.EditorClient)).ShouldHaveSingleItem();
        seen = await desk.ReadMineAsync(session.Session);
        await desk.MineAsync(session.Session, HttpMethod.Put, body: new UpdateSearchRequest(Person, seen.Version));
        await desk.RunAsync();

        // Une piste pas encore examinée suit la description.
        (await SearchDesk.ListAsync(team.EditorClient)).ShouldHaveSingleItem().Score.ShouldBeGreaterThan(first.Score);
        (await ReadSearchAsync(id)).Attempts.ShouldBe(1);
    }

    [Fact]
    public async Task Plausible_AddsAnInformationThenShowsTheContactAndConfirms()
    {
        var (team, match, session) = await ProposeAsync();
        (await SearchDesk.DecideAsync(team.EditorClient, match.Id, "contact")).ErrorCode.ShouldBe("match.contact_hidden");
        (await SearchDesk.DecideAsync(team.EditorClient, match.Id, "confirm")).ErrorCode.ShouldBe("match.already_decided");

        var accepted = ReviewTeam.Read<MatchDetailDto>(await SearchDesk.DecideAsync(team.EditorClient, match.Id, "plausible"));
        await SearchDesk.DecideAsync(team.EditorClient, match.Id, "plausible");

        (accepted.Status, accepted.CanViewContact, accepted.DecidedBy).ShouldBe((MatchStatus.Plausible, true, "Personne fictive"));
        var feedback = (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, match.Case.Id)).ShouldHaveSingleItem();
        (feedback.Channel, feedback.Status, feedback.HasContact, feedback.MatchId)
            .ShouldBe((FeedbackChannel.Match, FeedbackStatus.ToVerify, false, match.Id));
        ReviewTeam.Read<CallerContactDto>(await SearchDesk.DecideAsync(team.EditorClient, match.Id, "contact"))
            .ShouldBe(new CallerContactDto("Demandeur Fictif", desk.Phone));
        (await api.ReadLogAsync(match.Id)).ShouldContain(e => e.Action == AuditAction.ContactViewed);

        ReviewTeam.Read<MatchDetailDto>(await SearchDesk.DecideAsync(team.EditorClient, match.Id, "confirm")).Status.ShouldBe(MatchStatus.Confirmed);
        (await desk.ReadMineAsync(session.Session)).Status.ShouldBe(SearchStatus.Resolved);
        (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, match.Case.Id))[0].Status.ShouldBe(FeedbackStatus.Conclusive);
        (await SearchDesk.ListAsync(team.EditorClient)).ShouldBeEmpty();
        (await SearchDesk.ListAsync(team.EditorClient, pending: false)).ShouldHaveSingleItem();
        (await ReviewTeam.GetAsync(team.EditorClient, match.Case.Id)).Stage.ShouldBe(CaseStage.Active);

        var log = JsonSerializer.Serialize(await api.ReadLogAsync(match.Id));
        log.ShouldNotContain(name);
        log.ShouldNotContain("Demandeur");
        var admin = await api.SignedInAsync(team.Hospital.Admin);
        var journal = ReviewTeam.Read<JournalPageDto>(await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/admin/journal?topic=caller_contacts"));
        journal.Entries.ShouldHaveSingleItem().Reference.ShouldBe(match.Case.Reference);
        (await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/admin/journal")).Body.ToString().ShouldNotContain("search_request");
    }

    [Fact]
    public async Task Dismissed_IsNeverProposedAgain()
    {
        var (team, match, _) = await ProposeAsync();
        await SearchDesk.DecideAsync(team.EditorClient, match.Id, "plausible");

        var dismissed = ReviewTeam.Read<MatchDetailDto>(
            await SearchDesk.DecideAsync(team.EditorClient, match.Id, "dismiss", new DismissMatchRequest(" Pas la même personne ")));

        (dismissed.Status, dismissed.Comment, dismissed.Person, dismissed.CanViewContact)
            .ShouldBe((MatchStatus.Dismissed, "Pas la même personne", null, false));
        (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, match.Case.Id))[0].Status.ShouldBe(FeedbackStatus.Inconclusive);
        (await SearchDesk.DecideAsync(team.EditorClient, match.Id, "contact")).ErrorCode.ShouldBe("match.contact_hidden");
        api.Factory.Clock.Advance(TimeSpan.FromDays(1));
        await desk.RunAsync();
        await team.SignInAgainAsync();
        (await SearchDesk.ListAsync(team.EditorClient)).ShouldBeEmpty();
        (await SearchDesk.ListAsync(team.EditorClient, pending: false)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task EndedSearch_HidesItsDescriptionAndRefusesDecisions()
    {
        var (team, match, session) = await ProposeAsync();
        await SearchDesk.DecideAsync(team.EditorClient, match.Id, "plausible");
        await desk.MineAsync(session.Session, HttpMethod.Post, "/withdraw");

        var expired = await SearchDesk.GetAsync(team.EditorClient, match.Id);

        (expired.Status, expired.Person, expired.CanViewContact).ShouldBe((MatchStatus.Expired, null, false));
        (await SearchDesk.DecideAsync(team.EditorClient, match.Id, "contact")).ErrorCode.ShouldBe("match.expired");
        (await SearchDesk.DecideAsync(team.EditorClient, match.Id, "confirm")).ErrorCode.ShouldBe("match.expired");
        (await SearchDesk.ListAsync(team.EditorClient)).ShouldBeEmpty();
        (await desk.ReadMineAsync(session.Session)).Status.ShouldBe(SearchStatus.Withdrawn);
    }

    [Fact]
    public async Task Match_NeedsItsPermissionAndTheSameEstablishment()
    {
        var (team, match, _) = await ProposeAsync();
        var stranger = await TeamAsync();

        foreach (var action in new[] { "plausible", "confirm", "dismiss", "contact", "report" })
        {
            var body = action == "report" ? (object)new ReportSearchRequest("Signalement fictif") : new DismissMatchRequest();
            (await SearchDesk.DecideAsync(stranger.EditorClient, match.Id, action, body)).ErrorCode.ShouldBe("match.not_found", action);
            (await SearchDesk.DecideAsync(team.FirstClient, match.Id, action, body)).Status.ShouldBe(HttpStatusCode.Forbidden, action);
        }

        (await AccountApi.SendAsync(stranger.EditorClient, HttpMethod.Get, $"/api/matches/{match.Id}")).ErrorCode.ShouldBe("match.not_found");
        (await SearchDesk.ListAsync(stranger.EditorClient, pending: false)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Report_LetsTheSuperAdminDisableWithoutSeeingPeopleOrCases()
    {
        var (team, match, session) = await ProposeAsync();
        await SearchDesk.DecideAsync(team.EditorClient, match.Id, "report", new ReportSearchRequest("Signalement fictif"));
        var superAdmin = await api.SignedInAsync(await api.AddSuperAdminAsync());
        var id = (await ReadPageAsync(superAdmin, $"?reported=true&q={session.Reference}")).ShouldHaveSingleItem().Id;

        var reply = await AccountApi.SendAsync(superAdmin, HttpMethod.Get, $"/api/super-admin/searches/{id}");

        var detail = ReviewTeam.Read<SearchDetailDto>(reply);
        (detail.Proposals, detail.Reports.Single().By is null).ShouldBe((1, false));
        foreach (var secret in new[] { "Demandeur", desk.Phone, match.Case.Reference, match.Case.Id.ToString() })
        {
            reply.Body.ToString().ShouldNotContain(secret);
        }

        (await DisableAsync(superAdmin, id, new DisableSearchRequest(DisableReason.Other))).ErrorCode.ShouldBe("search.comment_required");
        var disabled = ReviewTeam.Read<SearchDetailDto>(await DisableAsync(superAdmin, id, new DisableSearchRequest(DisableReason.Fraud)));

        (disabled.Status, disabled.Reports.Single().IsHandled).ShouldBe((SearchStatus.Disabled, true));
        (await DisableAsync(superAdmin, id, new DisableSearchRequest(DisableReason.Fraud))).ErrorCode.ShouldBe("search.closed");
        (await SearchDesk.ListAsync(team.EditorClient)).ShouldBeEmpty();
        await desk.RunAsync();
        api.Factory.Sms.To(desk.Phone)[^1].ShouldBe($"FamilyAlert : la demande {session.Reference} n'est plus active.");
    }

    [Fact]
    public async Task ClearedReport_LeavesTheSearchActive()
    {
        var (team, match, session) = await ProposeAsync();
        await SearchDesk.DecideAsync(team.EditorClient, match.Id, "report", new ReportSearchRequest("Signalement fictif"));
        var superAdmin = await api.SignedInAsync(await api.AddSuperAdminAsync());
        var id = (await ReadPageAsync(superAdmin, $"?q={session.Reference}")).ShouldHaveSingleItem().Id;

        ReviewTeam.Read<SearchDetailDto>(await AccountApi.SendAsync(superAdmin, HttpMethod.Post, $"/api/super-admin/searches/{id}/clear-reports"))
            .Status.ShouldBe(SearchStatus.Active);

        (await ReadPageAsync(superAdmin, $"?reported=true&q={session.Reference}")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Settings_ChangeTheThresholdAndTheCalendar()
    {
        var superAdmin = await api.SignedInAsync(await api.AddSuperAdminAsync());
        const string route = "/api/super-admin/searches/settings";
        ReviewTeam.Read<SearchOverviewDto>(await AccountApi.SendAsync(superAdmin, HttpMethod.Get, route)).Settings.Threshold.ShouldBe(60);
        foreach (var days in new int[][] { [1, 2], [0, 3, 3], [0, 400], [] })
        {
            (await AccountApi.SendAsync(superAdmin, HttpMethod.Put, route, new MatchingSettingsDto(60, 3, days))).ErrorCode.ShouldBe("request.invalid");
        }

        await AccountApi.SendAsync(superAdmin, HttpMethod.Put, route, new MatchingSettingsDto(70, 3, [0]));
        var saved = await AccountApi.SendAsync(superAdmin, HttpMethod.Put, route, new MatchingSettingsDto(95, 3, [0]));
        ReviewTeam.Read<SearchOverviewDto>(saved).Settings.Threshold.ShouldBe(95);
        await AddCaseAsync(await TeamAsync());
        var (id, _) = await desk.OpenAsync(Person with { Age = 50 });
        await desk.RunAsync();

        (await ProposalsAsync(id)).ShouldBeEmpty();
        (await ReadSearchAsync(id)).Status.ShouldBe(SearchStatus.Exhausted);
    }

    /// <summary>Deux établissements vérifient la même demande : un seul la résout.</summary>
    [Fact]
    public async Task TwoConfirmations_AtTheSameTime_KeepOnlyOne()
    {
        var teams = new[] { await TeamAsync(), await TeamAsync() };
        foreach (var team in teams)
        {
            await AddCaseAsync(team);
        }

        await desk.OpenAsync(Person);
        await desk.RunAsync();
        var matches = new List<Guid>();
        foreach (var team in teams)
        {
            matches.Add((await SearchDesk.ListAsync(team.EditorClient)).ShouldHaveSingleItem().Id);
            await SearchDesk.DecideAsync(team.EditorClient, matches[^1], "plausible");
        }

        var replies = await Task.WhenAll(teams.Zip(matches, (t, m) => SearchDesk.DecideAsync(t.EditorClient, m, "confirm")));

        replies.Count(r => r.Status == HttpStatusCode.OK).ShouldBe(1);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static async Task<IReadOnlyList<SearchListItemDto>> ReadPageAsync(HttpClient client, string query)
        => ReviewTeam.Read<PaginatedResponse<SearchListItemDto>>(
            await AccountApi.SendAsync(client, HttpMethod.Get, $"/api/super-admin/searches{query}")).Data;

    private static Task<ApiReply> DisableAsync(HttpClient client, Guid id, DisableSearchRequest request)
        => AccountApi.SendAsync(client, HttpMethod.Post, $"/api/super-admin/searches/{id}/disable", request);

    private Task<ReviewTeam> TeamAsync()
        => ReviewTeam.CreateAsync(database, api, Permission.ReviewMatches, Permission.CloseCases, Permission.RecordFeedback);

    /// <summary>Dossier jamais publié : le moteur le compare quand même (D-10).</summary>
    private async Task<CaseDetailDto> AddCaseAsync(ReviewTeam team)
    {
        var types = ReviewTeam.Read<List<CaseSheetTypeDto>>(await AccountApi.SendAsync(team.EditorClient, HttpMethod.Get, "/api/cases/types"));
        var type = types.First(t => t.Family == CaseFamily.Living && t.Name != "Patient non identifié");
        return ReviewTeam.Read<CaseDetailDto>(await AccountApi.SendAsync(
            team.EditorClient, HttpMethod.Post, "/api/cases", new SaveCaseRequest(type.Id, new PersonInfoDto { FullName = name, AgeFrom = 40 })));
    }

    private async Task<(ReviewTeam Team, MatchListItemDto Match, SearchSessionDto Session)> ProposeAsync()
    {
        var team = await TeamAsync();
        await AddCaseAsync(team);
        var (_, session) = await desk.OpenAsync(Person);
        await desk.RunAsync();
        return (team, (await SearchDesk.ListAsync(team.EditorClient)).ShouldHaveSingleItem(), session);
    }

    private async Task<string> TrackAsync(string trackingCode)
    {
        await desk.PostAsync($"/track/{trackingCode}/code");
        return ReviewTeam.Read<SearchSessionDto>(await desk.PostAsync(
            $"/track/{trackingCode}/session", new SearchCodeRequest(api.Factory.Sms.LastCode(desk.Phone)))).Session;
    }

    private Task<SearchRequest> ReadSearchAsync(Guid id)
        => api.ReadAsync(c => c.Set<SearchRequest>().AsNoTracking().SingleAsync(s => s.Id == id, Ct));

    private Task<List<Guid>> ProposalsAsync(Guid id) => api.ReadAsync(
        c => c.Set<MatchProposal>().IgnoreQueryFilters().Where(p => p.SearchRequestId == id).Select(p => p.EstablishmentId).ToListAsync(Ct));
}
