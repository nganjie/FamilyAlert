using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/statistics")]
[RequirePermission(Permission.ReadCases, Permission.Administer)]
public sealed class StatisticsController(IStatisticsService statistics) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<StatisticsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] StatisticsPeriod period, CancellationToken ct) => (await statistics.GetAsync(period, ct)).ToResult();
}
