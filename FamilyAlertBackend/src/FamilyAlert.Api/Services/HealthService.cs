using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FamilyAlert.Api.Services;

public sealed class HealthService(HealthCheckService checks) : IHealthService
{
    /// <summary>Évite d'attendre toutes les reprises de connexion quand la base ne répond pas.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<HealthDto> CheckAsync(CancellationToken ct)
    {
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limited.CancelAfter(Timeout);

        bool database;
        try
        {
            database = (await checks.CheckHealthAsync(limited.Token)).Status == HealthStatus.Healthy;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            database = false;
        }

        return new HealthDto(database ? HealthState.Healthy : HealthState.Unhealthy, database);
    }
}
