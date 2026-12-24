using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface IHealthService
{
    Task<HealthDto> CheckAsync(CancellationToken ct);
}
