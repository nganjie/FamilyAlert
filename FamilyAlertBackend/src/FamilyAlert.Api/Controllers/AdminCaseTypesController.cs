using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/admin/case-types")]
[RequirePermission(Permission.Administer)]
public sealed class AdminCaseTypesController(ICaseTypeService caseTypes) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<CaseTypeListDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct) => (await caseTypes.ListAsync(ct)).ToResult();

    [HttpGet("dictionary")]
    [ProducesResponseType<ApiResponse<CaseDictionaryDto>>(StatusCodes.Status200OK)]
    public IActionResult Dictionary() => caseTypes.GetDictionary().ToResult();

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, UpdateCaseTypeRequest request, CancellationToken ct)
        => (await caseTypes.UpdateAsync(id, request, ct)).ToResult();

    [HttpPost("preview")]
    [ProducesResponseType<ApiResponse<ReleasePreviewDto>>(StatusCodes.Status200OK)]
    public IActionResult Preview(PreviewReleaseRequest request) => caseTypes.Preview(request).ToResult();

    [HttpPost("catalog")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddMissing(CancellationToken ct) => (await caseTypes.AddMissingAsync(ct)).ToResult();
}
