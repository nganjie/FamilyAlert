using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[RequirePermission(Permission.Administer)]
public sealed class AdminUsersController(IUserService users) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PaginatedResponse<UserListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] UserFilter filter, CancellationToken ct)
        => (await users.SearchAsync(filter, ct)).ToResult();

    [HttpPost]
    [ProducesResponseType<ApiResponse<ActivationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken ct) => (await users.CreateAsync(request, ct)).ToResult();

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<ActivationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, UpdateUserRequest request, CancellationToken ct)
        => (await users.UpdateAsync(id, request, ct)).ToResult();

    [HttpPut("{id:guid}/roles")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetRoles(Guid id, SetUserRolesRequest request, CancellationToken ct)
        => (await users.SetRolesAsync(id, request.RoleIds, ct)).ToResult();

    [HttpPut("{id:guid}/disabled")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetDisabled(Guid id, SetUserDisabledRequest request, CancellationToken ct)
        => (await users.SetDisabledAsync(id, request.IsDisabled, ct)).ToResult();

    [HttpPost("{id:guid}/activation-link")]
    [ProducesResponseType<ApiResponse<ActivationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RenewActivationLink(Guid id, CancellationToken ct)
        => (await users.RenewActivationLinkAsync(id, ct)).ToResult();
}
