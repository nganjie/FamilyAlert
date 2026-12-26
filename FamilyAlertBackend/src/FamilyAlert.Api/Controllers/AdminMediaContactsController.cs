using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/admin/media-contacts")]
[RequirePermission(Permission.Administer)]
public sealed class AdminMediaContactsController(IMediaContactService contacts) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<MediaSettingsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) => (await contacts.GetAsync(ct)).ToResult();

    [HttpPost]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(SaveMediaContactRequest request, CancellationToken ct)
        => (await contacts.CreateAsync(request, ct)).ToResult();

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, SaveMediaContactRequest request, CancellationToken ct)
        => (await contacts.UpdateAsync(id, request, ct)).ToResult();

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) => (await contacts.DeleteAsync(id, ct)).ToResult();

    [HttpPut("message")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveMessage(SaveMediaMessageRequest request, CancellationToken ct)
        => (await contacts.SaveMessageAsync(request, ct)).ToResult();
}
