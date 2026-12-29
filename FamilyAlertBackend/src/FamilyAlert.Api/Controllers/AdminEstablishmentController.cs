using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/admin/establishment")]
[RequirePermission(Permission.Administer)]
public sealed class AdminEstablishmentController(IEstablishmentProfileService profile) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<EstablishmentProfileDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) => (await profile.GetAsync(ct)).ToResult();

    [HttpPut]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(UpdateEstablishmentProfileRequest request, CancellationToken ct)
        => (await profile.UpdateAsync(request, ct)).ToResult();
}
