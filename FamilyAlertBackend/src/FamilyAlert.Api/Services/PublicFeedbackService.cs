using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class PublicFeedbackService(
    IRepository repository, IEstablishmentScope scope, INotificationService notifications, TimeProvider clock)
    : BaseRepository(repository), IPublicFeedbackService
{
    /// <summary>Le même message du même numéro n'est enregistré qu'une fois pendant cette durée.</summary>
    private static readonly TimeSpan RepeatWindow = TimeSpan.FromDays(1);

    public async Task<ApiResponse> SendAsync(string code, PublicFeedbackRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Un robot reçoit la même réponse qu'une personne : il n'apprend pas qu'il a été reconnu.
        if (!string.IsNullOrEmpty(request.Website))
        {
            return ApiResponse.Ok();
        }

        if (!request.Consent)
        {
            return ApiResponse.Fail(FeedbackErrorCodes.ConsentRequired);
        }

        if (Text.TrimToNull(request.Message) is not { } message || Text.TrimToNull(request.Name) is not { } name)
        {
            return ApiResponse.Fail(CommonErrorCodes.InvalidRequest);
        }

        // Seul un avis que le public peut lire reçoit une information.
        if (await Repository.QueryAcrossEstablishments<ReleaseVersion>()
                .VisibleToPublic()
                .Where(v => v.Case.PublicCode == code)
                .Select(v => new { v.CaseId, v.EstablishmentId })
                .SingleOrDefaultAsync(ct) is not { } online)
        {
            return ApiResponse.Fail(ReleaseErrorCodes.NotOnline);
        }

        var phone = PhoneNumbers.Normalize(request.Phone)!;
        return await scope.RunAsync(online.EstablishmentId, async () =>
        {
            var now = clock.GetUtcNow();
            var since = now - RepeatWindow;
            if (await Repository.Query<Feedback>().AnyAsync(
                    f => f.CaseId == online.CaseId && f.CallerPhone == phone && f.Summary == message && f.CreatedAt > since, ct))
            {
                return ApiResponse.Ok();
            }

            var feedback = new Feedback
            {
                CaseId = online.CaseId,
                Channel = FeedbackChannel.PublicForm,
                Summary = message,
                CallerName = name,
                CallerPhone = phone,
                Relationship = request.Relationship,
                ConsentedAt = now,
            };
            Repository.Add(feedback);
            await notifications.PrepareFeedbackAsync(feedback, ct);
            if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
            {
                return ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
            }

            notifications.SendSoon();
            return ApiResponse.Ok();
        });
    }
}
