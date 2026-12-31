using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/super-admin/establishments")]
[SuperAdminOnly]
public sealed class SuperAdminEstablishmentsController(IEstablishmentReviewService reviews) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PaginatedResponse<EstablishmentListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] EstablishmentFilter filter, CancellationToken ct)
        => (await reviews.SearchAsync(filter, ct)).ToResult();

    [HttpPost]
    [ProducesResponseType<ApiResponse<CreatedEstablishmentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(EstablishmentRequest request, CancellationToken ct)
        => (await reviews.CreateAsync(request, ct)).ToResult();

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApiResponse<EstablishmentDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => (await reviews.GetAsync(id, ct)).ToResult();

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, UpdateEstablishmentIdentityRequest request, CancellationToken ct)
        => (await reviews.UpdateIdentityAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<ApiResponse<ActivationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct) => (await reviews.ApproveAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType<ApiResponse<EmailOutcomeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reject(Guid id, DecisionRequest request, CancellationToken ct)
        => (await reviews.RejectAsync(id, request.Reason, ct)).ToResult();

    [HttpPost("{id:guid}/suspend")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Suspend(Guid id, DecisionRequest request, CancellationToken ct)
        => (await reviews.SuspendAsync(id, request.Reason, ct)).ToResult();

    [HttpPost("{id:guid}/reactivate")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct) => (await reviews.ReactivateAsync(id, ct)).ToResult();
}
