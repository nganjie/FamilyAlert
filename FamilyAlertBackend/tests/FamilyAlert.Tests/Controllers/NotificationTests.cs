using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class NotificationTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Submitted_WarnsEveryApproverWithoutAnyPersonalData()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();

        await team.SendNotificationsAsync();
        await team.SendNotificationsAsync();

        foreach (var member in new[] { team.First, team.Second })
        {
            var message = Emails(member).ShouldHaveSingleItem();
            message.Subject.ShouldBe($"Avis à valider — {pending.Reference}");
            message.Body.ShouldContain("Type de cas : Patient non identifié");
            message.Body.ShouldContain($"https://site.test/espace/dossiers/{pending.Id}/valider");
            foreach (var secret in new[] { "40", "robe", "femme", "Femme", "Note" })
            {
                message.Body.Replace(pending.Id.ToString(), string.Empty, StringComparison.Ordinal).ShouldNotContain(secret);
            }
        }

        Emails(team.Editor).ShouldBeEmpty();
        Emails(team.Hospital.Admin).ShouldBeEmpty();
    }

    [Fact]
    public async Task Author_IsNotAskedToApproveTheirOwnRelease()
    {
        var team = await TeamAsync(Permission.ApproveReleases);
        await team.ChangeAsync(database, e => e.AllowsSelfApproval = true);
        await team.SubmitNewAsync();

        await team.SendNotificationsAsync();

        Emails(team.Editor).ShouldBeEmpty();
        Emails(team.First).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Reminder_IsSentOnceIfNothingIsDecided()
    {
        var team = await TeamAsync();
        await team.SubmitNewAsync();
        await team.SendNotificationsAsync();
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(119));
        await team.SendNotificationsAsync();
        Emails(team.First).Count.ShouldBe(1);

        api.Factory.Clock.Advance(TimeSpan.FromMinutes(2));
        await team.SendNotificationsAsync();
        api.Factory.Clock.Advance(TimeSpan.FromHours(5));
        await team.SendNotificationsAsync();

        Emails(team.First).Count.ShouldBe(2);
        Emails(team.First)[1].Subject.ShouldStartWith("Rappel : avis à valider");
    }

    [Fact]
    public async Task DecidedOrRecalledRelease_IsNoLongerAnnounced()
    {
        var team = await TeamAsync();
        var approved = await team.SubmitNewAsync();
        await ReviewTeam.ApproveAsync(team.FirstClient, approved.Id);
        var recalled = await team.SubmitNewAsync();
        await team.RecallAsync(recalled.Id);

        api.Factory.Clock.Advance(TimeSpan.FromHours(3));
        await team.SendNotificationsAsync();

        Emails(team.First).ShouldBeEmpty();
        Emails(team.Second).ShouldBeEmpty();
        Emails(team.Editor).ShouldHaveSingleItem().Subject.ShouldBe($"Avis approuvé — {approved.Reference}");
    }

    [Fact]
    public async Task Approved_WarnsTheAuthorAndEveryPublisherOnce()
    {
        var team = await TeamAsync(Permission.PublishReleases);
        var publisher = await AddPublisherAsync(team);
        var pending = await team.SubmitNewAsync();
        await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id);

        await team.SendNotificationsAsync();

        Emails(team.Editor).ShouldHaveSingleItem();
        Emails(publisher).ShouldHaveSingleItem();
        Emails(team.First).ShouldBeEmpty();
    }

    [Fact]
    public async Task Returned_GivesTheReasonButNotTheComment()
    {
        var team = await TeamAsync();
        var pending = await team.SubmitNewAsync();
        await ReviewTeam.ReturnAsync(team.FirstClient, pending.Id, CorrectionReason.DataToRemove, "Retirer le prénom Awa");

        await team.SendNotificationsAsync();

        var message = Emails(team.Editor).ShouldHaveSingleItem();
        message.Subject.ShouldBe($"Avis à corriger — {pending.Reference}");
        message.Body.ShouldContain("Motif : donnée à retirer");
        message.Body.ShouldNotContain("Awa");
    }

    [Fact]
    public async Task BrokenEmail_IsRetriedThenAbandoned()
    {
        var team = await TeamAsync();
        api.Emails.IsBroken = true;
        var pending = await team.SubmitNewAsync();
        await team.SendNotificationsAsync();

        api.Emails.IsBroken = false;
        await team.SendNotificationsAsync();
        Emails(team.First).ShouldBeEmpty();
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await team.SendNotificationsAsync();
        Emails(team.First).ShouldHaveSingleItem();

        api.Emails.IsBroken = true;
        await ReviewTeam.ApproveAsync(team.FirstClient, pending.Id);
        for (var i = 0; i < 7; i++)
        {
            await team.SendNotificationsAsync();
            api.Factory.Clock.Advance(TimeSpan.FromHours(1));
        }

        var last = await api.ReadAsync(
            c => c.Set<Notification>().SingleAsync(n => n.CaseId == pending.Id && n.Subject == NotificationSubject.ReleaseApproved, Ct),
            team.Hospital.Id);
        (last.State, last.Attempts).ShouldBe((NotificationState.Failed, 5));
    }

    [Fact]
    public async Task DisabledMemberAndSuspendedEstablishment_ReceiveNothing()
    {
        var team = await TeamAsync();
        await team.SubmitNewAsync();
        await AccountApi.SendAsync(
            await api.SignedInAsync(team.Hospital.Admin), HttpMethod.Put, $"/api/admin/users/{team.First.Id}/disabled", new SetUserDisabledRequest(true));
        await team.SendNotificationsAsync();
        Emails(team.First).ShouldBeEmpty();
        Emails(team.Second).ShouldHaveSingleItem();

        await team.ChangeAsync(database, e => e.Status = EstablishmentStatus.Suspended);
        api.Factory.Clock.Advance(TimeSpan.FromHours(3));
        await team.SendNotificationsAsync();
        Emails(team.Second).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Notifications_AreNotInTheLog()
    {
        var team = await TeamAsync();
        await team.SubmitNewAsync();
        await team.SendNotificationsAsync();

        (await api.ReadAsync(c => c.Set<AuditLogEntry>().AnyAsync(e => e.EntityType == nameof(Notification), Ct), team.Hospital.Id)).ShouldBeFalse();
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private IReadOnlyList<EmailMessage> Emails(TestMember member) => api.Emails.To(member.Email);

    private Task<ReviewTeam> TeamAsync(params Permission[] editorPermissions) => ReviewTeam.CreateAsync(database, api, editorPermissions);

    private async Task<TestMember> AddPublisherAsync(ReviewTeam team)
    {
        await using var context = database.CreateContext(team.Hospital.Id, api.Factory.Clock);
        var role = new Role { Name = "Mise en ligne", Permissions = Permissions.Normalize([Permission.PublishReleases]) };
        context.Add(role);
        await context.SaveChangesAsync(Ct);
        return await api.AddMemberAsync(team.Hospital.Id, role.Id);
    }
}
