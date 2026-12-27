using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Fixtures;

public sealed record TestHospital(Guid Id, Guid AdministrationRoleId, Guid ReadingRoleId, TestMember Admin);

public sealed record TestMember(Guid Id, string Email);

public sealed record ApiReply(HttpStatusCode Status, JsonElement Body)
{
    public string? ErrorCode => Body.GetProperty("error_code").GetString();

    public JsonElement Data => Body.GetProperty("data");

    public void ShouldFail(HttpStatusCode status, string code)
    {
        Status.ShouldBe(status, Body.ToString());
        ErrorCode.ShouldBe(code);
    }
}

/// <summary>API avec des établissements, des comptes et des sessions fictifs, propres à chaque test.</summary>
public sealed class AccountApi(TestDatabaseFixture database, params (string Key, string Value)[] settings) : IAsyncDisposable
{
    public const string Password = "phrase fictive de test";

    private static readonly string PasswordHash = new PasswordHasher<Account>().HashPassword(null!, Password);

    private readonly List<HttpClient> clients = [];

    public ApiFactory Factory { get; } = new(database.ConnectionString, settings);

    public FakeEmailSender Emails => Factory.Emails;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static string NewEmail() => $"{Guid.NewGuid():N}@exemple.test";

    public HttpClient Anonymous(string? token = null)
    {
        var client = Factory.CreateClient();
        clients.Add(client);
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    public static async Task<ApiReply> SendAsync(HttpClient client, HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonDefaults.Options);
        }

        using var response = await client.SendAsync(request, Ct);
        if (response.Content.Headers.ContentType?.MediaType != "application/json")
        {
            return new ApiReply(response.StatusCode, default);
        }

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return new ApiReply(response.StatusCode, json.RootElement.Clone());
    }

    /// <summary>Établissement actif, avec un administrateur et un rôle de lecture.</summary>
    public async Task<TestHospital> AddHospitalAsync()
    {
        var hospital = new Establishment
        {
            Name = $"Hôpital fictif {Guid.NewGuid():N}",
            Type = EstablishmentType.PublicHospital,
            Region = Region.Littoral,
            City = "Ville fictive",
            Phone = "+237600000000",
            Email = NewEmail(),
            Status = EstablishmentStatus.Active,
        };
        await using var context = database.CreateContext(hospital.Id, Factory.Clock);
        var administration = new Role { Name = "Administration", Permissions = [Permission.Administer] };
        var reading = new Role { Name = "Lecture", Permissions = [Permission.ReadCases] };
        context.AddRange(hospital, administration, reading);
        await context.SaveChangesAsync(Ct);
        return new TestHospital(hospital.Id, administration.Id, reading.Id, await AddMemberAsync(hospital.Id, administration.Id));
    }

    public async Task<TestMember> AddMemberAsync(Guid hospitalId, params Guid[] roleIds)
    {
        await using var context = database.CreateContext(hospitalId, Factory.Clock);
        var account = new Account
        {
            Kind = AccountKind.User,
            EstablishmentId = hospitalId,
            Email = NewEmail(),
            PasswordHash = PasswordHash,
            ActivatedAt = Factory.Clock.GetUtcNow(),
        };
        context.Add(account);
        context.Add(new User(account.Id) { Name = "Personne fictive", Phone = "+237600000001" });
        context.AddRange(roleIds.Select(r => new UserRole { UserId = account.Id, RoleId = r }));
        await context.SaveChangesAsync(Ct);
        return new TestMember(account.Id, account.Email);
    }

    public async Task<TestMember> AddSuperAdminAsync()
    {
        await using var context = database.CreateContext(establishmentId: null, Factory.Clock);
        var account = new Account
        {
            Kind = AccountKind.SuperAdmin,
            Email = NewEmail(),
            PasswordHash = PasswordHash,
            ActivatedAt = Factory.Clock.GetUtcNow(),
        };
        context.Add(account);
        await context.SaveChangesAsync(Ct);
        return new TestMember(account.Id, account.Email);
    }

    /// <summary>Client connecté, par une session ouverte directement.</summary>
    public async Task<HttpClient> SignedInAsync(TestMember member)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var session = await scope.ServiceProvider.GetRequiredService<ISessionService>().OpenAsync(member.Id, isPersonalDevice: false, Ct);
        (await scope.ServiceProvider.GetRequiredService<IRepository>().SaveAsync(Ct)).ShouldBe(SaveOutcome.Saved);
        return Anonymous(session.Token);
    }

    public Task<ApiReply> LoginAsync(string email, string password = Password, string? deviceToken = null, bool isPersonalDevice = false)
        => SendAsync(Anonymous(), HttpMethod.Post, "/api/auth/login", new LoginRequest(email, password, isPersonalDevice, deviceToken));

    public async Task<List<AuditLogEntry>> ReadLogAsync(Guid entityId)
    {
        await using var context = database.CreateContext(establishmentId: null);
        return await context.Set<AuditLogEntry>().IgnoreQueryFilters().AsNoTracking().Where(e => e.EntityId == entityId).OrderBy(e => e.Id).ToListAsync(Ct);
    }

    public async Task<T> ReadAsync<T>(Func<TestDataContext, Task<T>> read, Guid? hospitalId = null)
    {
        await using var context = database.CreateContext(hospitalId);
        return await read(context);
    }

    public async ValueTask DisposeAsync()
    {
        clients.ForEach(c => c.Dispose());
        await Factory.DisposeAsync();
    }
}
