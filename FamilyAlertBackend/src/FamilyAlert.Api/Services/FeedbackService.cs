using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class FeedbackService(IRepository repository, ICurrentUserService currentUser, TimeProvider clock)
    : BaseRepository(repository), IFeedbackService
{
    public async Task<ApiResponse<PaginatedResponse<FeedbackDto>>> SearchAsync(FeedbackFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var found = Repository.Query<Feedback>();
        return ApiResponse<PaginatedResponse<FeedbackDto>>.Ok(
            await ReadAsync(filter.Pending ? found.Pending().OldestFirst() : found.LatestFirst(), filter, ct));
    }

    public async Task<FeedbackToDoDto> ListToDoAsync(int count, CancellationToken ct)
    {
        if (!currentUser.Has(Permission.RecordFeedback))
        {
            return new FeedbackToDoDto(0, []);
        }

        var page = await ReadAsync(Repository.Query<Feedback>().Pending().OldestFirst(), new PageRequest(0, count), ct);
        return new FeedbackToDoDto(page.Meta.Total, page.Data);
    }

    public async Task<ApiResponse<IReadOnlyList<FeedbackDto>>> ListAsync(Guid caseId, CancellationToken ct)
    {
        if (!await Repository.Query<Case>().AnyAsync(c => c.Id == caseId, ct))
        {
            return ApiResponse<IReadOnlyList<FeedbackDto>>.Fail(CaseErrorCodes.NotFound);
        }

        var feedbacks = await Repository.Query<Feedback>()
            .Where(f => f.CaseId == caseId)
            .LatestFirst()
            .Select(FeedbackExtensions.ToDto(Repository.Query<User>()))
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<FeedbackDto>>.Ok(feedbacks.ConvertAll(Protect));
    }

    public async Task<ApiResponse<FeedbackDto>> RecordAsync(Guid caseId, RecordFeedbackRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Channel is FeedbackChannel.PublicForm or FeedbackChannel.Match || Text.TrimToNull(request.Summary) is not { } summary)
        {
            return Fail(CommonErrorCodes.InvalidRequest);
        }

        if (request.Id is { } known && await FindAsync(known, ct) is { } existing)
        {
            return ApiResponse<FeedbackDto>.Ok(existing);
        }

        if (!await Repository.Query<Case>().AnyAsync(c => c.Id == caseId, ct))
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        var feedback = new Feedback
        {
            Id = request.Id is { } id && id != Guid.Empty ? id : Guid.CreateVersion7(),
            CaseId = caseId,
            Channel = request.Channel,
            Summary = summary,
            FollowUp = request.FollowUp,
            CallerName = Text.TrimToNull(request.CallerName),
            CallerPhone = PhoneNumbers.Normalize(request.CallerPhone),
        };
        Repository.Add(feedback);
        return await FinishAsync(feedback.Id, ct);
    }

    public async Task<ApiResponse<FeedbackDto>> HandleAsync(Guid id, HandleFeedbackRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Status == FeedbackStatus.New)
        {
            return Fail(CommonErrorCodes.InvalidRequest);
        }

        if (await Repository.Track<Feedback>().SingleOrDefaultAsync(f => f.Id == id, ct) is not { } feedback)
        {
            return Fail(FeedbackErrorCodes.NotFound);
        }

        feedback.FollowUp = request.FollowUp;
        feedback.Status = request.Status;
        feedback.Note = Text.TrimToNull(request.Note);

        // Demande renvoyée après une réponse perdue : elle a déjà abouti, ce n'est pas un conflit.
        if (Repository.HasChanges(feedback))
        {
            Repository.ExpectVersion(feedback, request.Version);
        }

        return await FinishAsync(id, ct);
    }

    public async Task<ApiResponse<CallerContactDto>> ViewContactAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Query<Feedback>()
                .Where(f => f.Id == id)
                .Select(f => new { f.EstablishmentId, f.CallerName, f.CallerPhone })
                .SingleOrDefaultAsync(ct) is not { } found)
        {
            return ApiResponse<CallerContactDto>.Fail(FeedbackErrorCodes.NotFound);
        }

        Repository.Add(new AuditLogEntry
        {
            OccurredAt = clock.GetUtcNow(),
            ActorType = currentUser.ActorType,
            ActorId = currentUser.ActorId,
            EstablishmentId = found.EstablishmentId,
            EntityType = nameof(Feedback),
            EntityId = id,
            Action = AuditAction.ContactViewed,
            Changes = [],
        });

        // Sans trace, pas de coordonnées.
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<CallerContactDto>.Ok(new CallerContactDto(found.CallerName, found.CallerPhone))
            : ApiResponse<CallerContactDto>.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    private static ApiResponse<FeedbackDto> Fail(string code) => ApiResponse<FeedbackDto>.Fail(code);

    private async Task<PaginatedResponse<FeedbackDto>> ReadAsync(IQueryable<Feedback> feedbacks, PageRequest request, CancellationToken ct)
    {
        var page = await feedbacks.Select(FeedbackExtensions.ToDto(Repository.Query<User>())).PaginateAsync(request, ct);
        return page with { Data = [.. page.Data.Select(Protect)] };
    }

    /// <summary>Un visiteur écrit parfois son numéro dans le message : il suit la même règle que ses coordonnées.</summary>
    private FeedbackDto Protect(FeedbackDto feedback) => currentUser.Has(Permission.ViewCallerContacts)
        ? feedback
        : feedback with
        {
            Summary = ReleaseComposer.MaskPhoneNumbers(feedback.Summary),
            Note = feedback.Note is null ? null : ReleaseComposer.MaskPhoneNumbers(feedback.Note),
        };

    private async Task<FeedbackDto?> FindAsync(Guid id, CancellationToken ct)
        => await Repository.Query<Feedback>()
            .Where(f => f.Id == id)
            .Select(FeedbackExtensions.ToDto(Repository.Query<User>()))
            .SingleOrDefaultAsync(ct) is { } found ? Protect(found) : null;

    private async Task<ApiResponse<FeedbackDto>> FinishAsync(Guid id, CancellationToken ct)
        => await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<FeedbackDto>.Ok((await FindAsync(id, ct))!)
            : Fail(CommonErrorCodes.ConcurrentUpdate);
}
