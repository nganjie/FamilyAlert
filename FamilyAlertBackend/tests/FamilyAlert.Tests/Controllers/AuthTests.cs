using System.Net;
using System.Security.Claims;
using System.Text;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FamilyAlert.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class AuthTests(TestDatabaseFixture database) : IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_WithoutSensitivePermission_OpensSession()
    {
        var (_, reader) = await AddReaderAsync();

        var reply = await api.LoginAsync(reader.Email.ToUpperInvariant());

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Data.GetProperty("status").GetString().ShouldBe("signed_in");
        var me = await MeAsync(TokenOf(reply));
        me.Status.ShouldBe(HttpStatusCode.OK);
        me.Data.GetProperty("email").GetString().ShouldBe(reader.Email);
        me.Data.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldBe(["read_cases"]);
    }

    [Fact]
    public async Task Login_UnknownEmailOrWrongPassword_ReturnsSameAnswer()
    {
        var (_, reader) = await AddReaderAsync();

        var wrong = await api.LoginAsync(reader.Email, "mauvais mot de passe");
        var unknown = await api.LoginAsync(AccountApi.NewEmail());

        wrong.Status.ShouldBe(HttpStatusCode.Unauthorized);
        wrong.ErrorCode.ShouldBe("auth.invalid_credentials");
        unknown.Status.ShouldBe(wrong.Status);
        unknown.Body.GetRawText().ShouldBe(wrong.Body.GetRawText());
    }

    [Fact]
    public async Task Login_AfterFiveFailures_IsLockedFor15Minutes()
    {
        var (_, reader) = await AddReaderAsync();
        for (var i = 0; i < 5; i++)
        {
            await api.LoginAsync(reader.Email, "mauvais mot de passe");
        }

        (await api.LoginAsync(reader.Email)).ErrorCode.ShouldBe("auth.invalid_credentials");
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(14));
        (await api.LoginAsync(reader.Email)).Status.ShouldBe(HttpStatusCode.Unauthorized);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(2));
        (await api.LoginAsync(reader.Email)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_SuccessBetweenFailures_ResetsCount()
    {
        var (_, reader) = await AddReaderAsync();
        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < 4; i++)
            {
                await api.LoginAsync(reader.Email, "mauvais mot de passe");
            }

            (await api.LoginAsync(reader.Email)).Status.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task Login_ParallelFailures_AreAllCounted()
    {
        var (_, reader) = await AddReaderAsync();

        await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => api.LoginAsync(reader.Email, "mauvais mot de passe")));

        (await api.ReadAsync(c => c.Set<Account>().SingleAsync(a => a.Id == reader.Id, Ct))).FailedSignIns.ShouldBe(3);
    }

    [Fact]
    public async Task Login_AdministratorOnNewDevice_RequiresCodeOnceFor30Days()
    {
        var admin = (await api.AddHospitalAsync()).Admin;

        var first = await api.LoginAsync(admin.Email);
        first.Data.GetProperty("status").GetString().ShouldBe("code_required");
        first.Data.GetProperty("session").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);

        var verified = await VerifyAsync(ChallengeOf(first), api.Emails.LastCode(admin.Email));
        verified.Status.ShouldBe(HttpStatusCode.OK);
        (await MeAsync(TokenOf(verified))).Status.ShouldBe(HttpStatusCode.OK);
        var device = verified.Data.GetProperty("device_token").GetString();

        (await api.LoginAsync(admin.Email, deviceToken: device)).Data.GetProperty("status").GetString().ShouldBe("signed_in");
        (await api.LoginAsync(admin.Email, deviceToken: "autre")).Data.GetProperty("status").GetString().ShouldBe("code_required");
        api.Factory.Clock.Advance(TimeSpan.FromDays(31));
        (await api.LoginAsync(admin.Email, deviceToken: device)).Data.GetProperty("status").GetString().ShouldBe("code_required");
    }

    [Fact]
    public async Task Login_SuperAdminOnNewDevice_RequiresCode()
        => (await api.LoginAsync((await api.AddSuperAdminAsync()).Email)).Data.GetProperty("status").GetString().ShouldBe("code_required");

    [Fact]
    public async Task Login_DeviceTokenOfSomeoneElse_StillRequiresCode()
    {
        var admin = (await api.AddHospitalAsync()).Admin;
        var other = (await api.AddHospitalAsync()).Admin;
        var verified = await VerifyAsync(ChallengeOf(await api.LoginAsync(admin.Email)), api.Emails.LastCode(admin.Email));

        var reply = await api.LoginAsync(other.Email, deviceToken: verified.Data.GetProperty("device_token").GetString());

        reply.Data.GetProperty("status").GetString().ShouldBe("code_required");
    }

    [Fact]
    public async Task Login_EmailNotSent_SaysSo()
    {
        var admin = (await api.AddHospitalAsync()).Admin;
        api.Emails.IsBroken = true;

        var reply = await api.LoginAsync(admin.Email);

        reply.Status.ShouldBe(HttpStatusCode.ServiceUnavailable);
        reply.ErrorCode.ShouldBe("auth.code_not_sent");
    }

    [Fact]
    public async Task VerifyDevice_AfterFiveWrongCodes_RefusesTheRightOne()
    {
        var admin = (await api.AddHospitalAsync()).Admin;
        var challenge = ChallengeOf(await api.LoginAsync(admin.Email));
        var code = api.Emails.LastCode(admin.Email);
        var wrong = code == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++)
        {
            (await VerifyAsync(challenge, wrong)).ErrorCode.ShouldBe("auth.code_invalid");
        }

        (await VerifyAsync(challenge, code)).ErrorCode.ShouldBe("auth.code_invalid");
    }

    [Fact]
    public async Task VerifyDevice_ExpiredUsedOrReplacedCode_IsRefused()
    {
        var admin = (await api.AddHospitalAsync()).Admin;
        var replaced = ChallengeOf(await api.LoginAsync(admin.Email));
        var replacedCode = api.Emails.LastCode(admin.Email);
        var used = ChallengeOf(await api.LoginAsync(admin.Email));
        var usedCode = api.Emails.LastCode(admin.Email);

        (await VerifyAsync(replaced, replacedCode)).ErrorCode.ShouldBe("auth.code_invalid");
        (await VerifyAsync(used, usedCode)).Status.ShouldBe(HttpStatusCode.OK);
        (await VerifyAsync(used, usedCode)).ErrorCode.ShouldBe("auth.code_invalid");

        var expired = ChallengeOf(await api.LoginAsync(admin.Email));
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(11));
        (await VerifyAsync(expired, api.Emails.LastCode(admin.Email))).ErrorCode.ShouldBe("auth.code_invalid");
    }

    [Fact]
    public async Task DisabledAccount_IsToldOnlyWithRightPassword()
    {
        var (_, reader) = await AddReaderAsync();
        await UpdateAccountAsync(reader, a => a.DisabledAt = DateTimeOffset.UtcNow);

        (await api.LoginAsync(reader.Email, "mauvais mot de passe")).ErrorCode.ShouldBe("auth.invalid_credentials");
        var reply = await api.LoginAsync(reader.Email);
        reply.Status.ShouldBe(HttpStatusCode.Forbidden);
        reply.ErrorCode.ShouldBe("auth.account_disabled");
    }

    [Theory]
    [InlineData(false, 60, 12 * 60)]
    [InlineData(true, 7 * 24 * 60, 30 * 24 * 60)]
    public async Task Session_EndsAfterInactivityAndAtMaximum(bool isPersonal, int idleMinutes, int maxMinutes)
    {
        var (_, reader) = await AddReaderAsync();
        var idle = TokenOf(await api.LoginAsync(reader.Email, isPersonalDevice: isPersonal));
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(idleMinutes - 1));
        (await MeAsync(idle)).Status.ShouldBe(HttpStatusCode.OK);
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(2));
        (await MeAsync(idle)).Status.ShouldBe(HttpStatusCode.Unauthorized);

        var token = TokenOf(await api.LoginAsync(reader.Email, isPersonalDevice: isPersonal));
        var elapsed = 0;
        while (elapsed + (idleMinutes / 2) < maxMinutes)
        {
            api.Factory.Clock.Advance(TimeSpan.FromMinutes(idleMinutes / 2));
            elapsed += idleMinutes / 2;
            var refreshed = await AccountApi.SendAsync(api.Anonymous(token), HttpMethod.Post, "/api/auth/refresh");
            refreshed.Status.ShouldBe(HttpStatusCode.OK);
            token = refreshed.Data.GetProperty("token").GetString()!;
        }

        api.Factory.Clock.Advance(TimeSpan.FromMinutes(maxMinutes - elapsed + 1));
        (await MeAsync(token)).Status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_ClosesOnlyThisDevice()
    {
        var (_, reader) = await AddReaderAsync();
        var office = TokenOf(await api.LoginAsync(reader.Email));
        var phone = TokenOf(await api.LoginAsync(reader.Email));

        (await AccountApi.SendAsync(api.Anonymous(office), HttpMethod.Post, "/api/auth/logout")).Status.ShouldBe(HttpStatusCode.OK);

        (await MeAsync(office)).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await MeAsync(phone)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ForgedToken_IsRefused()
    {
        var (_, reader) = await AddReaderAsync();
        var genuine = new JsonWebToken(TokenOf(await api.LoginAsync(reader.Email)));
        var claims = new ClaimsIdentity([new Claim("sub", genuine.Subject), new Claim("sid", genuine.GetClaim("sid").Value)]);
        var expires = genuine.ValidTo;
        var otherKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("une-autre-cle-de-test-de-32-caracteres!!"));
        var handler = new JsonWebTokenHandler();

        var signedElsewhere = handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = claims,
            Expires = expires,
            SigningCredentials = new SigningCredentials(otherKey, SecurityAlgorithms.HmacSha256),
        });
        var unsigned = handler.CreateToken(new SecurityTokenDescriptor { Subject = claims, Expires = expires });

        (await MeAsync(genuine.EncodedToken)).Status.ShouldBe(HttpStatusCode.OK);
        (await MeAsync(signedElsewhere)).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await MeAsync(unsigned)).Status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AuditLog_RecordsSignInsWithoutPersonalValueOrSecret()
    {
        var (hospital, reader) = await AddReaderAsync();
        await api.LoginAsync(reader.Email, "mauvais mot de passe");
        var token = TokenOf(await api.LoginAsync(reader.Email));
        await AccountApi.SendAsync(api.Anonymous(token), HttpMethod.Post, "/api/auth/logout");

        var log = await api.ReadLogAsync(reader.Id);

        // Ni le compteur d'échecs ni la dernière connexion n'ajoutent de ligne « modifié ».
        log.Where(e => e.EntityType == nameof(Account)).Select(e => e.Action).ShouldBe(
            [AuditAction.Created, AuditAction.SignInFailed, AuditAction.SignedIn, AuditAction.SignedOut]);
        log.ShouldAllBe(e => e.EstablishmentId == hospital.Id);
        log.Single(e => e.Action == AuditAction.SignInFailed).ActorType.ShouldBe(ActorType.Public);
        log.Single(e => e.Action == AuditAction.SignedIn).ActorId.ShouldBe(reader.Id);
        var created = log.Single(e => e.EntityType == nameof(Account) && e.Action == AuditAction.Created);
        created.Changes.ShouldContain(c => c.Field == "email" && c.Masked && c.NewValue == null);
        created.Changes.ShouldNotContain(c => c.Field == "password_hash");
    }

    [Fact]
    public async Task Login_TooManyCalls_Returns429()
    {
        await using var limited = new AccountApi(database, ("RateLimits:AuthenticationsPerMinute", "2"));
        await limited.LoginAsync("a@exemple.test");
        await limited.LoginAsync("b@exemple.test");

        var reply = await limited.LoginAsync("c@exemple.test");

        reply.Status.ShouldBe(HttpStatusCode.TooManyRequests);
        reply.ErrorCode.ShouldBe("auth.too_many_requests");
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static string TokenOf(ApiReply reply) => reply.Data.GetProperty("session").GetProperty("token").GetString()!;

    private static Guid ChallengeOf(ApiReply reply) => reply.Data.GetProperty("challenge_id").GetGuid();

    private Task<ApiReply> MeAsync(string token) => AccountApi.SendAsync(api.Anonymous(token), HttpMethod.Get, "/api/me");

    private Task<ApiReply> VerifyAsync(Guid challenge, string code)
        => AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/auth/verify-device", new VerifyDeviceRequest(challenge, code));

    private async Task<(TestHospital Hospital, TestMember Reader)> AddReaderAsync()
    {
        var hospital = await api.AddHospitalAsync();
        return (hospital, await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId));
    }

    private Task<int> UpdateAccountAsync(TestMember member, Action<Account> change)
        => api.ReadAsync(async context =>
        {
            change(await context.Set<Account>().SingleAsync(a => a.Id == member.Id, Ct));
            return await context.SaveChangesAsync(Ct);
        });
}
