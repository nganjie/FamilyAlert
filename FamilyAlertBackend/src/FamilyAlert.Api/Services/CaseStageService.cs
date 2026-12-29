using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class CaseStageService(IRepository repository, ICurrentUserService currentUser, ICaseService cases, TimeProvider clock)
    : BaseRepository(repository), ICaseStageService
{
    public async Task<ApiResponse<CaseDetailDto>> CloseAsync(Guid id, CloseCaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var comment = Text.TrimToNull(request.Comment);
        if (request.Reason == ClosureReason.Other && comment is null)
        {
            return Fail(CaseErrorCodes.CommentRequired);
        }

        var reasons = await Repository.Query<Case>().Where(c => c.Id == id).Select(c => c.CaseType.ClosureReasons).SingleOrDefaultAsync(ct);
        if (reasons is not null && request.Reason != ClosureReason.Other && !reasons.Contains(request.Reason))
        {
            return Fail(CommonErrorCodes.InvalidRequest);
        }

        return await ChangeAsync(id, CaseEventKind.Closed, request.Reason, comment, ct);
    }

    public Task<ApiResponse<CaseDetailDto>> ReopenAsync(Guid id, CancellationToken ct)
        => ChangeAsync(id, CaseEventKind.Reopened, reason: null, comment: null, ct);

    public async Task<ApiResponse<CaseDetailDto>> SuspendAsync(Guid id, SuspendCaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Text.TrimToNull(request.Comment) is { } comment
            ? await ChangeAsync(id, CaseEventKind.Suspended, reason: null, comment, ct)
            : Fail(CaseErrorCodes.CommentRequired);
    }

    public Task<ApiResponse<CaseDetailDto>> ResumeAsync(Guid id, CancellationToken ct)
        => ChangeAsync(id, CaseEventKind.Resumed, reason: null, comment: null, ct);

    public async Task<ApiResponse> ConfirmCurrentAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Track<Case>().SingleOrDefaultAsync(c => c.Id == id, ct) is not { } confirmed)
        {
            return ApiResponse.Fail(CaseErrorCodes.NotFound);
        }

        if (confirmed.Stage != CaseStage.Active
            || !await Repository.Query<ReleaseVersion>().AnyAsync(v => v.CaseId == id && v.Status == ReleaseStatus.Published, ct))
        {
            return ApiResponse.Fail(CaseErrorCodes.NotOnline);
        }

        confirmed.CheckedAt = clock.GetUtcNow();
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    private static ApiResponse<CaseDetailDto> Fail(string code) => ApiResponse<CaseDetailDto>.Fail(code);

    private static bool IsAllowed(CaseStage from, CaseEventKind kind) => kind switch
    {
        CaseEventKind.Closed => from != CaseStage.Closed,
        CaseEventKind.Reopened => from == CaseStage.Closed,
        CaseEventKind.Suspended => from == CaseStage.Active,
        _ => from == CaseStage.Suspended,
    };

    private async Task<ApiResponse<CaseDetailDto>> ChangeAsync(
        Guid id, CaseEventKind kind, ClosureReason? reason, string? comment, CancellationToken ct)
    {
        if (await Repository.Track<Case>().SingleOrDefaultAsync(c => c.Id == id, ct) is not { } changed)
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        if (!IsAllowed(changed.Stage, kind))
        {
            // Demande renvoyée après une réponse perdue : elle a déjà abouti.
            var last = await Repository.Query<CaseEvent>().Where(e => e.CaseId == id).OrderByDescending(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            var isRepeated = last?.Kind == kind
                && last.CreatedBy == currentUser.AccountId
                && last.ClosureReason == reason
                && last.Comment == comment;
            return isRepeated ? await cases.GetAsync(id, ct) : Fail(CaseErrorCodes.StageChanged);
        }

        var now = clock.GetUtcNow();
        changed.Stage = kind switch
        {
            CaseEventKind.Closed => CaseStage.Closed,
            CaseEventKind.Suspended => CaseStage.Suspended,
            _ => CaseStage.Active,
        };
        changed.StageChangedAt = now;
        Repository.Add(new CaseEvent { CaseId = id, Kind = kind, ClosureReason = reason, Comment = comment });
        if (kind == CaseEventKind.Closed)
        {
            await EndReleasesAsync(id, now, ct);
        }

        // Les jetons de version du dossier et de l'avis départagent une clôture et une autre action simultanée.
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? await cases.GetAsync(id, ct) : Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    private async Task EndReleasesAsync(Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var releases = await Repository.Track<ReleaseVersion>()
            .Where(v => v.CaseId == id
                && (v.Status == ReleaseStatus.PendingApproval || v.Status == ReleaseStatus.Approved || v.Status == ReleaseStatus.Published))
            .ToListAsync(ct);
        foreach (var release in releases)
        {
            if (release.Status == ReleaseStatus.Published)
            {
                release.Withdraw(WithdrawalReason.CaseClosed, comment: null, now, currentUser.AccountId);
            }
            else
            {
                release.Status = ReleaseStatus.Recalled;
            }
        }
    }
}
