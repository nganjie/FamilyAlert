using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class ReleaseReviewService(
    IRepository repository, ICurrentUserService currentUser, ICaseService cases, INotificationService notifications, TimeProvider clock)
    : BaseRepository(repository), IReleaseReviewService
{
    public Task<ApiResponse<CaseDetailDto>> ApproveAsync(Guid caseId, int number, CancellationToken ct)
        => DecideAsync(caseId, number, ReleaseStatus.Approved, reason: null, comment: null, ct);

    public async Task<ApiResponse<CaseDetailDto>> ReturnAsync(Guid caseId, int number, ReturnReleaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var comment = Text.TrimToNull(request.Comment);
        return request.Reason == CorrectionReason.Other && comment is null
            ? Fail(CaseErrorCodes.CommentRequired)
            : await DecideAsync(caseId, number, ReleaseStatus.NeedsCorrection, request.Reason, comment, ct);
    }

    private static ApiResponse<CaseDetailDto> Fail(string code) => ApiResponse<CaseDetailDto>.Fail(code);

    private async Task<ApiResponse<CaseDetailDto>> DecideAsync(
        Guid caseId, int number, ReleaseStatus status, CorrectionReason? reason, string? comment, CancellationToken ct)
    {
        if (await Repository.Track<ReleaseVersion>().SingleOrDefaultAsync(v => v.CaseId == caseId && v.Number == number, ct) is not { } release)
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        if (release.Status != ReleaseStatus.PendingApproval)
        {
            // Demande renvoyée après une réponse perdue : elle a déjà abouti.
            var isRepeated = release.Status == status
                && release.DecidedBy == currentUser.AccountId
                && release.CorrectionReason == reason
                && release.CorrectionComment == comment;
            return isRepeated ? await cases.GetAsync(caseId, ct) : Fail(CaseErrorCodes.AlreadyDecided);
        }

        if (await Repository.Query<Case>().AnyAsync(c => c.Id == caseId && c.Stage != CaseStage.Active, ct))
        {
            return Fail(CaseErrorCodes.NotActive);
        }

        var isOwn = release.CreatedBy == currentUser.AccountId;
        if (isOwn && !await Repository.Query<Establishment>().AnyAsync(e => e.Id == currentUser.EstablishmentId && e.AllowsSelfApproval, ct))
        {
            return Fail(CaseErrorCodes.OwnRelease);
        }

        release.Status = status;
        release.DecidedAt = clock.GetUtcNow();
        release.DecidedBy = currentUser.AccountId;
        release.CorrectionReason = reason;
        release.CorrectionComment = comment;
        release.IsSelfApproved = isOwn && status == ReleaseStatus.Approved;
        await notifications.PrepareDecidedAsync(release, ct);

        // Le jeton de version départage deux décisions, ou une décision et une reprise.
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return Fail(CaseErrorCodes.AlreadyDecided);
        }

        notifications.SendSoon();
        return await cases.GetAsync(caseId, ct);
    }
}
