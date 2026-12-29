using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/public/releases")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.PublicReading)]
public sealed class PublicReleasesController(IPublicReleaseService releases, IPublicFeedbackService feedbacks) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PaginatedResponse<PublicReleaseListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PublicReleaseFilter filter, CancellationToken ct)
        => (await releases.SearchAsync(filter, ct)).ToResult();

    [HttpGet("establishments")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PublicEstablishmentDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListEstablishments(CancellationToken ct) => (await releases.ListEstablishmentsAsync(ct)).ToResult();

    [HttpGet("{code}")]
    [ProducesResponseType<ApiResponse<PublicReleasePageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(string code, CancellationToken ct) => (await releases.GetAsync(code, ct)).ToResult();

    [HttpPost("{code}/count")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Count(string code, CountRequest request, CancellationToken ct)
        => (await releases.CountAsync(code, request.Kind, ct)).ToResult();

    [HttpPost("{code}/feedback")]
    [EnableRateLimiting(RateLimitingExtensions.PublicFeedback)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendFeedback(string code, PublicFeedbackRequest request, CancellationToken ct)
        => (await feedbacks.SendAsync(code, request, ct)).ToResult();
}
