using FamilyAlert.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Extensions;

/// <summary>Au démarrage, crée le premier superadmin. Une base absente n'empêche pas l'API de démarrer.</summary>
public sealed partial class SuperAdminSeeder(
    IServiceScopeFactory scopes, IOptions<SuperAdminOptions> options, ILogger<SuperAdminSeeder> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Email))
        {
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISuperAdminService>().EnsureFirstAsync(options.Value.Email, stoppingToken);
        }
#pragma warning disable CA1031 // L'API reste utile, au moins pour dire que la base ne répond pas.
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailure(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "First super admin not checked")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
