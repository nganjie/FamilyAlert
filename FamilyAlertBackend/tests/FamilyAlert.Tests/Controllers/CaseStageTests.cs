using System.Net;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

public sealed class CaseStageTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private static readonly CloseCaseRequest Found = new(ClosureReason.RelativesFound, " Famille fictive jointe ");

    private readonly AccountApi api = new(database);

    [Fact]
    public async Task Close_WithdrawsTheNoticeAndKeepsTheReason()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        var closed = ReviewTeam.Read<CaseDetailDto>(await team.ChangeStageAsync(published.Id, "close", Found));

        (closed.Stage, closed.Status, closed.OnlineVersion).ShouldBe((CaseStage.Closed, ReleaseStatus.Withdrawn, null));
        closed.Versions[0].Publication!.Reason.ShouldBe(WithdrawalReason.CaseClosed);
        var closing = closed.Events.ShouldHaveSingleItem();
        (closing.Kind, closing.Reason, closing.Comment, closing.By)
            .ShouldBe((CaseEventKind.Closed, ClosureReason.RelativesFound, "Famille fictive jointe", "Personne fictive"));
        var page = await team.GetPageAsync(published.PublicCode!);
        page.Release.ShouldBeNull();
        page.Contact.ShouldNotBeNull();

        // Même demande renvoyée : aucun second effet. Autre demande : refusée.
        ReviewTeam.Read<CaseDetailDto>(await team.ChangeStageAsync(published.Id, "close", Found)).Events.Count.ShouldBe(1);
        (await team.ChangeStageAsync(published.Id, "close", new CloseCaseRequest(ClosureReason.NoFollowUp))).ErrorCode.ShouldBe("case.stage_changed");
        (await team.ChangeStageAsync(published.Id, "suspend", new SuspendCaseRequest("x"))).ErrorCode.ShouldBe("case.stage_changed");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Close_CancelsTheNoticeInProgress(bool isApproved)
    {
        var team = await TeamAsync();
        var pending = isApproved ? await team.ApproveNewAsync() : await team.SubmitNewAsync();

        var closed = ReviewTeam.Read<CaseDetailDto>(await team.ChangeStageAsync(pending.Id, "close", Found));

        closed.Versions[0].Status.ShouldBe(ReleaseStatus.Recalled);
        (await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id)).Status.ShouldBe(HttpStatusCode.Conflict);
        (await team.PublishAsync(pending.Id)).ErrorCode.ShouldBe("case.not_active");
        (await team.SaveAsync(closed, 41)).ErrorCode.ShouldBe("case.not_active");
        (await AccountApi.SendAsync(team.EditorClient, HttpMethod.Post, $"/api/cases/{pending.Id}/submit", new SubmitCaseRequest(closed.Version)))
            .ErrorCode.ShouldBe("case.not_active");
    }

    [Fact]
    public async Task ClosedCase_IsFoundOnlyBySearchOrStage()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        await team.ChangeStageAsync(published.Id, "close", Found);

        (await FindAsync(team, string.Empty)).ShouldBeEmpty();
        (await FindAsync(team, "status=withdrawn")).ShouldBeEmpty();
        (await FindAsync(team, $"q={published.Reference}")).ShouldHaveSingleItem().Stage.ShouldBe(CaseStage.Closed);
        (await FindAsync(team, "stage=closed")).ShouldHaveSingleItem();
        (await FindAsync(team, "stage=suspended")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Reopen_DoesNotPutTheNoticeBackOnline()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        await team.ChangeStageAsync(published.Id, "close", Found);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));

        var reopened = ReviewTeam.Read<CaseDetailDto>(await team.ChangeStageAsync(published.Id, "reopen"));

        reopened.Stage.ShouldBe(CaseStage.Active);
        reopened.Events.Select(e => e.Kind).ShouldBe([CaseEventKind.Reopened, CaseEventKind.Closed]);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldBeNull();
        await team.SubmitAsync(reopened);
    }

    [Fact]
    public async Task Suspend_HidesTheNoticeUntilResumed()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        (await team.ChangeStageAsync(published.Id, "suspend", new SuspendCaseRequest("  "))).ErrorCode.ShouldBe("case.comment_required");

        var suspended = ReviewTeam.Read<CaseDetailDto>(
            await team.ChangeStageAsync(published.Id, "suspend", new SuspendCaseRequest("Décision externe")));

        suspended.Stage.ShouldBe(CaseStage.Suspended);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldBeNull();
        (await FindAsync(team, "status=published")).ShouldBeEmpty();
        (await FindAsync(team, "stage=suspended")).ShouldHaveSingleItem().IsOnline.ShouldBeFalse();
        (await team.SaveAsync(suspended, 41)).ErrorCode.ShouldBe("case.not_active");

        ReviewTeam.Read<CaseDetailDto>(await team.ChangeStageAsync(published.Id, "resume")).Stage.ShouldBe(CaseStage.Active);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldNotBeNull();
        (await team.ReadReleaseLogAsync(published.Id)).ShouldNotContain("Décision externe");
    }

    [Fact]
    public async Task SuspendedCase_WaitsWithoutDecisionPublicationOrReminder()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();
        await team.SendNotificationsAsync();
        await team.ChangeStageAsync(pending.Id, "suspend", new SuspendCaseRequest("Attente"));

        (await ReviewTeam.GetToDoAsync(team.FirstClient)).ToApprove.Total.ShouldBe(0);
        (await ReviewTeam.GetAsync(team.FirstClient, pending.Id)).CanDecide.ShouldBeFalse();
        (await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id)).ErrorCode.ShouldBe("case.not_active");
        (await team.RecallAsync(pending.Id)).ErrorCode.ShouldBe("case.not_active");
        api.Factory.Clock.Advance(TimeSpan.FromHours(3));
        await team.SendNotificationsAsync();
        api.Factory.Emails.To(team.First.Email).Count.ShouldBe(1);

        await team.SignInAgainAsync();
        await team.ChangeStageAsync(pending.Id, "resume");
        await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id);
        await team.ChangeStageAsync(pending.Id, "suspend", new SuspendCaseRequest("Attente"));
        (await team.PublishAsync(pending.Id)).ErrorCode.ShouldBe("case.not_active");
    }

    [Theory]
    [InlineData(ClosureReason.Other, " ", "case.comment_required")]
    [InlineData(ClosureReason.BodyReturned, null, "request.invalid")]
    public async Task Close_WithAnInvalidReason_IsRefused(ClosureReason reason, string? comment, string error)
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        (await team.ChangeStageAsync(published.Id, "close", new CloseCaseRequest(reason, comment))).ErrorCode.ShouldBe(error);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldNotBeNull();
    }

    [Fact]
    public async Task Stage_NeedsItsPermissionAndTheSameEstablishment()
    {
        var team = await TeamAsync();
        var stranger = await TeamAsync();
        var published = await team.PublishNewAsync();

        foreach (var (action, body) in new (string, object?)[]
                 {
                     ("close", Found), ("reopen", null), ("suspend", new SuspendCaseRequest("x")), ("resume", null),
                 })
        {
            (await team.ChangeStageAsync(published.Id, action, body, team.FirstClient)).Status.ShouldBe(HttpStatusCode.Forbidden);
            (await team.ChangeStageAsync(published.Id, action, body, stranger.EditorClient)).ErrorCode.ShouldBe("case.not_found");
        }
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static async Task<IReadOnlyList<CaseListItemDto>> FindAsync(ReviewTeam team, string query)
        => ReviewTeam.Read<PaginatedResponse<CaseListItemDto>>(
            await AccountApi.SendAsync(team.EditorClient, HttpMethod.Get, $"/api/cases?{query}")).Data;

    private Task<ReviewTeam> TeamAsync()
        => ReviewTeam.CreateAsync(database, api, Permission.PublishReleases, Permission.CloseCases);
}
