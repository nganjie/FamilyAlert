using System.Net;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class UserAndRoleTests(TestDatabaseFixture database) : IAsyncDisposable
{
    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OtherEstablishment_IsNeverReadChangedOrLinked()
    {
        var mine = await api.AddHospitalAsync();
        var other = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(mine.Admin);
        var stranger = $"/api/admin/users/{other.Admin.Id}";

        var users = await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/admin/users");
        Items(users).Select(u => u.GetProperty("id").GetGuid()).ShouldBe([mine.Admin.Id]);
        var roles = await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/admin/roles");
        roles.Data.EnumerateArray().Select(r => r.GetProperty("id").GetGuid())
            .ShouldBe([mine.AdministrationRoleId, mine.ReadingRoleId], ignoreOrder: true);

        ApiReply[] refused =
        [
            await AccountApi.SendAsync(admin, HttpMethod.Put, stranger, new UpdateUserRequest("Intrus", "600000009", other.Admin.Email)),
            await SetRolesAsync(admin, other.Admin.Id, mine.ReadingRoleId),
            await SetDisabledAsync(admin, other.Admin.Id, true),
            await AccountApi.SendAsync(admin, HttpMethod.Post, $"{stranger}/activation-link"),
            await SetRolesAsync(admin, mine.Admin.Id, mine.AdministrationRoleId, other.ReadingRoleId),
            await CreateAsync(admin, AccountApi.NewEmail(), other.ReadingRoleId),
            await UpdateRoleAsync(admin, other.ReadingRoleId, [Permission.Administer]),
        ];

        refused.ShouldAllBe(r => r.Status == HttpStatusCode.NotFound);
        (await api.ReadAsync(c => c.Set<User>().SingleAsync(u => u.Id == other.Admin.Id, Ct), other.Id)).Name.ShouldBe("Personne fictive");
    }

    [Fact]
    public async Task Create_ReturnsLinkOnceAndRefusesUsedEmail()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        var email = AccountApi.NewEmail();

        var created = await CreateAsync(admin, email, hospital.ReadingRoleId);
        created.Data.GetProperty("activation_link").GetString().ShouldEndWith(api.Emails.LastLinkToken(email));
        (await CreateAsync(admin, email.ToUpperInvariant(), hospital.ReadingRoleId)).ErrorCode.ShouldBe("account.email_unavailable");
        (await CreateAsync(admin, AccountApi.NewEmail())).ErrorCode.ShouldBe("user.role_required");

        var item = Items(await AccountApi.SendAsync(admin, HttpMethod.Get, $"/api/admin/users?q={email}")).ShouldHaveSingleItem();
        item.GetProperty("state").GetString().ShouldBe("invited");
        item.GetRawText().ShouldNotContain("activation");
    }

    [Fact]
    public async Task Create_EmailNotSent_KeepsAccountAndLink()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        api.Emails.IsBroken = true;

        var reply = await CreateAsync(admin, AccountApi.NewEmail(), hospital.ReadingRoleId);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Data.GetProperty("email_sent").GetBoolean().ShouldBeFalse();
        reply.Data.GetProperty("activation_link").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Update_EmailBeforeActivation_ReplacesLink_ThenIsLocked()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        var (wrong, right) = (AccountApi.NewEmail(), AccountApi.NewEmail());
        var id = (await CreateAsync(admin, wrong, hospital.ReadingRoleId)).Data.GetProperty("account_id").GetGuid();
        var oldToken = api.Emails.LastLinkToken(wrong);

        var update = await AccountApi.SendAsync(
            admin, HttpMethod.Put, $"/api/admin/users/{id}", new UpdateUserRequest("Nom corrigé", "600000002", right));

        update.Data.GetProperty("email_sent").GetBoolean().ShouldBeTrue();
        (await ActivateAsync(oldToken)).ErrorCode.ShouldBe("account.link_invalid");
        (await ActivateAsync(api.Emails.LastLinkToken(right))).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(admin, HttpMethod.Put, $"/api/admin/users/{id}", new UpdateUserRequest("Nom corrigé", "600000002", wrong)))
            .ErrorCode.ShouldBe("account.email_locked");
        (await AccountApi.SendAsync(admin, HttpMethod.Post, $"/api/admin/users/{id}/activation-link")).ErrorCode.ShouldBe("account.already_activated");
    }

    [Fact]
    public async Task Search_FiltersAndTreatsWildcardsAsText()
    {
        var hospital = await api.AddHospitalAsync();
        var reader = await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId);
        var admin = await api.SignedInAsync(hospital.Admin);

        async Task<IEnumerable<Guid>> FindAsync(string query)
            => Items(await AccountApi.SendAsync(admin, HttpMethod.Get, $"/api/admin/users?{query}")).Select(u => u.GetProperty("id").GetGuid());

        (await FindAsync($"role={hospital.ReadingRoleId}")).ShouldBe([reader.Id]);
        (await FindAsync("state=active")).Count().ShouldBe(2);
        (await FindAsync("state=disabled")).ShouldBeEmpty();
        (await FindAsync("q=FICTIVE")).Count().ShouldBe(2);
        (await FindAsync("q=%25")).ShouldBeEmpty();
        (await FindAsync("sort=-last_sign_in_at&limit=1")).Count().ShouldBe(1);
    }

    [Fact]
    public async Task Disable_CutsSessionAtOnce_AndNeverOneself()
    {
        var hospital = await api.AddHospitalAsync();
        var second = await api.AddMemberAsync(hospital.Id, hospital.AdministrationRoleId);
        var admin = await api.SignedInAsync(hospital.Admin);
        var session = await api.SignedInAsync(second);

        (await SetDisabledAsync(admin, hospital.Admin.Id, true)).ErrorCode.ShouldBe("user.cannot_disable_self");
        (await SetDisabledAsync(admin, second.Id, true)).Status.ShouldBe(HttpStatusCode.OK);

        (await AccountApi.SendAsync(session, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await SetDisabledAsync(admin, second.Id, false)).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(session, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await api.LoginAsync(second.Email)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LastAdministrator_CannotLoseRightsInAnyWay()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);

        // Un administrateur invité, qui n'a pas encore activé son compte, ne compte pas.
        await CreateAsync(admin, AccountApi.NewEmail(), hospital.AdministrationRoleId);

        (await SetRolesAsync(admin, hospital.Admin.Id, hospital.ReadingRoleId)).ErrorCode.ShouldBe("user.last_administrator");
        (await UpdateRoleAsync(admin, hospital.AdministrationRoleId, [Permission.ReadCases])).ErrorCode.ShouldBe("user.last_administrator");
        (await UpdateRoleAsync(admin, hospital.AdministrationRoleId, [Permission.Administer], isActive: false))
            .ErrorCode.ShouldBe("user.last_administrator");

        await api.AddMemberAsync(hospital.Id, hospital.AdministrationRoleId);
        (await SetRolesAsync(admin, hospital.Admin.Id, hospital.ReadingRoleId)).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/admin/users")).Status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task LastAdministrator_CannotBeDisabledBySomeoneWhoseRightsJustEnded()
    {
        var hospital = await api.AddHospitalAsync();
        await using var scope = Scope(hospital, await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId));

        var reply = await scope.ServiceProvider.GetRequiredService<IUserService>().SetDisabledAsync(hospital.Admin.Id, true, Ct);

        reply.ErrorCode.ShouldBe("user.last_administrator");
    }

    [Fact]
    public async Task TwoAdministrators_RemovingEachOther_OnlyFirstWins()
    {
        var hospital = await api.AddHospitalAsync();
        var second = await api.AddMemberAsync(hospital.Id, hospital.AdministrationRoleId);
        await using var slow = Scope(hospital, hospital.Admin);

        // La première demande a lu les droits, puis l'autre passe devant elle.
        await slow.ServiceProvider.GetRequiredService<IAdministratorGuard>().LockRightsAsync(Ct);
        (await slow.ServiceProvider.GetRequiredService<IAdministratorGuard>().HasAnotherAsync(second.Id, null, Ct)).ShouldBeTrue();
        await using (var fast = Scope(hospital, second))
        {
            (await fast.ServiceProvider.GetRequiredService<IUserService>().SetRolesAsync(hospital.Admin.Id, [hospital.ReadingRoleId], Ct))
                .Success.ShouldBeTrue();
        }

        var repository = slow.ServiceProvider.GetRequiredService<IRepository>();
        repository.Remove(await repository.Track<UserRole>().SingleAsync(r => r.UserId == second.Id, Ct));
        (await repository.SaveAsync(Ct)).ShouldBe(SaveOutcome.ConcurrentUpdate);
    }

    [Fact]
    public async Task TwoAdministrators_RemovingEachOtherOverHttp_LeaveOne()
    {
        for (var round = 0; round < 5; round++)
        {
            var hospital = await api.AddHospitalAsync();
            var second = await api.AddMemberAsync(hospital.Id, hospital.AdministrationRoleId);
            var (a, b) = (await api.SignedInAsync(hospital.Admin), await api.SignedInAsync(second));

            var replies = await Task.WhenAll(SetDisabledAsync(a, second.Id, true), SetDisabledAsync(b, hospital.Admin.Id, true));

            replies.Count(r => r.Status == HttpStatusCode.OK).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Role_ChangeTakesEffectOnNextRequest()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        var reader = await api.SignedInAsync(await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId));

        (await UpdateRoleAsync(admin, hospital.ReadingRoleId, [Permission.CloseCases])).Status.ShouldBe(HttpStatusCode.OK);
        (await PermissionsAsync(reader)).ShouldBe(["read_cases", "close_cases"]);

        (await UpdateRoleAsync(admin, hospital.ReadingRoleId, [Permission.CloseCases], isActive: false)).Status.ShouldBe(HttpStatusCode.OK);
        (await PermissionsAsync(reader)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Role_NameIsUniqueInItsEstablishmentWhateverTheCase()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);

        (await CreateRoleAsync(admin, "Accueil")).Status.ShouldBe(HttpStatusCode.OK);
        (await CreateRoleAsync(admin, "ACCUEIL")).ErrorCode.ShouldBe("role.name_taken");
        (await CreateRoleAsync(await api.SignedInAsync((await api.AddHospitalAsync()).Admin), "Accueil")).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Role_InactiveCanBeKeptButNotGiven()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        var holder = await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId);
        await UpdateRoleAsync(admin, hospital.ReadingRoleId, [Permission.ReadCases], isActive: false);

        (await SetRolesAsync(admin, holder.Id, hospital.ReadingRoleId, hospital.AdministrationRoleId)).Status.ShouldBe(HttpStatusCode.OK);
        (await SetRolesAsync(admin, hospital.Admin.Id, hospital.ReadingRoleId, hospital.AdministrationRoleId)).ErrorCode.ShouldBe("role.inactive");
    }

    [Fact]
    public async Task RightsChange_IsLoggedWithPermissions()
    {
        var hospital = await api.AddHospitalAsync();
        await UpdateRoleAsync(await api.SignedInAsync(hospital.Admin), hospital.ReadingRoleId, [Permission.EditCases]);

        var entry = (await api.ReadLogAsync(hospital.ReadingRoleId))[^1];

        entry.Changes.ShouldContain(new AuditChange("permissions", false, "ReadCases", "ReadCases, EditCases"));
        (await api.ReadLogAsync(hospital.Id)).Count.ShouldBe(1, "le compteur de droits ne doit pas remplir le journal");
    }

    [Fact]
    public async Task Me_ChangesNameAndPhoneOnly()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);

        (await AccountApi.SendAsync(admin, HttpMethod.Put, "/api/me", new UpdateMeRequest("Nouveau nom", "00237699999999")))
            .Status.ShouldBe(HttpStatusCode.OK);

        var me = (await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/me")).Data;
        me.GetProperty("name").GetString().ShouldBe("Nouveau nom");
        me.GetProperty("phone").GetString().ShouldBe("+237699999999");
        me.GetProperty("establishment_id").GetGuid().ShouldBe(hospital.Id);
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static System.Text.Json.JsonElement.ArrayEnumerator Items(ApiReply reply) => reply.Data.GetProperty("data").EnumerateArray();

    private static Task<ApiReply> CreateAsync(HttpClient client, string email, params Guid[] roleIds)
        => AccountApi.SendAsync(client, HttpMethod.Post, "/api/admin/users", new CreateUserRequest("Personne fictive", "600000002", email, roleIds));

    private static Task<ApiReply> SetRolesAsync(HttpClient client, Guid id, params Guid[] roleIds)
        => AccountApi.SendAsync(client, HttpMethod.Put, $"/api/admin/users/{id}/roles", new SetUserRolesRequest(roleIds));

    private static Task<ApiReply> SetDisabledAsync(HttpClient client, Guid id, bool isDisabled)
        => AccountApi.SendAsync(client, HttpMethod.Put, $"/api/admin/users/{id}/disabled", new SetUserDisabledRequest(isDisabled));

    private static Task<ApiReply> CreateRoleAsync(HttpClient client, string name)
        => AccountApi.SendAsync(client, HttpMethod.Post, "/api/admin/roles", new CreateRoleRequest(name, [Permission.ReadCases]));

    private static async Task<ApiReply> UpdateRoleAsync(HttpClient client, Guid id, Permission[] permissions, bool isActive = true)
    {
        var roles = (await AccountApi.SendAsync(client, HttpMethod.Get, "/api/admin/roles")).Data.EnumerateArray();
        var version = roles.Where(r => r.GetProperty("id").GetGuid() == id).Select(r => r.GetProperty("version").GetUInt32()).FirstOrDefault();
        return await AccountApi.SendAsync(
            client, HttpMethod.Put, $"/api/admin/roles/{id}", new UpdateRoleRequest($"Rôle {id}", permissions, isActive, version));
    }

    private static async Task<IEnumerable<string?>> PermissionsAsync(HttpClient client)
        => (await AccountApi.SendAsync(client, HttpMethod.Get, "/api/me")).Data.GetProperty("permissions").EnumerateArray().Select(p => p.GetString());

    private Task<ApiReply> ActivateAsync(string token)
        => AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/auth/activate", new SetPasswordRequest(token, AccountApi.Password));

    /// <summary>Services appelés sans HTTP, au nom d'un membre.</summary>
    private AsyncServiceScope Scope(TestHospital hospital, TestMember member)
    {
        var scope = api.Factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ICurrentUserService>().SignIn(member.Id, AccountKind.User, hospital.Id);
        return scope;
    }
}
