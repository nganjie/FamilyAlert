using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/admin/journal")]
[RequirePermission(Permission.Administer)]
public sealed class AdminJournalController(IJournalService journal) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<JournalPageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] JournalFilter filter, CancellationToken ct) => (await journal.SearchAsync(filter, ct)).ToResult();
}
