using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/me")]
public sealed class MeController(IMeService me, IPasswordService passwords) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<MeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) => (await me.GetAsync(ct)).ToResult();

    [HttpPut]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(UpdateMeRequest request, CancellationToken ct) => (await me.UpdateAsync(request, ct)).ToResult();

    [HttpPut("password")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
        => (await passwords.ChangeAsync(request, ct)).ToResult();
}
