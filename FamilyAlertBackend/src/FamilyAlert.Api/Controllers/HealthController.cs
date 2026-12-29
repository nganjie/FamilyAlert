using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/health")]
public sealed class HealthController(IHealthService health) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<HealthDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<HealthDto>>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var state = await health.CheckAsync(ct);
        return state.Database
            ? Ok(ApiResponse<HealthDto>.Ok(state))
            : StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                ApiResponse<HealthDto>.Fail(CommonErrorCodes.DatabaseUnreachable, data: state));
    }
}
