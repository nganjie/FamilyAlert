using System.Net;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using static FamilyAlert.Tests.Fixtures.AccountApi;

namespace FamilyAlert.Tests.Controllers;

public sealed class JournalTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_TellsWhoDidWhatWithoutPatientData()
    {
        var team = await ReviewTeam.CreateAsync(database, api, Permission.PublishReleases);
        var online = await team.PublishNewAsync();

        var reply = await SearchAsync(team, string.Empty);
        var entries = ReviewTeam.Read<JournalPageDto>(reply).Entries;

        var published = entries.First(e => e.EntityType == "release_version" && e.Changes.Any(c => c.NewValue == "Published"));
        (published.ActorId, published.Actor, published.CaseId, published.Reference)
            .ShouldBe((team.Editor.Id, "Personne fictive", online.Id, online.Reference));
        var body = reply.Body.ToString();
        foreach (var secret in new[] { "robe bleue", "Note fictive", "fingerprint", "_id\"", online.Versions[0].Fingerprint, team.Editor.Email })
        {
            // Les champs « actor_id » et « case_id » de la ligne sont permis ; ceux d'un changement ne le sont pas.
            (secret == "_id\"" ? string.Concat(entries.SelectMany(e => e.Changes).Select(c => $"{c.Field}\"")) : body).ShouldNotContain(secret);
        }
    }

    [Theory]
    [InlineData("releases", "release_version")]
    [InlineData("cases", "case")]
    [InlineData("access", "account")]
    [InlineData("rights", "user,role,user_role,account")]
    [InlineData("settings", "case_type,establishment")]
    public async Task Search_ByTopic_KeepsOnlyIt(string topic, string expected)
    {
        var team = await ReviewTeam.CreateAsync(database, api, Permission.PublishReleases);
        await team.PublishNewAsync();
        await SendAsync(api.Anonymous(), HttpMethod.Post, "/api/auth/login", new LoginRequest(team.Editor.Email, "mauvais mot de passe"));

        var entries = (await ReadAsync(team, $"?topic={topic}")).Entries;

        entries.ShouldNotBeEmpty();
        entries.Select(e => e.EntityType).Distinct().ShouldBeSubsetOf(expected.Split(','));
        entries.All(e => (e.Action == "sign_in_failed") == (topic == "access")).ShouldBeTrue();
    }

    [Fact]
    public async Task Search_CallerContacts_ShowsWhoLooked()
    {
        var team = await ReviewTeam.CreateAsync(database, api, Permission.PublishReleases, Permission.RecordFeedback, Permission.ViewCallerContacts);
        var online = await team.PublishNewAsync();
        var feedback = ReviewTeam.Read<FeedbackDto>(await team.RecordAsync(
            online.Id, new RecordFeedbackRequest(FeedbackChannel.Call, "Appel fictif", FollowUp.CallBack, CallerPhone: "+237600000009")));
        (await SendAsync(team.EditorClient, HttpMethod.Post, $"/api/feedbacks/{feedback.Id}/contact")).Status.ShouldBe(HttpStatusCode.OK);

        var entry = (await ReadAsync(team, "?topic=caller_contacts")).Entries.ShouldHaveSingleItem();
        (entry.Action, entry.ActorId, entry.Reference).ShouldBe(("contact_viewed", team.Editor.Id, online.Reference));
        (await ReadAsync(team, "?topic=feedback")).Entries.ShouldHaveSingleItem().Action.ShouldBe("created");
    }

    [Fact]
    public async Task Search_NextPage_NeitherSkipsNorRepeats()
    {
        var team = await ReviewTeam.CreateAsync(database, api, Permission.PublishReleases);
        for (var i = 0; i < 5; i++)
        {
            await team.PublishNewAsync();
        }

        // L'horloge des tests est arrêtée : beaucoup de lignes ont la même date, seul leur identifiant les départage.
        var admin = await api.SignedInAsync(team.Hospital.Admin);
        var stored = await api.ReadAsync(
            c => c.Set<AuditLogEntry>().CountAsync(e => JournalExtensions.Shown.Contains(e.EntityType), Ct), team.Hospital.Id);
        var page = ReviewTeam.Read<JournalPageDto>(await SendAsync(admin, HttpMethod.Get, "/api/admin/journal"));
        page.HasMore.ShouldBeTrue();
        api.Factory.Clock.Advance(TimeSpan.FromSeconds(1));
        await team.SubmitNewAsync();
        var all = page.Entries.ToList();
        while (page.HasMore)
        {
            page = ReviewTeam.Read<JournalPageDto>(await SendAsync(admin, HttpMethod.Get, $"/api/admin/journal?before={all[^1].Id}"));
            all.AddRange(page.Entries);
        }

        all.Select(e => e.Id).ShouldBeUnique();
        all.Count.ShouldBe(stored);
    }

    [Fact]
    public async Task Search_ByPersonAndDate_UsesCameroonDays()
    {
        var team = await ReviewTeam.CreateAsync(database, api, Permission.PublishReleases);
        await team.PublishNewAsync();
        var today = DateOnly.FromDateTime(api.Factory.Clock.GetUtcNow().UtcDateTime.AddHours(1));

        var byApprover = (await ReadAsync(team, $"?actor={team.First.Id}")).Entries;
        byApprover.ShouldNotBeEmpty();
        byApprover.ShouldAllBe(e => e.ActorId == team.First.Id);
        (await ReadAsync(team, $"?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}")).Entries.ShouldNotBeEmpty();
        (await ReadAsync(team, $"?to={today.AddDays(-1):yyyy-MM-dd}")).Entries.ShouldBeEmpty();
        (await ReadAsync(team, $"?from={today.AddDays(1):yyyy-MM-dd}")).Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task Search_NeverShowsAnotherEstablishment()
    {
        var team = await ReviewTeam.CreateAsync(database, api, Permission.PublishReleases);
        await team.PublishNewAsync();
        var foreign = (await ReadAsync(team, "?topic=releases")).Entries[0];
        var other = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(other.Admin);

        foreach (var query in new[] { "?topic=releases", $"?actor={team.Editor.Id}", $"?before={foreign.Id}" })
        {
            ReviewTeam.Read<JournalPageDto>(await SendAsync(admin, HttpMethod.Get, "/api/admin/journal" + query)).Entries.ShouldBeEmpty();
        }
    }

    /// <summary>Une nouvelle entité journalisée doit être rangée, sinon ses actions resteraient invisibles.</summary>
    [Fact]
    public async Task EveryAuditedEntity_IsShownOrDeclaredTechnical()
    {
        await using var context = database.CreateContext(establishmentId: null);
        context.Model.GetEntityTypes()
            .Where(t => typeof(AuditableEntity).IsAssignableFrom(t.ClrType) && t.ClrType.Assembly == typeof(AuditLogEntry).Assembly && t.IsAudited())
            .Select(t => t.ClrType.Name)
            .ShouldBe(JournalExtensions.Shown.Concat(JournalExtensions.Technical), ignoreOrder: true);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private async Task<ApiReply> SearchAsync(ReviewTeam team, string query)
        => await SendAsync(await api.SignedInAsync(team.Hospital.Admin), HttpMethod.Get, "/api/admin/journal" + query);

    private async Task<JournalPageDto> ReadAsync(ReviewTeam team, string query)
        => ReviewTeam.Read<JournalPageDto>(await SearchAsync(team, query));
}
