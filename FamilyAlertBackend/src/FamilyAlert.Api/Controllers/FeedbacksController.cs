using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/feedbacks")]
public sealed class FeedbacksController(IFeedbackService feedbacks) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<PaginatedResponse<FeedbackDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] FeedbackFilter filter, CancellationToken ct)
        => (await feedbacks.SearchAsync(filter, ct)).ToResult();

    [HttpPut("{id:guid}")]
    [RequirePermission(Permission.RecordFeedback)]
    [ProducesResponseType<ApiResponse<FeedbackDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, HandleFeedbackRequest request, CancellationToken ct)
        => (await feedbacks.HandleAsync(id, request, ct)).ToResult();

    /// <summary>En POST : chaque lecture laisse une trace dans le journal.</summary>
    [HttpPost("{id:guid}/contact")]
    [RequirePermission(Permission.ViewCallerContacts)]
    [ProducesResponseType<ApiResponse<CallerContactDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ViewContact(Guid id, CancellationToken ct) => (await feedbacks.ViewContactAsync(id, ct)).ToResult();
}
