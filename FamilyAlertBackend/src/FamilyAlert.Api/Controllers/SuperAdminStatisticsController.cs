using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/super-admin/statistics")]
[SuperAdminOnly]
public sealed class SuperAdminStatisticsController(IPlatformStatisticsService statistics) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PlatformStatisticsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] StatisticsPeriod period, CancellationToken ct) => (await statistics.GetAsync(period, ct)).ToResult();
}
