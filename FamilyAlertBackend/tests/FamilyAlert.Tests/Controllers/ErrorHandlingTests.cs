using System.Net;
using System.Text;
using FamilyAlert.Tests.Fixtures;

namespace FamilyAlert.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class ErrorHandlingTests(TestDatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new(database.ConnectionString);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UnhandledException_Returns500WithoutTechnicalDetail()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/test-errors", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("""{"success":false,"error_code":"server.unexpected"}""");
    }

    [Fact]
    public async Task UnknownApiRoute_Returns404AsJson()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/inconnue", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("""{"success":false,"error_code":"route.not_found"}""");
    }

    [Fact]
    public async Task MalformedBody_Returns400WithoutInternalTypeNames()
    {
        using var client = factory.CreateClient();
        using var content = new StringContent("""{"item_count":"abc"}""", Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(new Uri("/api/test-errors", UriKind.Relative), content, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync(Ct);
        body.ShouldContain("request.invalid");
        body.ShouldNotContain("System.");
        body.ShouldNotContain(nameof(TestBody));
    }

    public void Dispose() => factory.Dispose();
}
