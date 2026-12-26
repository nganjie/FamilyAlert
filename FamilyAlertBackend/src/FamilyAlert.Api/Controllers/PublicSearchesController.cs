using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FamilyAlert.Api.Controllers;

/// <summary>Demandes de recherche des visiteurs. Le suivi exige une session, ouverte par un code SMS.</summary>
[ApiController]
[Route("api/public/searches")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.Authentication)]
public sealed class PublicSearchesController(IPublicSearchService searches) : ControllerBase
{
    private const string SessionHeader = "X-Search-Session";

    [HttpGet("availability")]
    [EnableRateLimiting(RateLimitingExtensions.PublicReading)]
    [ProducesResponseType<ApiResponse<SearchAvailabilityDto>>(StatusCodes.Status200OK)]
    public IActionResult GetAvailability() => searches.GetAvailability().ToResult();

    [HttpPost]
    [EnableRateLimiting(RateLimitingExtensions.PublicSearch)]
    [ProducesResponseType<ApiResponse<SearchChallengeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(SubmitSearchRequest request, CancellationToken ct)
        => (await searches.SubmitAsync(request, ct)).ToResult();

    [HttpPost("{id:guid}/code")]
    [EnableRateLimiting(RateLimitingExtensions.PublicSearch)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendCode(Guid id, CancellationToken ct) => (await searches.ResendCodeAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType<ApiResponse<SearchSessionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Confirm(Guid id, SearchCodeRequest request, CancellationToken ct)
        => (await searches.ConfirmAsync(id, request.Code, ct)).ToResult();

    [HttpPost("track/{code}/code")]
    [EnableRateLimiting(RateLimitingExtensions.PublicSearch)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendTrackingCode(string code, CancellationToken ct)
        => (await searches.SendTrackingCodeAsync(code, ct)).ToResult();

    [HttpPost("track/{code}/session")]
    [ProducesResponseType<ApiResponse<SearchSessionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> OpenSession(string code, SearchCodeRequest request, CancellationToken ct)
        => (await searches.OpenSessionAsync(code, request.Code, ct)).ToResult();

    [HttpGet("mine")]
    [ProducesResponseType<ApiResponse<MySearchDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine([FromHeader(Name = SessionHeader)] string? session, CancellationToken ct)
        => (await searches.GetMineAsync(session, ct)).ToResult();

    [HttpPut("mine")]
    [ProducesResponseType<ApiResponse<MySearchDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMine(
        [FromHeader(Name = SessionHeader)] string? session, UpdateSearchRequest request, CancellationToken ct)
        => (await searches.UpdateMineAsync(session, request, ct)).ToResult();

    [HttpPost("mine/resolve")]
    [ProducesResponseType<ApiResponse<MySearchDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolveMine([FromHeader(Name = SessionHeader)] string? session, CancellationToken ct)
        => (await searches.ResolveMineAsync(session, ct)).ToResult();

    [HttpPost("mine/withdraw")]
    [ProducesResponseType<ApiResponse<MySearchDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> WithdrawMine([FromHeader(Name = SessionHeader)] string? session, CancellationToken ct)
        => (await searches.WithdrawMineAsync(session, ct)).ToResult();

    [HttpPost("mine/reactivate")]
    [ProducesResponseType<ApiResponse<MySearchDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReactivateMine([FromHeader(Name = SessionHeader)] string? session, CancellationToken ct)
        => (await searches.ReactivateMineAsync(session, ct)).ToResult();
}
