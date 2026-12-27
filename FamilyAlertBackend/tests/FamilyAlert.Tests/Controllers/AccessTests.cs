using System.Net;
using FamilyAlert.Tests.Fixtures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyAlert.Tests.Controllers;

/// <summary>Toute route de l'API exige une connexion, sauf celles de cette liste.</summary>
public sealed class AccessTests(TestDatabaseFixture database) : IClassFixture<TestDatabaseFixture>, IAsyncDisposable
{
    private static readonly string[] PublicRoutes =
    [
        "GET api/health",
        "GET api/public/releases",
        "GET api/public/releases/establishments",
        "GET api/public/releases/{code}",
        "GET api/public/searches/availability",
        "GET api/public/sitemap.xml",
        "POST api/auth/activate",
        "POST api/auth/forgot-password",
        "POST api/auth/login",
        "POST api/auth/reset-password",
        "POST api/auth/verify-device",
        "POST api/public/establishment-requests",
        "POST api/public/releases/{code}/count",
        "POST api/public/releases/{code}/feedback",
        "POST api/public/searches",
        "POST api/public/searches/track/{code}/code",
        "POST api/public/searches/track/{code}/session",
        "POST api/public/searches/{id:guid}/code",
        "POST api/public/searches/{id:guid}/confirm",

        // Une saisie invalide est refusée avant la lecture de la session du demandeur.
        "PUT api/public/searches/mine",
    ];

    private readonly AccountApi api = new(database);

    [Fact]
    public async Task EveryRoute_WithoutSession_Returns401ExceptPublicOnes()
    {
        var open = new List<string>();
        foreach (var (method, path) in Routes())
        {
            var reply = await AccountApi.SendAsync(api.Anonymous(), new HttpMethod(method), Fill(path), new { });
            if (reply.Status != HttpStatusCode.Unauthorized)
            {
                open.Add($"{method} {path}");
            }
        }

        open.Order(StringComparer.Ordinal).ShouldBe(PublicRoutes);
    }

    [Fact]
    public async Task AdminRoutes_WithoutAdministerPermission_Return403()
    {
        var hospital = await api.AddHospitalAsync();
        var reader = await api.SignedInAsync(await api.AddMemberAsync(hospital.Id, hospital.ReadingRoleId));
        var superAdmin = await api.SignedInAsync(await api.AddSuperAdminAsync());

        await ShouldAllBeForbiddenAsync("api/admin/", reader);
        await ShouldAllBeForbiddenAsync("api/admin/", superAdmin);
        (await AccountApi.SendAsync(superAdmin, HttpMethod.Get, "/api/statistics")).Status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SuperAdminRoutes_AsEstablishmentAdministrator_Return403()
        => await ShouldAllBeForbiddenAsync("api/super-admin/", await api.SignedInAsync((await api.AddHospitalAsync()).Admin));

    public ValueTask DisposeAsync() => api.DisposeAsync();

    private static string Fill(string path) => "/" + path.Replace("{id:guid}", Guid.NewGuid().ToString(), StringComparison.Ordinal)
        .Replace("{publicationId:guid}", Guid.NewGuid().ToString(), StringComparison.Ordinal)
        .Replace("{number:int}", "1", StringComparison.Ordinal);

    private async Task ShouldAllBeForbiddenAsync(string prefix, HttpClient client)
    {
        var routes = Routes().Where(r => r.Path.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        routes.Count.ShouldBeGreaterThan(5);
        foreach (var (method, path) in routes)
        {
            var reply = await AccountApi.SendAsync(client, new HttpMethod(method), Fill(path), new { });
            reply.Status.ShouldBe(HttpStatusCode.Forbidden, $"{method} {path}");
            reply.ErrorCode.ShouldBe("auth.forbidden");
        }
    }

    private List<(string Method, string Path)> Routes()
        => [.. api.Factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(s => s.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(e => (Path: e.RoutePattern.RawText!.TrimStart('/'), Methods: e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods))
            .Where(e => e.Methods is not null && !e.Path.StartsWith("api/test-", StringComparison.Ordinal))
            .SelectMany(e => e.Methods!.Select(m => (m, e.Path)))
            .Distinct()];
}
