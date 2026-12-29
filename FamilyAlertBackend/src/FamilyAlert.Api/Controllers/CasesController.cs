using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/cases")]
public sealed class CasesController(
    ICaseService cases,
    IReleaseReviewService reviews,
    IPublicationService publications,
    ICaseStageService stages,
    IFeedbackService feedbacks,
    IChannelService channels) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<PaginatedResponse<CaseListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] CaseFilter filter, CancellationToken ct) => (await cases.SearchAsync(filter, ct)).ToResult();

    [HttpGet("to-do")]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<ToDoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetToDo(CancellationToken ct) => (await cases.GetToDoAsync(ct)).ToResult();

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

    [HttpPost("{id:guid}/releases/{number:int}/approve")]
    [RequirePermission(Permission.ApproveReleases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Approve(Guid id, int number, CancellationToken ct) => (await reviews.ApproveAsync(id, number, ct)).ToResult();

    [HttpPost("{id:guid}/releases/{number:int}/return")]
    [RequirePermission(Permission.ApproveReleases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Return(Guid id, int number, ReturnReleaseRequest request, CancellationToken ct)
        => (await reviews.ReturnAsync(id, number, request, ct)).ToResult();

    [HttpPost("{id:guid}/releases/{number:int}/publish")]
    [RequirePermission(Permission.PublishReleases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Publish(Guid id, int number, PublishReleaseRequest? request, CancellationToken ct)
        => (await publications.PublishAsync(id, number, request?.SendToMedia ?? false, ct)).ToResult();

    [HttpPost("{id:guid}/releases/{number:int}/withdraw")]
    [RequirePermission(Permission.WithdrawPublications)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Withdraw(Guid id, int number, WithdrawReleaseRequest request, CancellationToken ct)
        => (await publications.WithdrawAsync(id, number, request, ct)).ToResult();

    [HttpPost("{id:guid}/close")]
    [RequirePermission(Permission.CloseCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Close(Guid id, CloseCaseRequest request, CancellationToken ct)
        => (await stages.CloseAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/reopen")]
    [RequirePermission(Permission.CloseCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reopen(Guid id, CancellationToken ct)
        => (await stages.ReopenAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/suspend")]
    [RequirePermission(Permission.CloseCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Suspend(Guid id, SuspendCaseRequest request, CancellationToken ct)
        => (await stages.SuspendAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/resume")]
    [RequirePermission(Permission.CloseCases)]
    [ProducesResponseType<ApiResponse<CaseDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Resume(Guid id, CancellationToken ct)
        => (await stages.ResumeAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/still-current")]
    [RequirePermission(Permission.CloseCases)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmCurrent(Guid id, CancellationToken ct)
        => (await stages.ConfirmCurrentAsync(id, ct)).ToResult();

    [HttpGet("{id:guid}/feedbacks")]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<FeedbackDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListFeedbacks(Guid id, CancellationToken ct) => (await feedbacks.ListAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/feedbacks")]
    [RequirePermission(Permission.RecordFeedback)]
    [ProducesResponseType<ApiResponse<FeedbackDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RecordFeedback(Guid id, RecordFeedbackRequest request, CancellationToken ct)
        => (await feedbacks.RecordAsync(id, request, ct)).ToResult();

    [HttpGet("{id:guid}/publications")]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<ApiResponse<CaseChannelsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetChannels(Guid id, CancellationToken ct) => (await channels.GetAsync(id, ct)).ToResult();

    [HttpGet("{id:guid}/poster")]
    [RequirePermission(Permission.ReadCases)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/pdf")]
    public async Task<IActionResult> GetPoster(Guid id, CancellationToken ct)
    {
        var poster = await channels.GetPosterAsync(id, ct);
        return poster.Data is { } file ? File(file.Content, "application/pdf", file.Name) : poster.ToResult();
    }

    [HttpPost("{id:guid}/publications")]
    [RequirePermission(Permission.PublishReleases)]
    [ProducesResponseType<ApiResponse<CaseChannelsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmChannel(Guid id, ConfirmChannelRequest request, CancellationToken ct)
        => (await channels.ConfirmAsync(id, request.Channel, ct)).ToResult();

    [HttpPost("{id:guid}/publications/media")]
    [RequirePermission(Permission.PublishReleases)]
    [ProducesResponseType<ApiResponse<CaseChannelsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendToMedia(Guid id, SendToMediaRequest request, CancellationToken ct)
        => (await channels.SendToMediaAsync(id, request, ct)).ToResult();

    [HttpPost("{id:guid}/publications/media-stop")]
    [RequirePermission(Permission.PublishReleases)]
    [ProducesResponseType<ApiResponse<CaseChannelsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> StopMedia(Guid id, CancellationToken ct)
        => (await channels.StopMediaAsync(id, ct)).ToResult();

    [HttpPost("{id:guid}/publications/{publicationId:guid}/retry")]
    [RequirePermission(Permission.PublishReleases)]
    [ProducesResponseType<ApiResponse<CaseChannelsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RetryPublication(Guid id, Guid publicationId, CancellationToken ct)
        => (await channels.RetryAsync(id, publicationId, ct)).ToResult();

    [HttpPost("{id:guid}/publications/{publicationId:guid}/remove")]
    [RequirePermission(Permission.PublishReleases)]
    [ProducesResponseType<ApiResponse<CaseChannelsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemovePublication(Guid id, Guid publicationId, CancellationToken ct)
        => (await channels.RemoveAsync(id, publicationId, ct)).ToResult();
}
