using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/public/establishment-requests")]
[AllowAnonymous]
public sealed class PublicEstablishmentRequestsController(IEstablishmentRegistrationService registrations) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(RateLimitingExtensions.Registration)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(EstablishmentRequest request, CancellationToken ct)
        => (await registrations.RegisterAsync(request, ct)).ToResult();
}
