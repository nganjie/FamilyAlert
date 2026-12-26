using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Résultats de l'établissement connecté.</summary>
public interface IStatisticsService
{
    Task<ApiResponse<StatisticsDto>> GetAsync(StatisticsPeriod period, CancellationToken ct);
}
