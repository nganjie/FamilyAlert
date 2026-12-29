using System.Net;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using FamilyAlert.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Controllers;

public sealed class EstablishmentTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private const string Establishments = "/api/super-admin/establishments";

    private readonly AccountApi api = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_ThenApprove_CreatesRolesAndFirstAdministrator()
    {
        var request = NewRequest();
        var id = await RegisterAsync(request);
        var superAdmin = await SuperAdminAsync();

        var reply = await DecideAsync(superAdmin, id, "approve");

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Data.GetProperty("email_sent").GetBoolean().ShouldBeTrue();
        var link = api.Emails.LastLinkToken(request.ApplicantEmail);
        reply.Data.GetProperty("activation_link").GetString().ShouldBe($"https://site.test/activation#{link}");

        var hospital = await FindAsync(id);
        hospital.Status.ShouldBe(EstablishmentStatus.Active);
        hospital.ApplicantEmail.ShouldBeNull();
        var roles = await api.ReadAsync(c => c.Set<Role>().OrderBy(r => r.Name).ToListAsync(Ct), id);
        roles.Select(r => r.Name).ShouldBe(["Administration", "Consultation", "Publication", "Validation"]);
        var user = await api.ReadAsync(c => c.Set<User>().Include(u => u.Roles).SingleAsync(Ct), id);
        user.Name.ShouldBe(request.ApplicantName);
        user.Phone.ShouldBe("+237600000003");
        user.Roles.Single().RoleId.ShouldBe(roles[0].Id);
    }

    [Fact]
    public async Task Approve_EmailAlreadyUsed_ChangesNothing()
    {
        var used = (await api.AddHospitalAsync()).Admin.Email;
        var id = await RegisterAsync(NewRequest() with { ApplicantEmail = used });

        var reply = await DecideAsync(await SuperAdminAsync(), id, "approve");

        reply.Status.ShouldBe(HttpStatusCode.Conflict);
        reply.ErrorCode.ShouldBe("account.email_unavailable");
        (await FindAsync(id)).Status.ShouldBe(EstablishmentStatus.Pending);
        (await api.ReadAsync(c => c.Set<Role>().AnyAsync(Ct), id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Approve_TwiceAtOnce_OnlyFirstWins()
    {
        var id = await RegisterAsync(NewRequest());
        var first = await SuperAdminAsync();
        var second = await SuperAdminAsync();

        var replies = await Task.WhenAll(DecideAsync(first, id, "approve"), DecideAsync(second, id, "approve"));

        replies.Count(r => r.Status == HttpStatusCode.OK).ShouldBe(1);
        replies.Count(r => r.Status == HttpStatusCode.Conflict).ShouldBe(1);
        (await api.ReadAsync(c => c.Set<User>().CountAsync(Ct), id)).ShouldBe(1);
    }

    [Fact]
    public async Task Create_BySuperAdmin_IsActiveWithItsFirstAdministrator()
    {
        var request = NewRequest();
        var superAdmin = await SuperAdminAsync();

        var reply = await AccountApi.SendAsync(superAdmin, HttpMethod.Post, Establishments, request);

        reply.Status.ShouldBe(HttpStatusCode.OK, reply.Body.ToString());
        var id = reply.Data.GetProperty("id").GetGuid();
        var link = api.Emails.LastLinkToken(request.ApplicantEmail);
        reply.Data.GetProperty("activation").GetProperty("activation_link").GetString().ShouldBe($"https://site.test/activation#{link}");
        var hospital = await FindAsync(id);
        (hospital.Status, hospital.Name, hospital.ApplicantEmail).ShouldBe((EstablishmentStatus.Active, request.Name, null));
        (await api.ReadAsync(c => c.Set<Role>().CountAsync(Ct), id)).ShouldBe(4);
        (await api.ReadAsync(c => c.Set<CaseType>().AnyAsync(Ct), id)).ShouldBeTrue();
        (await api.ReadAsync(c => c.Set<User>().SingleAsync(Ct), id)).Name.ShouldBe(request.ApplicantName);
        (await api.ReadLogAsync(id)).ShouldAllBe(e => e.ActorType == ActorType.SuperAdmin && e.EstablishmentId == id);

        var password = new SetPasswordRequest(link, AccountApi.Password);
        (await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/auth/activate", password)).Status.ShouldBe(HttpStatusCode.OK);
        (await api.LoginAsync(request.ApplicantEmail)).Data.GetProperty("status").GetString().ShouldBe("code_required");
    }

    [Fact]
    public async Task Create_EmailAlreadyUsedOrNotSuperAdmin_SavesNothing()
    {
        var used = (await api.AddHospitalAsync()).Admin;
        var request = NewRequest() with { ApplicantEmail = used.Email };

        (await AccountApi.SendAsync(await SuperAdminAsync(), HttpMethod.Post, Establishments, request))
            .ShouldFail(HttpStatusCode.Conflict, "account.email_unavailable");
        (await AccountApi.SendAsync(await api.SignedInAsync(used), HttpMethod.Post, Establishments, NewRequest() with { Name = request.Name }))
            .Status.ShouldBe(HttpStatusCode.Forbidden);

        (await api.ReadAsync(c => c.Set<Establishment>().AnyAsync(e => e.Name == request.Name, Ct))).ShouldBeFalse();
    }

    [Fact]
    public async Task Reject_RequiresReasonAndErasesApplicant()
    {
        var request = NewRequest();
        var id = await RegisterAsync(request);
        var superAdmin = await SuperAdminAsync();

        (await AccountApi.SendAsync(superAdmin, HttpMethod.Post, Path(id, "reject"), new { })).Status.ShouldBe(HttpStatusCode.BadRequest);
        (await DecideAsync(superAdmin, id, "reject")).Data.GetProperty("email_sent").GetBoolean().ShouldBeTrue();

        api.Emails.To(request.ApplicantEmail).Single().Body.ShouldContain("Motif fictif");
        var hospital = await FindAsync(id);
        hospital.Status.ShouldBe(EstablishmentStatus.Rejected);
        (hospital.ApplicantName, hospital.ApplicantPhone, hospital.ApplicantEmail).ShouldBe((null, null, null));
        (await DecideAsync(superAdmin, id, "approve")).ErrorCode.ShouldBe("establishment.already_decided");
    }

    [Fact]
    public async Task Suspend_CutsUsersAtOnceUntilReactivation()
    {
        var hospital = await api.AddHospitalAsync();
        var reader = await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId);
        var session = await api.SignedInAsync(reader);
        var superAdmin = await SuperAdminAsync();

        (await DecideAsync(superAdmin, hospital.Id, "suspend")).Status.ShouldBe(HttpStatusCode.OK);

        (await AccountApi.SendAsync(session, HttpMethod.Get, "/api/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await api.LoginAsync(reader.Email)).ErrorCode.ShouldBe("auth.establishment_suspended");
        (await DecideAsync(superAdmin, hospital.Id, "reactivate")).Status.ShouldBe(HttpStatusCode.OK);
        (await api.LoginAsync(reader.Email)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SuperAdminDecision_IsLoggedInTheEstablishment()
    {
        var hospital = await api.AddHospitalAsync();
        await DecideAsync(await SuperAdminAsync(), hospital.Id, "suspend");

        var entry = (await api.ReadLogAsync(hospital.Id))[^1];

        entry.EstablishmentId.ShouldBe(hospital.Id);
        entry.ActorType.ShouldBe(ActorType.SuperAdmin);
        entry.Changes.ShouldContain(new AuditChange("status", false, "Active", "Suspended"));
        entry.Changes.ShouldContain(new AuditChange("decision_reason", true));
    }

    [Fact]
    public async Task Search_ShowsPendingRequestsFirst()
    {
        var marker = Guid.NewGuid().ToString("N");
        await RegisterAsync(NewRequest() with { Name = $"{marker} ancienne" });
        var superAdmin = await SuperAdminAsync();
        var decided = await RegisterAsync(NewRequest() with { Name = $"{marker} décidée" });
        await DecideAsync(superAdmin, decided, "reject");
        api.Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await RegisterAsync(NewRequest() with { Name = $"{marker} récente" });

        var reply = await AccountApi.SendAsync(superAdmin, HttpMethod.Get, $"/api/super-admin/establishments?q={marker}");

        reply.Data.GetProperty("data").EnumerateArray().Select(e => e.GetProperty("name").GetString())
            .ShouldBe([$"{marker} ancienne", $"{marker} récente", $"{marker} décidée"]);
        reply = await AccountApi.SendAsync(superAdmin, HttpMethod.Get, $"/api/super-admin/establishments?q={marker}&status=rejected");
        reply.Data.GetProperty("meta").GetProperty("total").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Register_FromRobot_AnswersTheSameAndSavesNothing()
    {
        var request = NewRequest() with { Website = "http://robot.test" };

        var reply = await PostAsync(request);
        var genuine = await PostAsync(NewRequest());

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.GetRawText().ShouldBe(genuine.Body.GetRawText());
        (await api.ReadAsync(c => c.Set<Establishment>().AnyAsync(e => e.Name == request.Name, Ct))).ShouldBeFalse();
    }

    [Fact]
    public async Task Register_InvalidOrMissingField_Returns400()
    {
        (await PostAsync(NewRequest() with { Phone = "12" })).Status.ShouldBe(HttpStatusCode.BadRequest);
        (await PostAsync(NewRequest() with { ApplicantEmail = "sans-arobase" })).Status.ShouldBe(HttpStatusCode.BadRequest);
        (await AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/public/establishment-requests", new { name = "Incomplet" }))
            .Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Profile_AdministratorChangesContactsButNotVerifiedName()
    {
        var hospital = await api.AddHospitalAsync();
        var admin = await api.SignedInAsync(hospital.Admin);
        var before = (await AccountApi.SendAsync(admin, HttpMethod.Get, "/api/admin/establishment")).Data;
        var request = new UpdateEstablishmentProfileRequest(
            Region.West, "Autre ville", "699999999", "contact@exemple.test", true, before.GetProperty("version").GetUInt32());

        (await AccountApi.SendAsync(admin, HttpMethod.Put, "/api/admin/establishment", request)).Status.ShouldBe(HttpStatusCode.OK);
        (await AccountApi.SendAsync(admin, HttpMethod.Put, "/api/admin/establishment", request with { City = "Ville d'un autre" }))
            .ErrorCode.ShouldBe("data.concurrent_update");

        var after = await FindAsync(hospital.Id);
        (after.City, after.Phone, after.Name, after.AllowsSelfApproval)
            .ShouldBe(("Autre ville", "+237699999999", before.GetProperty("name").GetString()!, true));
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static EstablishmentRequest NewRequest() => new(
        $"Clinique fictive {Guid.NewGuid():N}",
        EstablishmentType.PrivateHospital,
        Region.Centre,
        "Ville fictive",
        "600 00 00 00",
        "clinique@exemple.test",
        "Direction fictive",
        "6 00 00 00 03",
        AccountApi.NewEmail());

    private static string Path(Guid id, string action) => $"{Establishments}/{id}/{action}";

    private static Task<ApiReply> DecideAsync(HttpClient client, Guid id, string action)
        => AccountApi.SendAsync(client, HttpMethod.Post, Path(id, action), new DecisionRequest("Motif fictif"));

    private Task<ApiReply> PostAsync(EstablishmentRequest request)
        => AccountApi.SendAsync(api.Anonymous(), HttpMethod.Post, "/api/public/establishment-requests", request);

    private async Task<Guid> RegisterAsync(EstablishmentRequest request)
    {
        (await PostAsync(request)).Status.ShouldBe(HttpStatusCode.OK);
        return await api.ReadAsync(c => c.Set<Establishment>().Where(e => e.Name == request.Name).Select(e => e.Id).SingleAsync(Ct));
    }

    private Task<Establishment> FindAsync(Guid id)
        => api.ReadAsync(c => c.Set<Establishment>().AsNoTracking().SingleAsync(e => e.Id == id, Ct));

    private async Task<HttpClient> SuperAdminAsync() => await api.SignedInAsync(await api.AddSuperAdminAsync());
}
