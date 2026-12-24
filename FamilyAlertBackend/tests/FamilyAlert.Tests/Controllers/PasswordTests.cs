using System.Net;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class PasswordTests(TestDatabaseFixture database) : IAsyncDisposable
{
    private const string NewPassword = "une autre phrase fictive";

    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Activate_WithLink_WorksOnceAndAllowsLogin()
    {
        var (_, email) = await InviteAsync();
        var token = api.Emails.LastLinkToken(email);

        (await api.LoginAsync(email, NewPassword)).ErrorCode.ShouldBe("auth.invalid_credentials");
        (await SetAsync("activate", token)).Status.ShouldBe(HttpStatusCode.OK);
        (await api.LoginAsync(email, NewPassword)).Status.ShouldBe(HttpStatusCode.OK);
        var again = await SetAsync("activate", token);
        again.Status.ShouldBe(HttpStatusCode.UnprocessableEntity);
        again.ErrorCode.ShouldBe("account.link_invalid");
    }

    [Fact]
    public async Task Activate_WeakPassword_KeepsLinkUsable()
    {
        var (_, email) = await InviteAsync();
        var token = api.Emails.LastLinkToken(email);

        foreach (var weak in new[] { "court", "1234567890", "aaaaaaaaaaaa", email })
        {
            (await SetAsync("activate", token, weak)).ErrorCode.ShouldBe("account.weak_password");
        }

        (await SetAsync("activate", token)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Activate_ExpiredOrOfAnotherPurpose_IsRefused()
    {
        var (_, email) = await InviteAsync();
        var token = api.Emails.LastLinkToken(email);

        (await SetAsync("reset-password", token)).ErrorCode.ShouldBe("account.link_invalid");
        api.Factory.Clock.Advance(TimeSpan.FromHours(73));
        (await SetAsync("activate", token)).ErrorCode.ShouldBe("account.link_invalid");
    }

    [Fact]
    public async Task Tokens_AreNeverStoredInClear()
    {
        var (id, email) = await InviteAsync();
        var token = api.Emails.LastLinkToken(email);

        var stored = await api.ReadAsync(c => c.Set<AccountToken>().SingleAsync(t => t.AccountId == id, Ct));

        stored.Hash.ShouldNotBe(token);
        stored.Hash.Length.ShouldBe(64);
    }

    [Fact]
    public async Task ForgotPassword_KnownOrUnknown_AnswersTheSameAndSendsOneLink()
    {
        var hospital = await api.AddHospitalAsync();
        var reader = await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId);
        var session = await api.SignedInAsync(reader);
        var unknownEmail = AccountApi.NewEmail();

        var unknown = await ForgotAsync(unknownEmail);
        var known = await ForgotAsync(reader.Email);

        known.Status.ShouldBe(HttpStatusCode.OK);
        unknown.Body.GetRawText().ShouldBe(known.Body.GetRawText());
        await WaitForEmailAsync(reader.Email);
        api.Emails.To(unknownEmail).ShouldBeEmpty();

        (await SetAsync("reset-password", api.Emails.LastLinkToken(reader.Email))).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(session, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await api.LoginAsync(reader.Email)).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await api.LoginAsync(reader.Email, NewPassword)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResetLink_ExpiresAfterOneHour()
    {
        var hospital = await api.AddHospitalAsync();
        await ForgotAsync(hospital.Admin.Email);
        await WaitForEmailAsync(hospital.Admin.Email);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(61));

        (await SetAsync("reset-password", api.Emails.LastLinkToken(hospital.Admin.Email))).ErrorCode.ShouldBe("account.link_invalid");
    }

    [Fact]
    public async Task ChangePassword_KeepsThisSessionAndClosesOthersAndDevices()
    {
        var admin = (await api.AddHospitalAsync()).Admin;
        var challenge = (await api.LoginAsync(admin.Email)).Data.GetProperty("challenge_id").GetGuid();
        var verified = await AccountApi.SendAsync(
            api.Anonymous(), HttpMethod.Post, "/api/auth/verify-device", new VerifyDeviceRequest(challenge, api.Emails.LastCode(admin.Email)));
        var device = verified.Data.GetProperty("device_token").GetString();
        var current = await api.SignedInAsync(admin);
        var other = await api.SignedInAsync(admin);

        (await ChangeAsync(current, "mauvais mot de passe")).ErrorCode.ShouldBe("account.wrong_password");
        (await ChangeAsync(current, AccountApi.Password)).Status.ShouldBe(HttpStatusCode.OK);

        (await AccountApi.SendAsync(current, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(other, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await api.LoginAsync(admin.Email, NewPassword, device)).Data.GetProperty("status").GetString().ShouldBe("code_required");
        (await api.ReadLogAsync(admin.Id)).ShouldContain(e => e.Action == AuditAction.PasswordChanged);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static Task<ApiReply> ChangeAsync(HttpClient client, string current)
        => AccountApi.SendAsync(client, HttpMethod.Put, "/api/me/password", new ChangePasswordRequest(current, NewPassword));

    private Task<ApiReply> SetAsync(string action, string token, string password = NewPassword)
        => AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, $"/api/auth/{action}", new SetPasswordRequest(token, password));

    private Task<ApiReply> ForgotAsync(string email)
        => AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/auth/forgot-password", new ForgotPasswordRequest(email));

    private async Task WaitForEmailAsync(string email)
    {
        for (var i = 0; i < 100 && api.Emails.To(email).Count == 0; i++)
        {
            await Task.Delay(50, Ct);
        }

        api.Emails.To(email).Count.ShouldBe(1);
    }

    private async Task<(Guid Id, string Email)> InviteAsync()
    {
        var hospital = await api.AddHospitalAsync();
        var email = AccountApi.NewEmail();
        var reply = await AccountApi.SendAsync(
            await api.SignedInAsync(hospital.Admin),
            HttpMethod.Post,
            "/api/admin/users",
            new CreateUserRequest("Personne fictive", "600000002", email, [hospital.ReadingRoleId]));
        reply.Status.ShouldBe(HttpStatusCode.OK);
        return (reply.Data.GetProperty("account_id").GetGuid(), email);
    }
}
