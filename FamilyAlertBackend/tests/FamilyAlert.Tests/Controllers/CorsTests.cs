using System.Net;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class CorsTests(TestDatabaseFixture database)
{
    private const string Allowed = "Access-Control-Allow-Origin";

    [Fact]
    public async Task Preflight_FromTheSite_AllowsTheSessionHeader()
    {
        using var response = await SendAsync(HttpMethod.Options, "/api/cases", "https://site.test");

        response.Headers.GetValues(Allowed).ShouldBe(["https://site.test"]);
        response.Headers.GetValues("Access-Control-Allow-Headers").ShouldHaveSingleItem().ShouldContain("authorization");
    }

    [Theory]
    [InlineData("/api/health", HttpStatusCode.OK)]
    [InlineData("/api/cases", HttpStatusCode.Unauthorized)]
    [InlineData("/api/inconnue", HttpStatusCode.NotFound)]
    public async Task Reply_IsReadableByTheSiteOnly(string path, HttpStatusCode status)
    {
        using var site = await SendAsync(HttpMethod.Get, path, "https://site.test");
        using var other = await SendAsync(HttpMethod.Get, path, "https://autre.test");

        site.StatusCode.ShouldBe(status);
        site.Headers.Contains(Allowed).ShouldBeTrue();
        site.Headers.GetValues("X-Robots-Tag").ShouldBe(["noindex"]);
        other.Headers.Contains(Allowed).ShouldBeFalse();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string origin)
    {
        await using var factory = new ApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        request.Headers.Add("Origin", origin);
        if (method == HttpMethod.Options)
        {
            request.Headers.Add("Access-Control-Request-Method", "GET");
            request.Headers.Add("Access-Control-Request-Headers", "authorization");
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
