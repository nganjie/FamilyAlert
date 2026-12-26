using System.Net;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

public sealed class PublicationTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    [Fact]
    public async Task Publish_PutsTheApprovedTextOnline()
    {
        var team = await TeamAsync();
        var approved = await team.ApproveNewAsync();
        var toDo = await ReviewTeam.GetToDoAsync(team.EditorClient);
        toDo.ToPublish.Cases.ShouldHaveSingleItem().Id.ShouldBe(approved.Id);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).ToPublish.Total.ShouldBe(0);

        var published = ReviewTeam.Read<CaseDetailDto>(await team.PublishAsync(approved.Id));

        (published.Status, published.OnlineVersion, published.IsUnchanged).ShouldBe((ReleaseStatus.Published, 1, true));
        published.PublicCode.ShouldNotBeNull().Length.ShouldBe(10);
        var publication = published.Versions[0].Publication.ShouldNotBeNull();
        (publication.PublishedBy, publication.WithdrawnAt).ShouldBe(("Personne fictive", null));
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToPublish.Total.ShouldBe(0);

        var page = await team.GetPageAsync(published.PublicCode);
        page.Release.ShouldNotBeNull().Content.ShouldBe(approved.Versions[0].Content);
    }

    [Fact]
    public async Task Publish_WithoutApproval_IsRefused()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();
        var early = await team.PublishAsync(pending.Id);
        (early.Status, early.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case.not_approved"));

        await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id);
        await team.RecallAsync(pending.Id);
        (await team.PublishAsync(pending.Id)).ErrorCode.ShouldBe("case.not_approved");
        (await team.PublishAsync(pending.Id, number: 2)).ErrorCode.ShouldBe("case.not_found");
    }

    [Fact]
    public async Task Publish_WhenTheContentWasAltered_IsRefused()
    {
        var team = await TeamAsync();
        var approved = await team.ApproveNewAsync();
        await team.AlterContentAsync(database, approved.Id);

        (await team.PublishAsync(approved.Id)).ErrorCode.ShouldBe("case.not_approved");
    }

    [Fact]
    public async Task Publish_Repeated_HasNoSecondEffectAndTellsOthersItIsDone()
    {
        var team = await TeamAsync();
        var colleague = await team.AddEditorAsync();
        var approved = await team.ApproveNewAsync();
        var first = ReviewTeam.Read<CaseDetailDto>(await team.PublishAsync(approved.Id));
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));

        var again = ReviewTeam.Read<CaseDetailDto>(await team.PublishAsync(approved.Id));
        again.Versions[0].Publication.ShouldBe(first.Versions[0].Publication);
        again.PublicCode.ShouldBe(first.PublicCode);

        var late = await team.PublishAsync(approved.Id, client: colleague);
        (late.Status, late.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case.already_published"));
    }

    [Fact]
    public async Task Publish_AtTheSameTime_KeepsOnlyOne()
    {
        var team = await TeamAsync();
        var colleague = await team.AddEditorAsync();
        var approved = await team.ApproveNewAsync();

        var replies = await Task.WhenAll(team.PublishAsync(approved.Id), team.PublishAsync(approved.Id, client: colleague));

        replies.Count(r => r.Status == HttpStatusCode.OK).ShouldBe(1);
        replies.Single(r => r.Status != HttpStatusCode.OK).ErrorCode.ShouldBe("case.already_published");
    }

    [Fact]
    public async Task Correction_KeepsTheOldTextOnlineUntilTheNewOneIsPublished()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        var code = published.PublicCode!;

        var edited = ReviewTeam.Read<CaseDetailDto>(await team.SaveAsync(published, 41));
        (edited.Status, edited.IsUnchanged).ShouldBe((ReleaseStatus.Published, false));
        var pending = await team.SubmitAsync(edited);
        (pending.Status, pending.OnlineVersion).ShouldBe((ReleaseStatus.PendingApproval, 1));
        (await team.FindAsync("draft")).ShouldBeEmpty();
        (await team.FindAsync("published")).ShouldHaveSingleItem().IsOnline.ShouldBeTrue();
        await ReviewTeam.ApproveAsync(team.FirstClient, published.Id, number: 2);
        (await team.GetPageAsync(code)).Release!.Content.ShouldBe(published.Versions[0].Content);

        var replaced = ReviewTeam.Read<CaseDetailDto>(await team.PublishAsync(published.Id, number: 2));

        replaced.PublicCode.ShouldBe(code);
        replaced.Versions.Select(v => (v.Number, v.Status)).ShouldBe([(2, ReleaseStatus.Published), (1, ReleaseStatus.Withdrawn)]);
        replaced.Versions[1].Publication!.Reason.ShouldBe(WithdrawalReason.Replaced);
        (await team.GetPageAsync(code)).Release!.Content.ShouldBe(replaced.Versions[0].Content);
    }

    [Fact]
    public async Task Correction_RecalledOrReturned_LeavesTheOnlineNoticeAlone()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        await team.SubmitAsync(ReviewTeam.Read<CaseDetailDto>(await team.SaveAsync(published, 41)));

        var recalled = ReviewTeam.Read<CaseDetailDto>(await team.RecallAsync(published.Id));

        (recalled.Status, recalled.OnlineVersion).ShouldBe((ReleaseStatus.Published, 1));
        (await team.FindAsync("draft")).ShouldBeEmpty();
        (await team.FindAsync("published")).ShouldHaveSingleItem().Status.ShouldBe(ReleaseStatus.Published);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldNotBeNull();

        await team.SubmitAsync(recalled);
        await ReviewTeam.ReturnAsync(team.FirstClient, published.Id, CorrectionReason.Wording, number: 3);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldNotBeNull();
    }

    [Fact]
    public async Task Submit_WithTheTextAlreadyOnline_IsRefused()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        var reply = await AccountApi.SendAsync(
            team.EditorClient, HttpMethod.Post, $"/api/cases/{published.Id}/submit", new SubmitCaseRequest(published.Version));

        (reply.Status, reply.ErrorCode).ShouldBe((HttpStatusCode.UnprocessableEntity, "case.unchanged"));
    }

    [Fact]
    public async Task Withdraw_HidesTheContentAtOnceAndKeepsTheReason()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        var withdrawn = ReviewTeam.Read<CaseDetailDto>(await team.WithdrawAsync(published.Id, WithdrawalReason.Requested, "  Demande fictive "));

        (withdrawn.Status, withdrawn.OnlineVersion).ShouldBe((ReleaseStatus.Withdrawn, null));
        var publication = withdrawn.Versions[0].Publication.ShouldNotBeNull();
        (publication.Reason, publication.Comment, publication.WithdrawnBy)
            .ShouldBe((WithdrawalReason.Requested, "Demande fictive", "Personne fictive"));
        var page = await team.GetPageAsync(published.PublicCode!);
        page.Release.ShouldBeNull();
        page.Contact.ShouldNotBeNull().EstablishmentPhone.ShouldBe("+237600000000");

        // Même demande renvoyée : aucun second effet. Autre demande : refusée.
        (await team.WithdrawAsync(published.Id, WithdrawalReason.Requested, "Demande fictive")).Status.ShouldBe(HttpStatusCode.OK);
        (await team.WithdrawAsync(published.Id, WithdrawalReason.Mistake)).ErrorCode.ShouldBe("case.not_online");
        (await team.PublishAsync(published.Id)).ErrorCode.ShouldBe("case.already_published");

        (await team.ReadReleaseLogAsync(published.Id)).ShouldNotContain("Demande fictive");
    }

    [Fact]
    public async Task Withdraw_ThenPublishAgain_KeepsTheSameAddress()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        var withdrawn = ReviewTeam.Read<CaseDetailDto>(await team.WithdrawAsync(published.Id, WithdrawalReason.Mistake));

        await team.SubmitAsync(withdrawn);
        await ReviewTeam.ApproveAsync(team.FirstClient, published.Id, number: 2);
        var again = ReviewTeam.Read<CaseDetailDto>(await team.PublishAsync(published.Id, number: 2));

        again.PublicCode.ShouldBe(published.PublicCode);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldNotBeNull();
    }

    [Theory]
    [InlineData(WithdrawalReason.Other, null, "case.comment_required")]
    [InlineData(WithdrawalReason.Other, "   ", "case.comment_required")]
    [InlineData(WithdrawalReason.Replaced, "x", "request.invalid")]
    public async Task Withdraw_WithAnInvalidReason_IsRefused(WithdrawalReason reason, string? comment, string error)
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();

        (await team.WithdrawAsync(published.Id, reason, comment)).ErrorCode.ShouldBe(error);
        (await team.GetPageAsync(published.PublicCode!)).Release.ShouldNotBeNull();
    }

    [Fact]
    public async Task PublishAndWithdraw_NeedTheirPermissionAndTheSameEstablishment()
    {
        var team = await TeamAsync();
        var approved = await team.ApproveNewAsync();
        (await team.PublishAsync(approved.Id, client: team.FirstClient)).Status.ShouldBe(HttpStatusCode.Forbidden);

        var stranger = await TeamAsync();
        (await team.PublishAsync(approved.Id, client: stranger.EditorClient)).ErrorCode.ShouldBe("case.not_found");

        await team.PublishAsync(approved.Id);
        (await team.WithdrawAsync(approved.Id, WithdrawalReason.Mistake, client: team.FirstClient)).Status.ShouldBe(HttpStatusCode.Forbidden);
        (await team.WithdrawAsync(approved.Id, WithdrawalReason.Mistake, client: stranger.EditorClient)).ErrorCode.ShouldBe("case.not_found");
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private Task<ReviewTeam> TeamAsync()
        => ReviewTeam.CreateAsync(database, api, Permission.PublishReleases, Permission.WithdrawPublications);
}
