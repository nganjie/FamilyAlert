using System.Net;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

public sealed class ReviewTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    [Fact]
    public async Task Approve_LocksTheSheetAndSaysWhoDecided()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();
        (pending.CanDecide, pending.HasApprover).ShouldBe((false, true));
        var seen = await ReviewTeam.GetAsync(team.FirstClient, pending.Id);
        (seen.CanDecide, seen.Person.InternalNotes).ShouldBe((true, "Note fictive"));

        var approved = ReviewTeam.Read<CaseDetailDto>(await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id));

        (approved.Status, approved.CanDecide).ShouldBe((ReleaseStatus.Approved, false));
        var decision = approved.Versions[0].Decision.ShouldNotBeNull();
        (decision.DecidedBy, decision.Reason, decision.IsSelfApproved).ShouldBe(("Personne fictive", null, false));
        (approved.Versions[0].Content, approved.Versions[0].Fingerprint).ShouldBe((pending.Versions[0].Content, pending.Versions[0].Fingerprint));

        var save = await team.SaveAsync(approved, 41);
        (save.Status, save.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case.locked"));
        var submit = await AccountApi.SendAsync(
            team.EditorClient, HttpMethod.Post, $"/api/cases/{pending.Id}/submit", new SubmitCaseRequest(approved.Version));
        submit.ErrorCode.ShouldBe("case.locked");
    }

    [Fact]
    public async Task Recall_CancelsAnApprovalAndKeepsItInTheHistory()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();
        await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id);

        var recalled = ReviewTeam.Read<CaseDetailDto>(await team.RecallAsync(pending.Id));

        (recalled.Status, recalled.Versions[0].Status).ShouldBe((ReleaseStatus.Draft, ReleaseStatus.Recalled));
        recalled.Versions[0].Decision.ShouldNotBeNull();
        recalled.Versions[0].EndedAt.ShouldNotBeNull();
        (await team.SaveAsync(recalled, 41)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Return_AllowsACorrectionInANewVersion()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();

        var returned = ReviewTeam.Read<CaseDetailDto>(
            await ReviewTeam.ReturnAsync(team.FirstClient, pending.Id, CorrectionReason.Wording, "  Phrase trop longue "));

        returned.Status.ShouldBe(ReleaseStatus.NeedsCorrection);
        (returned.Versions[0].Decision!.Reason, returned.Versions[0].Decision!.Comment).ShouldBe((CorrectionReason.Wording, "Phrase trop longue"));
        (await team.RecallAsync(pending.Id)).ErrorCode.ShouldBe("case.not_pending");

        var saved = ReviewTeam.Read<CaseDetailDto>(await team.SaveAsync(returned, 41));
        saved.Status.ShouldBe(ReleaseStatus.NeedsCorrection);
        var again = await team.SubmitAsync(saved);
        again.Versions.Select(v => (v.Number, v.Status)).ShouldBe([(2, ReleaseStatus.PendingApproval), (1, ReleaseStatus.NeedsCorrection)]);

        // L'ancienne version ne peut plus être décidée à la place de la nouvelle.
        (await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id, number: 1)).ErrorCode.ShouldBe("case.already_decided");
        (await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id, number: 2)).Status.ShouldBe(HttpStatusCode.OK);

        var changes = (await api.ReadLogAsync(await ReleaseIdAsync(team, pending.Id)))[^1].Changes;
        changes.ShouldContain(new AuditChange("correction_reason", false, null, "Wording"));
        changes.ShouldContain(new AuditChange("correction_comment", true));
    }

    [Fact]
    public async Task Return_ForAnotherReason_RequiresAComment()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();

        var refused = await ReviewTeam.ReturnAsync(team.FirstClient, pending.Id, CorrectionReason.Other, "  ");

        (refused.Status, refused.ErrorCode).ShouldBe((HttpStatusCode.UnprocessableEntity, "case.comment_required"));
        (await ReviewTeam.GetAsync(team.FirstClient, pending.Id)).Status.ShouldBe(ReleaseStatus.PendingApproval);
    }

    [Fact]
    public async Task Return_HidesTheCommentFromSomeoneWhoOnlyReads()
    {
        var team = await TeamAsync();
        await using var context = database.CreateContext(team.Hospital.Id, api.Factory.Clock);
        var reading = new Role { Name = "Simple lecture", Permissions = Permissions.Normalize([Permission.ReadCases]) };
        context.Add(reading);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var reader = await api.SignedInAsync(await api.AddMemberAsync(team.Hospital.Id, reading.Id));
        var pending = await team.SubmitNewAsync();
        await ReviewTeam.ReturnAsync(team.FirstClient, pending.Id, CorrectionReason.Wording, "Remarque interne");

        var decision = (await ReviewTeam.GetAsync(reader, pending.Id)).Versions[0].Decision!;
        (decision.Reason, decision.Comment).ShouldBe((CorrectionReason.Wording, null));
        (await ReviewTeam.GetAsync(team.EditorClient, pending.Id)).Versions[0].Decision!.Comment.ShouldBe("Remarque interne");
    }

    [Fact]
    public async Task FirstDecisionWins_EvenAtTheSameTime()
    {
        var team = await TeamAsync();
        for (var i = 0; i < 4; i++)
        {
            var pending = await team.SubmitNewAsync();

            var replies = await Task.WhenAll(
                ReviewTeam.ApproveAsync(team.FirstClient, pending.Id),
                ReviewTeam.ReturnAsync(team.SecondClient, pending.Id, CorrectionReason.Wording));

            replies.Count(r => r.Status == HttpStatusCode.OK).ShouldBe(1);
            var late = replies.Single(r => r.Status != HttpStatusCode.OK);
            (late.Status, late.ErrorCode).ShouldBe((HttpStatusCode.Conflict, "case.already_decided"));
        }
    }

    [Fact]
    public async Task SameDecisionSentTwice_HasNoSecondEffect()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();
        var first = ReviewTeam.Read<CaseDetailDto>(await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id));

        var again = ReviewTeam.Read<CaseDetailDto>(await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id));

        again.Versions[0].Decision.ShouldBe(first.Versions[0].Decision);
        (await ReviewTeam.ApproveAsync(team.SecondClient, pending.Id)).ErrorCode.ShouldBe("case.already_decided");
        (await ReviewTeam.ReturnAsync(team.FirstClient, pending.Id, CorrectionReason.Wording)).ErrorCode.ShouldBe("case.already_decided");
    }

    [Fact]
    public async Task OwnRelease_IsDecidedOnlyIfTheEstablishmentAllowsIt()
    {
        var team = await TeamAsync(Permission.ApproveReleases);
        var pending = await team.SubmitNewAsync();
        pending.CanDecide.ShouldBeFalse();
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToApprove.Total.ShouldBe(0);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).ToApprove.Total.ShouldBe(1);
        foreach (var refused in new[]
        {
            await ReviewTeam.ApproveAsync(team.EditorClient, pending.Id),
            await ReviewTeam.ReturnAsync(team.EditorClient, pending.Id, CorrectionReason.Wording),
        })
        {
            (refused.Status, refused.ErrorCode).ShouldBe((HttpStatusCode.UnprocessableEntity, "case.own_release"));
        }

        await team.ChangeAsync(database, e => e.AllowsSelfApproval = true);

        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToApprove.Total.ShouldBe(1);
        var approved = ReviewTeam.Read<CaseDetailDto>(await ReviewTeam.ApproveAsync(team.EditorClient, pending.Id));
        approved.Versions[0].Decision!.IsSelfApproved.ShouldBeTrue();
    }

    [Fact]
    public async Task HasApprover_IsFalseWhenNobodyElseCanDecide()
    {
        var team = await TeamAsync(Permission.ApproveReleases);
        foreach (var member in new[] { team.First, team.Second })
        {
            var reply = await AccountApi.SendAsync(
                await api.SignedInAsync(team.Hospital.Admin), HttpMethod.Put, $"/api/admin/users/{member.Id}/disabled", new SetUserDisabledRequest(true));
            reply.Status.ShouldBe(HttpStatusCode.OK);
        }

        var pending = await team.SubmitNewAsync();
        pending.HasApprover.ShouldBeFalse();

        await team.ChangeAsync(database, e => e.AllowsSelfApproval = true);
        var seen = await ReviewTeam.GetAsync(team.EditorClient, pending.Id);
        (seen.HasApprover, seen.CanDecide).ShouldBe((true, true));
    }

    [Fact]
    public async Task ToDo_ShowsWhatEachPersonCanDo_OldestFirst()
    {
        var team = await TeamAsync();
        var first = await team.SubmitNewAsync();
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await team.SubmitNewAsync();

        var approver = await ReviewTeam.GetToDoAsync(team.FirstClient);
        approver.ToApprove.Cases.Select(c => c.Id).ShouldBe([first.Id, second.Id]);
        approver.ToCorrect.Total.ShouldBe(0);

        await ReviewTeam.ReturnAsync(team.FirstClient, first.Id, CorrectionReason.MissingInformation);
        var editor = await ReviewTeam.GetToDoAsync(team.EditorClient);
        (editor.ToApprove.Total, editor.ToCorrect.Total).ShouldBe((0, 1));
        editor.ToCorrect.Cases[0].Id.ShouldBe(first.Id);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).ToApprove.Total.ShouldBe(1);
    }

    [Fact]
    public async Task OthersCannotDecide()
    {
        var team = await TeamAsync();
        var stranger = await TeamAsync();
        var pending = await team.SubmitNewAsync();

        (await ReviewTeam.ApproveAsync(team.EditorClient, pending.Id)).Status.ShouldBe(HttpStatusCode.Forbidden);
        (await ReviewTeam.ReturnAsync(team.EditorClient, pending.Id, CorrectionReason.Wording)).Status.ShouldBe(HttpStatusCode.Forbidden);
        (await ReviewTeam.ApproveAsync(stranger.FirstClient, pending.Id)).ErrorCode.ShouldBe("case.not_found");
        (await ReviewTeam.GetToDoAsync(stranger.FirstClient)).ToApprove.Total.ShouldBe(0);
        (await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id, number: 9)).ErrorCode.ShouldBe("case.not_found");
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private Task<ReviewTeam> TeamAsync(params Permission[] editorPermissions) => ReviewTeam.CreateAsync(database, api, editorPermissions);

    private Task<Guid> ReleaseIdAsync(ReviewTeam team, Guid caseId) => api.ReadAsync(
        c => Task.FromResult(c.Set<ReleaseVersion>().Single(v => v.CaseId == caseId && v.Number == 1).Id), team.Hospital.Id);
}
