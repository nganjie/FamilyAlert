using FamilyAlert.Entities;
using FamilyAlert.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>
/// Crée une base temporaire « familyalert_test_&lt;id&gt; », y applique les migrations et la supprime à la fin
/// (docs/TESTING.md). Chaque test utilise ses propres établissements : aucune donnée n'est partagée.
/// </summary>
public sealed class TestDatabaseFixture : IAsyncLifetime
{
    private readonly string adminConnectionString;
    private readonly string databaseName = $"familyalert_test_{Guid.NewGuid():N}";

    public TestDatabaseFixture()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        adminConnectionString = configuration.GetConnectionString("Tests")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Tests est absente. Définir la variable ConnectionStrings__Tests ou les user-secrets " +
                "du projet de tests (voir README.md).");

        if (string.Equals(adminConnectionString, configuration.GetConnectionString("Default"), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Tests ne doit pas être identique à ConnectionStrings:Default : les tests créent et suppriment des bases.");
        }

        ConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;
    }

    public string ConnectionString { get; }

    public TestDataContext CreateContext(Guid? establishmentId, TimeProvider? clock = null, params IInterceptor[] interceptors)
        => CreateContext(new TestCurrentContext(establishmentId), clock, interceptors);

    public TestDataContext CreateContext(ICurrentContext current, TimeProvider? clock = null, params IInterceptor[] interceptors)
        => new(Options<TestDataContext>(interceptors), current, clock ?? TimeProvider.System);

    public async ValueTask InitializeAsync()
    {
        await ExecuteAsync(adminConnectionString, $"CREATE DATABASE \"{databaseName}\"");

        await using (var context = new FamilyAlertDataContext(Options<FamilyAlertDataContext>([]), new TestCurrentContext(null), TimeProvider.System))
        {
            await context.Database.MigrateAsync();
        }

        await ExecuteAsync(ConnectionString, TestDataContext.CreateTables);
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(adminConnectionString, $"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)");
    }

    public static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // SQL constant des tests, sans saisie extérieure.
        command.CommandText = sql;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private DbContextOptions<T> Options<T>(IInterceptor[] interceptors)
        where T : DbContext
        => new DbContextOptionsBuilder<T>()
            .UseNpgsql(ConnectionString, o => o.EnableRetryOnFailure(3))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(interceptors)
            .Options;
}

[CollectionDefinition(Name)]
public sealed class DatabaseTestGroup : ICollectionFixture<TestDatabaseFixture>
{
    public const string Name = "Database";
}
