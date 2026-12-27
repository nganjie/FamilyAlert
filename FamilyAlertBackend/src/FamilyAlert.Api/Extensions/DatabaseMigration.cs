using FamilyAlert.Entities;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Extensions;

public static class DatabaseMigration
{
    public const string Setting = "Database:MigrateOnStartup";

    /// <summary>En production, met la base à jour avant la première requête et les tâches de fond. Une erreur empêche le démarrage.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!app.Configuration.GetValue<bool>(Setting))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FamilyAlertDataContext>().Database.MigrateAsync();
    }
}
