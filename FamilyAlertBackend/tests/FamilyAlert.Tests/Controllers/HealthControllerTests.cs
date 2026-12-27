using System.Net;
using System.Text.Json;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Tests.Fixtures;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FamilyAlert.Tests.Controllers;

[Collection(DatabaseTestGroup.Name)]
public sealed class HealthControllerTests(TestDatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Get_WithDatabase_Returns200()
    {
        var (status, body) = await GetHealthAsync(database.ConnectionString);

        status.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("success").GetBoolean().ShouldBeTrue();
        body.GetProperty("data").GetProperty("status").GetString().ShouldBe("healthy");
        body.GetProperty("data").GetProperty("database").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Get_WithoutDatabase_Returns503()
    {
        var (status, body) = await GetHealthAsync("Host=127.0.0.1;Port=1;Database=absente;Username=x;Timeout=2");

        status.ShouldBe(HttpStatusCode.ServiceUnavailable);
        body.GetProperty("success").GetBoolean().ShouldBeFalse();
        body.GetProperty("error_code").GetString().ShouldBe("health.database_unreachable");
        body.GetProperty("data").GetProperty("status").GetString().ShouldBe("unhealthy");
    }

    [Fact]
    public async Task Start_WithoutConnectionString_FailsWithExplicitMessage()
    {
        await using var factory = new ApiFactory(string.Empty);

        var error = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        error.Message.ShouldContain("ConnectionStrings:Default");
    }

    [Theory]
    [InlineData("Jwt:SigningKey", "trop courte")]
    [InlineData("Email:Host", "")]
    [InlineData("Email:From", "")]
    [InlineData("Site:BaseUrl", "http://sans-chiffrement.test")]
    [InlineData("Sms:AuthToken", "jeton-sans-compte")]
    public async Task Start_WithIncompleteConfiguration_NamesTheSetting(string key, string value)
    {
        await using var factory = new ApiFactory(database.ConnectionString, (key, value));

        Should.Throw<OptionsValidationException>(() => factory.CreateClient()).Message.ShouldContain(key);
    }

    [Fact]
    public async Task Start_WithMigrateOnStartup_CreatesTheTables()
    {
        var name = $"familyalert_test_{Guid.NewGuid():N}";
        await TestDatabaseFixture.ExecuteAsync(database.ConnectionString, $"CREATE DATABASE \"{name}\"");
        var empty = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = name, Pooling = false }.ConnectionString;
        try
        {
            await using var factory = new ApiFactory(empty, (DatabaseMigration.Setting, "true"));
            using var client = factory.CreateClient();

            using var response = await client.GetAsync(new Uri("/api/public/releases", UriKind.Relative), Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            await TestDatabaseFixture.ExecuteAsync(database.ConnectionString, $"DROP DATABASE \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> GetHealthAsync(string connectionString)
    {
        await using var factory = new ApiFactory(connectionString);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), Ct);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return (response.StatusCode, json.RootElement.Clone());
    }
}
