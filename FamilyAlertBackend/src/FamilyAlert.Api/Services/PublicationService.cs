using System.Security.Cryptography;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class PublicationService(IRepository repository, ICurrentUserService currentUser, ICaseService cases, IChannelService channels, TimeProvider clock)
    : BaseRepository(repository), IPublicationService
{
    /// <summary>Sans lettre ni chiffre qui se confondent : l'adresse peut être recopiée depuis une affiche.</summary>
    private const string CodeLetters = "abcdefghjkmnpqrstuvwxyz23456789";
    private const int CodeLength = 10;

    public async Task<ApiResponse<CaseDetailDto>> PublishAsync(
        Guid caseId, int number, bool sendToMedia, CancellationToken ct)
    {
        var releases = await Repository.Track<ReleaseVersion>()
            .Where(v => v.CaseId == caseId && (v.Number == number || v.Status == ReleaseStatus.Published))
            .ToListAsync(ct);
        if (releases.Find(v => v.Number == number) is not { } release)
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        if (release.PublishedAt is not null)
        {
            // Demande renvoyée après une réponse perdue : elle a déjà abouti.
            return release.Status == ReleaseStatus.Published && release.PublishedBy == currentUser.AccountId
                ? await cases.GetAsync(caseId, ct)
                : Fail(CaseErrorCodes.AlreadyPublished);
        }

        var published = await Repository.Track<Case>().SingleAsync(c => c.Id == caseId, ct);
        if (published.Stage != CaseStage.Active)
        {
            return Fail(CaseErrorCodes.NotActive);
        }

        if (release.Status != ReleaseStatus.Approved || CaseReview.Fingerprint(release.Content) != release.Fingerprint)
        {
            return Fail(CaseErrorCodes.NotApproved);
        }

        var now = clock.GetUtcNow();
        if (releases.Find(v => v.Status == ReleaseStatus.Published) is { } previous)
        {
            previous.Withdraw(WithdrawalReason.Replaced, comment: null, now, currentUser.AccountId);
        }

        release.Status = ReleaseStatus.Published;
        release.PublishedAt = now;
        release.PublishedBy = currentUser.AccountId;
        release.SearchText = SearchText(release.Content);
        published.PublicCode ??= RandomNumberGenerator.GetString(CodeLetters, CodeLength);
        if (sendToMedia)
        {
            await channels.PrepareAllMediaAsync(release, ct);
        }

        // Le jeton de version départage deux publications, ou une publication et une reprise.
        if (await Repository.SaveAsync(ct) == SaveOutcome.Saved)
        {
            channels.SendSoon();
            return await cases.GetAsync(caseId, ct);
        }

        var saved = await Repository.Query<ReleaseVersion>()
            .Where(v => v.CaseId == caseId && v.Number == number)
            .Select(v => new { v.Status, v.PublishedAt })
            .SingleAsync(ct);
        if (saved.PublishedAt is not null)
        {
            return Fail(CaseErrorCodes.AlreadyPublished);
        }

        return Fail(saved.Status == ReleaseStatus.Approved ? CommonErrorCodes.ConcurrentUpdate : CaseErrorCodes.NotApproved);
    }

    public async Task<ApiResponse<CaseDetailDto>> WithdrawAsync(Guid caseId, int number, WithdrawReleaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var comment = Text.TrimToNull(request.Comment);
        if (request.Reason is WithdrawalReason.Replaced or WithdrawalReason.CaseClosed)
        {
            return Fail(CommonErrorCodes.InvalidRequest);
        }

        if (request.Reason == WithdrawalReason.Other && comment is null)
        {
            return Fail(CaseErrorCodes.CommentRequired);
        }

        if (await Repository.Track<ReleaseVersion>().SingleOrDefaultAsync(v => v.CaseId == caseId && v.Number == number, ct) is not { } release)
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        if (release.Status != ReleaseStatus.Published)
        {
            var isRepeated = release.WithdrawnBy == currentUser.AccountId
                && release.WithdrawalReason == request.Reason
                && release.WithdrawalComment == comment;
            return isRepeated ? await cases.GetAsync(caseId, ct) : Fail(CaseErrorCodes.NotOnline);
        }

        release.Withdraw(request.Reason, comment, clock.GetUtcNow(), currentUser.AccountId);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? await cases.GetAsync(caseId, ct) : Fail(CaseErrorCodes.NotOnline);
    }

    private static ApiResponse<CaseDetailDto> Fail(string code) => ApiResponse<CaseDetailDto>.Fail(code);

    private static string SearchText(ReleaseContent content) => TextNormalizer.Simplify(string.Join(
        ' ', content.Title, content.Body, content.Reference, content.EstablishmentName, content.EstablishmentCity));
}
