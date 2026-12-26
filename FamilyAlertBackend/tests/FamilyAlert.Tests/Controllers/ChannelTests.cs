using System.Net;
using System.Text;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class ChannelTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private const string Contacts = "/api/admin/media-contacts";

    private static readonly Permission[] Publishing =
        [Permission.PublishReleases, Permission.WithdrawPublications, Permission.CloseCases];

    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Contacts des médias

    [Fact]
    public async Task Contacts_AdministratorAddsChangesAndRemoves()
    {
        var admin = await api.SignedInAsync((await api.AddHospitalAsync()).Admin);
        await OkAsync(admin, HttpMethod.Post, Contacts, new SaveMediaContactRequest(" Radio fictive ", " Redaction@Radio.Test "));

        var contact = (await SettingsAsync(admin)).Contacts.ShouldHaveSingleItem();
        contact.Name.ShouldBe("Radio fictive");
        contact.Email.ShouldBe("redaction@radio.test");

        await OkAsync(admin, HttpMethod.Put, $"{Contacts}/{contact.Id}", new SaveMediaContactRequest("Radio", contact.Email, contact.Version));
        (await SendAsync(admin, HttpMethod.Put, $"{Contacts}/{contact.Id}", new SaveMediaContactRequest("Autre", contact.Email, contact.Version)))
            .ShouldFail(HttpStatusCode.Conflict, CommonErrorCodes.ConcurrentUpdate);

        await OkAsync(admin, HttpMethod.Put, $"{Contacts}/message", new SaveMediaMessageRequest("Merci à vous."));
        await OkAsync(admin, HttpMethod.Delete, $"{Contacts}/{contact.Id}");
        var settings = await SettingsAsync(admin);
        settings.Contacts.ShouldBeEmpty();
        settings.Message.ShouldBe("Merci à vous.");
        (await SendAsync(admin, HttpMethod.Delete, $"{Contacts}/{contact.Id}")).ShouldFail(HttpStatusCode.NotFound, MediaContactErrorCodes.NotFound);
    }

    [Fact]
    public async Task Contacts_SameAddressOrTooMany_AreRefused()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        await OkAsync(admin, HttpMethod.Post, Contacts, new SaveMediaContactRequest("Radio", "a@media.test"));
        (await SendAsync(admin, HttpMethod.Post, Contacts, new SaveMediaContactRequest("Autre", "A@media.test")))
            .ShouldFail(HttpStatusCode.Conflict, MediaContactErrorCodes.EmailTaken);

        await using var context = database.CreateContext(hospital.Id, api.Factory.Clock);
        context.AddRange(Enumerable.Range(1, ChannelLimits.MediaContacts - 1)
            .Select(i => new MediaContact { Name = $"Média {i}", Email = $"m{i}@media.test" }));
        await context.SaveChangesAsync(Ct);
        (await SendAsync(admin, HttpMethod.Post, Contacts, new SaveMediaContactRequest("De trop", "z@media.test")))
            .ShouldFail(HttpStatusCode.UnprocessableEntity, MediaContactErrorCodes.TooMany);
    }

    [Fact]
    public async Task Contacts_OfAnotherEstablishment_AreInvisible()
    {
        var team = await TeamAsync("a@media.test");
        var foreign = await api.SignedInAsync((await api.AddHospitalAsync()).Admin);
        var contact = (await SettingsAsync(await AdminAsync(team))).Contacts.Single();

        (await SettingsAsync(foreign)).Contacts.ShouldBeEmpty();
        (await SendAsync(foreign, HttpMethod.Delete, $"{Contacts}/{contact.Id}")).ShouldFail(HttpStatusCode.NotFound, MediaContactErrorCodes.NotFound);

        var other = await TeamAsync();
        var published = await other.PublishNewAsync();
        (await SendAsync(other.EditorClient, HttpMethod.Post, $"{Route(published.Id)}/media", new SendToMediaRequest([contact.Id])))
            .ShouldFail(HttpStatusCode.NotFound, MediaContactErrorCodes.NotFound);
    }

    // ---- Affiche et confirmation

    [Fact]
    public async Task Poster_OnlyForReleaseOnline()
    {
        var team = await TeamAsync();
        var approved = await team.ApproveNewAsync();
        var path = $"/api/cases/{approved.Id}/poster";
        (await SendAsync(team.EditorClient, HttpMethod.Get, path)).ShouldFail(HttpStatusCode.Conflict, CaseErrorCodes.NotOnline);

        await team.PublishAsync(approved.Id);
        var response = await team.FirstClient.GetAsync(new Uri(path, UriKind.Relative), Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        response.Content.Headers.ContentDisposition!.FileName.ShouldBe($"avis-{approved.Reference}.pdf");
        Encoding.ASCII.GetString(await response.Content.ReadAsByteArrayAsync(Ct), 0, 5).ShouldBe("%PDF-");

        await team.ChangeStageAsync(approved.Id, "suspend", new SuspendCaseRequest("Pause"));
        (await SendAsync(team.EditorClient, HttpMethod.Get, path)).ShouldFail(HttpStatusCode.Conflict, CaseErrorCodes.NotOnline);
        var foreign = await TeamAsync();
        (await SendAsync(foreign.EditorClient, HttpMethod.Get, path)).ShouldFail(HttpStatusCode.NotFound, CaseErrorCodes.NotFound);
    }

    [Fact]
    public async Task Confirm_Twice_IsRecordedOnce()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        await ConfirmAsync(team, published.Id, Channel.Poster);
        await ConfirmAsync(team, published.Id, Channel.Poster);
        var channels = Read(await ConfirmAsync(team, published.Id, Channel.Whatsapp));

        channels.Publications.Count.ShouldBe(2);
        channels.Publications.ShouldAllBe(p => p.State == DeliveryState.Done && !p.IsToRemove && p.By != null);
        (await ConfirmAsync(team, published.Id, Channel.Media)).ShouldFail(HttpStatusCode.UnprocessableEntity, CommonErrorCodes.InvalidRequest);
    }

    [Fact]
    public async Task Confirm_Simultaneously_IsRecordedOnce()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        var replies = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => ConfirmAsync(team, published.Id, Channel.Poster)));

        replies.ShouldAllBe(r => r.Status == HttpStatusCode.OK);
        (await ChannelsAsync(team, published.Id)).Publications.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Actions_WithoutPublishPermission_Return403()
    {
        var team = await TeamAsync("a@media.test");
        var id = (await team.PublishNewAsync()).Id;
        foreach (var (path, body) in new (string, object?)[]
                 {
                     (string.Empty, new ConfirmChannelRequest(Channel.Poster)), ("/media", new SendToMediaRequest([Guid.NewGuid()])),
                     ("/media-stop", null), ($"/{Guid.NewGuid()}/retry", null), ($"/{Guid.NewGuid()}/remove", null),
                 })
        {
            (await SendAsync(team.FirstClient, HttpMethod.Post, Route(id) + path, body)).Status.ShouldBe(HttpStatusCode.Forbidden);
        }

        Read(await SendAsync(team.FirstClient, HttpMethod.Get, Route(id))).Media.ShouldBeEmpty();
    }

    [Fact]
    public async Task Channels_OfAnotherEstablishment_AreNotFound()
    {
        var team = await TeamAsync();
        var published = await team.PublishNewAsync();
        var publication = Read(await ConfirmAsync(team, published.Id, Channel.Poster)).Publications.Single();
        await team.WithdrawAsync(published.Id, WithdrawalReason.Mistake);
        var foreign = (await TeamAsync()).EditorClient;

        (await SendAsync(foreign, HttpMethod.Get, Route(published.Id))).ShouldFail(HttpStatusCode.NotFound, CaseErrorCodes.NotFound);
        (await SendAsync(foreign, HttpMethod.Post, $"{Route(published.Id)}/{publication.Id}/remove"))
            .ShouldFail(HttpStatusCode.NotFound, PublicationErrorCodes.NotFound);
    }

    // ---- Médias

    [Fact]
    public async Task Publish_WithMedia_SendsOneEmailToEach()
    {
        var team = await TeamAsync("a@media.test", "b@media.test");
        var approved = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, approved.Id);
        await team.SendToMediaAsync();
        await team.SendToMediaAsync();

        var channels = await ChannelsAsync(team, approved.Id);
        channels.Publications.Count.ShouldBe(2);
        channels.Publications.ShouldAllBe(p => p.State == DeliveryState.Done && p.VersionNumber == 1);
        channels.Media.ShouldAllBe(m => m.IsServed);

        var content = approved.Versions[0].Content;
        var code = (await ReviewTeam.GetAsync(team.EditorClient, approved.Id)).PublicCode;
        var message = api.Factory.Emails.To("a@media.test").ShouldHaveSingleItem();
        api.Factory.Emails.To("b@media.test").ShouldHaveSingleItem();
        message.Subject.ShouldContain(approved.Reference);
        message.Body.ShouldContain(content.Title);
        message.Body.ShouldContain(content.Body);
        message.Body.ShouldContain($"https://site.test/avis/{code}");
        message.Body.ShouldNotContain("remplace");
        message.Body.ShouldNotContain("b@media.test");
        message.Body.ShouldNotContain("Note fictive");
        message.FromName.ShouldBe(content.EstablishmentName);
        message.ReplyTo.ShouldBe(await EstablishmentEmailAsync(team));
        message.Attachment!.FileName.ShouldBe($"avis-{approved.Reference}.pdf");
        Encoding.ASCII.GetString(message.Attachment.Content, 0, 5).ShouldBe("%PDF-");
    }

    [Fact]
    public async Task Publish_WithoutMediaChoice_SendsNothing()
    {
        var team = await TeamAsync("a@media.test");
        var published = await team.PublishNewAsync();
        await team.SendToMediaAsync();

        var channels = await ChannelsAsync(team, published.Id);
        channels.Publications.ShouldBeEmpty();
        channels.Media.ShouldHaveSingleItem().IsServed.ShouldBeFalse();
        api.Factory.Emails.To("a@media.test").ShouldBeEmpty();
    }

    [Fact]
    public async Task SendToMedia_ChosenOnly_AndNeverTwice()
    {
        var team = await TeamAsync("a@media.test", "b@media.test");
        await OkAsync(await AdminAsync(team), HttpMethod.Put, $"{Contacts}/message", new SaveMediaMessageRequest("Bonjour à la rédaction."));
        var published = await team.PublishNewAsync();
        var chosen = (await ChannelsAsync(team, published.Id)).Media.Single(m => m.Name == "a@media.test");
        await SendToAsync(team, published.Id, chosen.Id);
        await team.SendToMediaAsync();
        await SendToAsync(team, published.Id, chosen.Id);
        await team.SendToMediaAsync();

        api.Factory.Emails.To("a@media.test").ShouldHaveSingleItem().Body.ShouldContain("Bonjour à la rédaction.");
        api.Factory.Emails.To("b@media.test").ShouldBeEmpty();

        var both = (await ChannelsAsync(team, published.Id)).Media.Select(m => m.Id).ToList();
        await OkAsync(team.EditorClient, HttpMethod.Post, $"{Route(published.Id)}/media", new SendToMediaRequest(both));
        await team.SendToMediaAsync();
        api.Factory.Emails.To("a@media.test").ShouldHaveSingleItem();
        api.Factory.Emails.To("b@media.test").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SendToMedia_WithdrawnBeforeSending_IsCancelled()
    {
        var team = await TeamAsync("a@media.test");
        var approved = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, approved.Id);
        await team.WithdrawAsync(approved.Id, WithdrawalReason.Mistake);
        await team.SendToMediaAsync();

        api.Factory.Emails.To("a@media.test").ShouldBeEmpty();
        var publication = (await ChannelsAsync(team, approved.Id)).Publications.ShouldHaveSingleItem();
        publication.State.ShouldBe(DeliveryState.Cancelled);
        publication.IsToRemove.ShouldBeFalse();
    }

    [Fact]
    public async Task SendToMedia_EstablishmentSuspended_IsCancelled()
    {
        var team = await TeamAsync("a@media.test");
        await PublishWithMediaAsync(team, (await team.ApproveNewAsync()).Id);
        await team.ChangeAsync(database, e => e.Status = EstablishmentStatus.Suspended);
        await team.SendToMediaAsync();

        api.Factory.Emails.To("a@media.test").ShouldBeEmpty();
    }

    [Fact]
    public async Task SendToMedia_BrokenAddress_FailsAloneThenCanBeRetried()
    {
        var team = await TeamAsync("a@media.test", "b@media.test");
        api.Factory.Emails.BrokenAddress = "a@media.test";
        var approved = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, approved.Id);
        for (var i = 0; i < 6; i++)
        {
            await team.SendToMediaAsync();
            api.Factory.Clock.Advance(TimeSpan.FromMinutes(61));
        }

        await team.SignInAgainAsync();
        api.Factory.Emails.To("b@media.test").ShouldHaveSingleItem();
        var failed = (await ChannelsAsync(team, approved.Id)).Publications.Single(p => p.State == DeliveryState.Failed);
        failed.MediaName.ShouldBe("a@media.test");
        failed.IsFailed.ShouldBeTrue();
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToCheck.Total.ShouldBe(1);
        (await ReviewTeam.GetToDoAsync(team.FirstClient)).ToCheck.Total.ShouldBe(0);

        api.Factory.Emails.BrokenAddress = null;
        await PostAsync(team, approved.Id, $"/{failed.Id}/retry");
        await PostAsync(team, approved.Id, $"/{failed.Id}/retry");
        await team.SendToMediaAsync();
        api.Factory.Emails.To("a@media.test").ShouldHaveSingleItem();
        (await SendAsync(team.EditorClient, HttpMethod.Post, $"{Route(approved.Id)}/{failed.Id}/retry"))
            .ShouldFail(HttpStatusCode.Conflict, PublicationErrorCodes.NotFailed);
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToCheck.Total.ShouldBe(0);
    }

    // ---- Retraits

    [Fact]
    public async Task Withdraw_ListsWhatRemains_UntilDone()
    {
        var team = await TeamAsync("a@media.test");
        var approved = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, approved.Id);
        await team.SendToMediaAsync();
        var poster = Read(await ConfirmAsync(team, approved.Id, Channel.Poster)).Publications.Single(p => p.Channel == Channel.Poster);
        (await SendAsync(team.EditorClient, HttpMethod.Post, $"{Route(approved.Id)}/{poster.Id}/remove"))
            .ShouldFail(HttpStatusCode.Conflict, PublicationErrorCodes.NotRemovable);
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToCheck.Total.ShouldBe(0);

        await team.ChangeStageAsync(approved.Id, "close", new CloseCaseRequest(ClosureReason.Other, "Fin"));
        (await ChannelsAsync(team, approved.Id)).Publications.Count(p => p.IsToRemove).ShouldBe(2);
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToCheck.Total.ShouldBe(1);

        await PostAsync(team, approved.Id, $"/{poster.Id}/remove");
        await PostAsync(team, approved.Id, "/media-stop");
        await PostAsync(team, approved.Id, "/media-stop");
        await team.SendToMediaAsync();

        (await ChannelsAsync(team, approved.Id)).Publications.ShouldAllBe(p => !p.IsToRemove && p.Removal == DeliveryState.Done && p.RemovedAt != null);
        (await ReviewTeam.GetToDoAsync(team.EditorClient)).ToCheck.Total.ShouldBe(0);
        var messages = api.Factory.Emails.To("a@media.test");
        messages.Count.ShouldBe(2);
        messages[1].Body.ShouldContain(approved.Reference);
        messages[1].Body.ShouldNotContain(approved.Versions[0].Content.Title);
        messages[1].Body.ShouldNotContain("robe bleue");
        messages[1].Attachment.ShouldBeNull();
    }

    [Fact]
    public async Task StopMedia_CaseResumedBeforeSending_KeepsRelease()
    {
        var team = await TeamAsync("a@media.test");
        var approved = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, approved.Id);
        await team.SendToMediaAsync();
        await team.ChangeStageAsync(approved.Id, "suspend", new SuspendCaseRequest("Pause"));
        await PostAsync(team, approved.Id, "/media-stop");
        await team.ChangeStageAsync(approved.Id, "resume");
        await team.SendToMediaAsync();

        api.Factory.Emails.To("a@media.test").ShouldHaveSingleItem();
        var publication = (await ChannelsAsync(team, approved.Id)).Publications.ShouldHaveSingleItem();
        publication.Removal.ShouldBeNull();
        publication.IsToRemove.ShouldBeFalse();
    }

    [Fact]
    public async Task StopMedia_ThenResumed_CanBeSentAgain()
    {
        var team = await TeamAsync("a@media.test");
        var approved = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, approved.Id);
        await team.SendToMediaAsync();
        await team.ChangeStageAsync(approved.Id, "suspend", new SuspendCaseRequest("Pause"));
        await PostAsync(team, approved.Id, "/media-stop");
        await team.SendToMediaAsync();
        await team.ChangeStageAsync(approved.Id, "resume");

        var contact = (await ChannelsAsync(team, approved.Id)).Media.ShouldHaveSingleItem();
        contact.IsServed.ShouldBeFalse();
        await SendToAsync(team, approved.Id, contact.Id);
        await team.SendToMediaAsync();
        api.Factory.Emails.To("a@media.test").Count.ShouldBe(3);
    }

    [Fact]
    public async Task NewVersion_ReplacesPreviousAtSameMedia()
    {
        var team = await TeamAsync("a@media.test", "b@media.test");
        var first = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, first.Id);
        await team.SendToMediaAsync();
        var edited = ReviewTeam.Read<CaseDetailDto>(await team.SaveAsync(await ReviewTeam.GetAsync(team.EditorClient, first.Id), 41));
        await team.SubmitAsync(edited);
        await ReviewTeam.ApproveAsync(team.FirstClient, first.Id, 2);
        await team.PublishAsync(first.Id, 2);
        var channels = await ChannelsAsync(team, first.Id);
        channels.Publications.Count(p => p.IsToRemove).ShouldBe(2);
        channels.Media.ShouldAllBe(m => !m.IsServed);

        await SendToAsync(team, first.Id, channels.Media.Single(m => m.Name == "a@media.test").Id);
        await PostAsync(team, first.Id, "/media-stop");
        await team.SendToMediaAsync();

        var served = api.Factory.Emails.To("a@media.test");
        served.Count.ShouldBe(2);
        served[1].Body.ShouldContain("cet avis remplace celui envoyé le");
        api.Factory.Emails.To("b@media.test")[^1].Subject.ShouldContain("ne plus diffuser");
        (await ChannelsAsync(team, first.Id)).Publications.ShouldAllBe(p => !p.IsToRemove);
    }

    /// <summary>La nouvelle version n'est jamais arrivée : le média doit au moins arrêter l'ancienne.</summary>
    [Fact]
    public async Task NewVersion_FailedAtMedia_StillAllowsStop()
    {
        var team = await TeamAsync("a@media.test");
        var first = await team.ApproveNewAsync();
        await PublishWithMediaAsync(team, first.Id);
        await team.SendToMediaAsync();
        var edited = ReviewTeam.Read<CaseDetailDto>(await team.SaveAsync(await ReviewTeam.GetAsync(team.EditorClient, first.Id), 41));
        await team.SubmitAsync(edited);
        await ReviewTeam.ApproveAsync(team.FirstClient, first.Id, 2);
        await team.PublishAsync(first.Id, 2);
        await SendToAsync(team, first.Id, (await ChannelsAsync(team, first.Id)).Media.Single().Id);
        await using (var context = database.CreateContext(team.Hospital.Id, api.Factory.Clock))
        {
            await context.Set<Publication>().Where(p => p.State == DeliveryState.Pending).ExecuteUpdateAsync(
                s => s.SetProperty(p => p.State, DeliveryState.Failed).SetProperty(p => p.NextAttemptAt, (DateTimeOffset?)null), Ct);
        }

        await PostAsync(team, first.Id, "/media-stop");
        await team.SendToMediaAsync();

        api.Factory.Emails.To("a@media.test")[^1].Subject.ShouldContain("ne plus diffuser");
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static string Route(Guid id) => $"/api/cases/{id}/publications";

    private static Task<ApiReply> SendAsync(HttpClient client, HttpMethod method, string path, object? body = null)
        => AccountApi.SendAsync(client, method, path, body);

    private static async Task OkAsync(HttpClient client, HttpMethod method, string path, object? body = null)
    {
        var reply = await SendAsync(client, method, path, body);
        reply.Status.ShouldBe(HttpStatusCode.OK, reply.Body.ToString());
    }

    private static CaseChannelsDto Read(ApiReply reply) => ReviewTeam.Read<CaseChannelsDto>(reply);

    private static async Task<MediaSettingsDto> SettingsAsync(HttpClient admin)
        => ReviewTeam.Read<MediaSettingsDto>(await SendAsync(admin, HttpMethod.Get, Contacts));

    private static async Task<CaseChannelsDto> ChannelsAsync(ReviewTeam team, Guid id)
        => Read(await SendAsync(team.EditorClient, HttpMethod.Get, Route(id)));

    private static Task<ApiReply> ConfirmAsync(ReviewTeam team, Guid id, Channel channel)
        => SendAsync(team.EditorClient, HttpMethod.Post, Route(id), new ConfirmChannelRequest(channel));

    private static Task PostAsync(ReviewTeam team, Guid id, string path) => OkAsync(team.EditorClient, HttpMethod.Post, Route(id) + path);

    private static Task SendToAsync(ReviewTeam team, Guid id, Guid contactId)
        => OkAsync(team.EditorClient, HttpMethod.Post, $"{Route(id)}/media", new SendToMediaRequest([contactId]));

    private static Task PublishWithMediaAsync(ReviewTeam team, Guid id)
        => OkAsync(team.EditorClient, HttpMethod.Post, $"/api/cases/{id}/releases/1/publish", new PublishReleaseRequest(SendToMedia: true));

    private Task<HttpClient> AdminAsync(ReviewTeam team) => api.SignedInAsync(team.Hospital.Admin);

    private Task<string> EstablishmentEmailAsync(ReviewTeam team) => api.ReadAsync(
        c => c.Set<Establishment>().Where(e => e.Id == team.Hospital.Id).Select(e => e.Email).SingleAsync(Ct), team.Hospital.Id);

    /// <param name="media">Adresses des médias, qui leur servent aussi de noms.</param>
    private async Task<ReviewTeam> TeamAsync(params string[] media)
    {
        var team = await ReviewTeam.CreateAsync(database, api, Publishing);
        await using var context = database.CreateContext(team.Hospital.Id, api.Factory.Clock);
        context.AddRange(media.Select(m => new MediaContact { Name = m, Email = m }));
        await context.SaveChangesAsync(Ct);
        return team;
    }
}
