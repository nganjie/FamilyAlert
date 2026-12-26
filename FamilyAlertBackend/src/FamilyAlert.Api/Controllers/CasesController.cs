using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/cases")]
public sealed class CasesController(ICaseService cases) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<PaginatedResponse<CaseListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] CaseFilter filter, CancellationToken ct) => (await cases.SearchAsync(filter, ct)).ToResult();

    [HttpGet("types")]
    [RequirePermission(Permission.EditCases)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CaseSheetTypeDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListTypes(CancellationToken ct) => (await cases.ListTypesAsync(ct)).ToResult();

    [HttpGet("{id:guid}")]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => (await cases.GetAsync(id, ct)).ToResult();

    [HttpPost]
    [RequirePermission(Permission.EditCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(SaveCaseRequest request, CancellationToken ct) => (await cases.CreateAsync(request, ct)).ToResult();

    [HttpPut("{id:guid}")]
    [RequirePermission(Permission.EditCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Save(Guid id, SaveCaseRequest request, CancellationToken ct)
        => (await cases.SaveAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/submit")]
    [RequirePermission(Permission.SubmitReleases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(Guid id, SubmitCaseRequest request, CancellationToken ct)
        => (await cases.SubmitAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/recall")]
    [RequirePermission(Permission.SubmitReleases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Recall(Guid id, CancellationToken ct) => (await cases.RecallAsync(id, ct)).ToResult();
}
