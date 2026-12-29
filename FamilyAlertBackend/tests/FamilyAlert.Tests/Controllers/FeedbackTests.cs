using System.Net;
using System.Text.Json;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

public sealed class FeedbackTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private static readonly PublicFeedbackRequest Info = new(
        Relationship.Neighbour, "Message fictif, rappelez le 699 00 00 01", "Visiteur Fictif", "699000001", Consent: true);

    private static readonly RecordFeedbackRequest Call = new(FeedbackChannel.Call, "Appel fictif", FollowUp.Summon);

    private readonly AccountApi api = new(database);

    [Fact]
    public async Task PublicForm_AddsAnInformationAndWarnsWithoutPersonalData()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        (await team.InformAsync(published.PublicCode!, Info)).Status.ShouldBe(HttpStatusCode.OK);

        var received = (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, published.Id)).ShouldHaveSingleItem();
        (received.Channel, received.Status, received.Relationship, received.FollowUp, received.HasContact, received.CreatedBy)
            .ShouldBe((FeedbackChannel.PublicForm, FeedbackStatus.New, Relationship.Neighbour, null, true, null));
        received.Summary.ShouldBe(Info.Message);
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).Feedback.Feedbacks.ShouldHaveSingleItem().Case.Reference.ShouldBe(published.Reference);
        (await team.FindAsync("published")).ShouldHaveSingleItem().PendingFeedbacks.ShouldBe(1);

        await team.SendNotificationsAsync();
        var message = api.Factory.Emails.To(team.Editor.Email)[^1];
        message.Subject.ShouldBe($"Information reçue — {published.Reference}");
        message.Body.ShouldContain($"https://site.test/espace/dossiers/{published.Id}");
        foreach (var secret in new[] { "Visiteur Fictif", "699 00", "699000001", "Message fictif", "robe" })
        {
            message.Body.ShouldNotContain(secret);
        }

        api.Factory.Emails.To(team.First.Email).ShouldNotContain(m => m.Subject.StartsWith("Information"));
    }

    [Fact]
    public async Task PublicForm_SentTwice_IsRecordedOnceAndAnnouncedOnceInAWave()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        await team.InformAsync(published.PublicCode!, Info);
        await team.InformAsync(published.PublicCode!, Info with { Phone = "+237 699 00 00 01", Message = $" {Info.Message} " });
        await team.InformAsync(published.PublicCode!, Info with { Message = "Autre message fictif" });
        await team.SendNotificationsAsync();

        (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, published.Id)).Count.ShouldBe(2);
        Announced(team).ShouldBe(1);

        api.Factory.Clock.Advance(TimeSpan.FromMinutes(16));
        await team.InformAsync(published.PublicCode!, Info with { Message = "Troisième message fictif" });
        await team.SendNotificationsAsync();
        Announced(team).ShouldBe(2);
    }

    [Fact]
    public async Task PublicForm_WithoutConsentOrByARobot_RecordsNothing()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        (await team.InformAsync(published.PublicCode!, Info with { Consent = false })).ErrorCode.ShouldBe("feedback.consent_required");
        (await team.InformAsync(published.PublicCode!, Info with { Message = "      " })).ErrorCode.ShouldBe("request.invalid");
        (await team.InformAsync(published.PublicCode!, Info with { Phone = "12" })).ErrorCode.ShouldBe("request.invalid");
        (await team.InformAsync(published.PublicCode!, Info with { Website = "x" })).Status.ShouldBe(HttpStatusCode.OK);

        (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, published.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task PublicForm_IsClosedWithTheNotice()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        (await team.InformAsync("inconnu", Info)).ErrorCode.ShouldBe("release.not_online");
        await team.ChangeStageAsync(published.Id, "suspend", new SuspendCaseRequest("x"));
        (await team.InformAsync(published.PublicCode!, Info)).ErrorCode.ShouldBe("release.not_online");
        await team.ChangeStageAsync(published.Id, "close", new CloseCaseRequest(ClosureReason.RelativesFound));
        (await team.InformAsync(published.PublicCode!, Info)).ErrorCode.ShouldBe("release.not_online");

        (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, published.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task PublicForm_IsLimitedPerAddress()
    {
        await using var limited = new AccountApi(database, ("RateLimits:FeedbacksPerHour", "1"));
        var client = limited.Anonymous();

        await AccountApi.SendAsync(client, HttpMethod.Post, "/api/public/releases/inconnu/feedback", Info);
        (await AccountApi.SendAsync(client, HttpMethod.Post, "/api/public/releases/inconnu/feedback", Info))
            .Status.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Contact_IsShownOnDemandAndLogged()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        await team.InformAsync(published.PublicCode!, Info);
        var id = (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, published.Id))[0].Id;

        // Sans la permission : ni coordonnées, ni numéro écrit dans le message.
        (await ViewContactAsync(team.FirstClient, id)).Status.ShouldBe(HttpStatusCode.Forbidden);
        var masked = (await ReviewTeam.ListFeedbacksAsync(team.FirstClient, published.Id))[0];
        masked.Summary.ShouldStartWith("Message fictif, rappelez le •••");
        masked.Summary.ShouldNotContain("699");
        (await ViewContactAsync((await TeamAsync()).EditorClient, id)).ErrorCode.ShouldBe("feedback.not_found");
        (await api.ReadLogAsync(id)).Count.ShouldBe(1);

        ReviewTeam.Read<CallerContactDto>(await ViewContactAsync(team.EditorClient, id))
            .ShouldBe(new CallerContactDto("Visiteur Fictif", "+237699000001"));

        var log = JsonSerializer.Serialize(await api.ReadLogAsync(id));
        (await api.ReadLogAsync(id)).Count.ShouldBe(2);
        foreach (var secret in new[] { "Visiteur", "699000001", "Message fictif" })
        {
            log.ShouldNotContain(secret);
        }
    }

    [Fact]
    public async Task Call_IsRecordedOnceThenHandledToItsConclusion()
    {
        var team = await TeamAsync();
        var draft = await team.SubmitNewAsync();
        var request = Call with { Id = Guid.CreateVersion7(), CallerPhone = "699 00 00 02" };

        var call = ReviewTeam.Read<FeedbackDto>(await team.RecordAsync(draft.Id, request));
        ReviewTeam.Read<FeedbackDto>(await team.RecordAsync(draft.Id, request)).Id.ShouldBe(call.Id);

        (call.Status, call.FollowUp, call.HasContact, call.CreatedBy).ShouldBe((FeedbackStatus.New, FollowUp.Summon, true, "Personne fictive"));
        (await team.HandleAsync(call, FeedbackStatus.New)).ErrorCode.ShouldBe("request.invalid");
        var checking = ReviewTeam.Read<FeedbackDto>(await team.HandleAsync(call, FeedbackStatus.ToVerify));
        (await SearchAsync(team, pending: true)).ShouldHaveSingleItem().Status.ShouldBe(FeedbackStatus.ToVerify);
        (await team.HandleAsync(call, FeedbackStatus.Conclusive)).ErrorCode.ShouldBe("data.concurrent_update");

        var done = ReviewTeam.Read<FeedbackDto>(await team.HandleAsync(checking, FeedbackStatus.Conclusive, " Note fictive "));

        (done.Status, done.Note).ShouldBe((FeedbackStatus.Conclusive, "Note fictive"));
        (await team.HandleAsync(checking, FeedbackStatus.Conclusive, "Note fictive")).Status.ShouldBe(HttpStatusCode.OK);
        (await SearchAsync(team, pending: true)).ShouldBeEmpty();
        (await SearchAsync(team, pending: false)).ShouldHaveSingleItem();
        (await ReviewTeam.GetAsync(team.EditorClient, draft.Id)).Stage.ShouldBe(CaseStage.Active);
    }

    [Fact]
    public async Task Closing_FilesEarlierInformationButNotTheNext()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        await team.RecordAsync(published.Id, Call);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await team.ChangeStageAsync(published.Id, "close", new CloseCaseRequest(ClosureReason.RelativesFound));
        (await SearchAsync(team, pending: true)).ShouldBeEmpty();
        (await ReviewTeam.ListFeedbacksAsync(team.EditorClient, published.Id)).Count.ShouldBe(1);

        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var late = ReviewTeam.Read<FeedbackDto>(await team.RecordAsync(published.Id, Call with { Summary = "Appel tardif" }));

        (await SearchAsync(team, pending: true)).ShouldHaveSingleItem().Id.ShouldBe(late.Id);
        ReviewTeam.Read<PaginatedResponse<CaseListItemDto>>(await AccountApi.SendAsync(team.EditorClient, HttpMethod.Get, "/api/cases?stage=closed"))
            .Data.ShouldHaveSingleItem().PendingFeedbacks.ShouldBe(1);
    }

    [Fact]
    public async Task Feedback_NeedsItsPermissionAndTheSameEstablishment()
    {
        var team = await TeamAsync();
        var stranger = await TeamAsync();
        var published = await team.PublishNewAsync();
        var call = ReviewTeam.Read<FeedbackDto>(await team.RecordAsync(published.Id, Call));

        (await team.RecordAsync(published.Id, Call, team.FirstClient)).Status.ShouldBe(HttpStatusCode.Forbidden);
        (await team.HandleAsync(call, FeedbackStatus.ToVerify, client: team.FirstClient)).Status.ShouldBe(HttpStatusCode.Forbidden);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).Feedback.Total.ShouldBe(0);
        (await team.RecordAsync(published.Id, Call, stranger.EditorClient)).ErrorCode.ShouldBe("case.not_found");
        (await team.HandleAsync(call, FeedbackStatus.ToVerify, client: stranger.EditorClient)).ErrorCode.ShouldBe("feedback.not_found");
        (await SearchAsync(stranger, pending: false)).ShouldBeEmpty();
        (await AccountApi.SendAsync(stranger.EditorClient, HttpMethod.Get, $"/api/cases/{published.Id}/feedbacks")).ErrorCode.ShouldBe("case.not_found");
        (await team.RecordAsync(published.Id, Call with { Channel = FeedbackChannel.PublicForm })).ErrorCode.ShouldBe("request.invalid");
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static Task<ApiReply> ViewContactAsync(HttpClient client, Guid id)
        => AccountApi.SendAsync(client, HttpMethod.Post, $"/api/feedbacks/{id}/contact");

    private static async Task<IReadOnlyList<FeedbackDto>> SearchAsync(ReviewTeam team, bool pending)
        => ReviewTeam.Read<PaginatedResponse<FeedbackDto>>(
            await AccountApi.SendAsync(team.EditorClient, HttpMethod.Get, $"/api/feedbacks?pending={(pending ? "true" : "false")}")).Data;

    private int Announced(ReviewTeam team)
        => api.Factory.Emails.To(team.Editor.Email).Count(m => m.Subject.StartsWith("Information", StringComparison.Ordinal));

    private Task<ReviewTeam> TeamAsync() => ReviewTeam.CreateAsync(
        database, api, Permission.PublishReleases, Permission.CloseCases, Permission.RecordFeedback, Permission.ViewCallerContacts);
}
