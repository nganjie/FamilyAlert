using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/super-admin/searches")]
[SuperAdminOnly]
public sealed class SuperAdminSearchesController(ISearchModerationService searches) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PaginatedResponse<SearchListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] SearchFilter filter, CancellationToken ct)
        => (await searches.SearchAsync(filter, ct)).ToResult();

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApiResponse<SearchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => (await searches.GetAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/disable")]
    [ProducesResponseType<ApiResponse<SearchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Disable(Guid id, DisableSearchRequest request, CancellationToken ct)
        => (await searches.DisableAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/clear-reports")]
    [ProducesResponseType<ApiResponse<SearchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ClearReports(Guid id, CancellationToken ct) => (await searches.ClearReportsAsync(id, ct)).ToResult();

    [HttpGet("settings")]
    [ProducesResponseType<ApiResponse<SearchOverviewDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(CancellationToken ct) => (await searches.GetOverviewAsync(ct)).ToResult();

    [HttpPut("settings")]
    [ProducesResponseType<ApiResponse<SearchOverviewDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveSettings(MatchingSettingsDto request, CancellationToken ct)
        => (await searches.SaveSettingsAsync(request, ct)).ToResult();
}
