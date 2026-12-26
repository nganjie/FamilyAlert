using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/matches")]
[RequirePermission(Permission.ReviewMatches)]
public sealed class MatchesController(IMatchService matches) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PaginatedResponse<MatchListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] MatchFilter filter, CancellationToken ct)
        => (await matches.SearchAsync(filter, ct)).ToResult();

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApiResponse<MatchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => (await matches.GetAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/plausible")]
    [ProducesResponseType<ApiResponse<MatchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct) => (await matches.AcceptAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType<ApiResponse<MatchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct) => (await matches.ConfirmAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/dismiss")]
    [ProducesResponseType<ApiResponse<MatchDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Dismiss(Guid id, DismissMatchRequest request, CancellationToken ct)
        => (await matches.DismissAsync(id, request.Comment, ct)).ToResult();

    /// <summary>En POST : chaque lecture laisse une trace dans le journal.</summary>
    [HttpPost("{id:guid}/contact")]
    [ProducesResponseType<ApiResponse<CallerContactDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ViewContact(Guid id, CancellationToken ct) => (await matches.ViewContactAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/report")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Report(Guid id, ReportSearchRequest request, CancellationToken ct)
        => (await matches.ReportAsync(id, request.Comment, ct)).ToResult();
}
