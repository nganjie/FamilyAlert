using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Totaux de tous les établissements, pour le superadmin.</summary>
public interface IPlatformStatisticsService
{
    Task<ApiResponse<PlatformStatisticsDto>> GetAsync(StatisticsPeriod period, CancellationToken ct);
}
