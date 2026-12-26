using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class NotificationSender(
    IRepository repository, IEstablishmentScope scope, IEmailSender email, IOptions<SiteOptions> site, TimeProvider clock)
    : BaseRepository(repository), INotificationSender
{
    private const int BatchSize = 100;

    private readonly string baseUrl = site.Value.BaseUrl.TrimEnd('/');

    public async Task SendDueAsync(CancellationToken ct)
    {
        List<Due> batch;
        do
        {
            var now = clock.GetUtcNow();
            batch = await Repository.QueryAcrossEstablishments<Notification>()
                .Where(n => n.State == NotificationState.Pending && n.NextAttemptAt <= now)
                .OrderBy(n => n.NextAttemptAt)
                .ThenBy(n => n.Id)
                .Select(n => new Due(n.Id, n.EstablishmentId))
                .Take(BatchSize)
                .ToListAsync(ct);
            foreach (var due in batch)
            {
                await scope.RunAsync(due.EstablishmentId, () => SendAsync(due.Id, ct));
            }
        }
        while (batch.Count == BatchSize);
    }

    private static bool IsStillTrue(NotificationSubject subject, Facts facts) => subject switch
    {
        NotificationSubject.FeedbackReceived => facts.FeedbackStatus == FeedbackStatus.New,
        NotificationSubject.MatchProposed => facts.IsMatchWaiting,
        _ when facts.Stage != CaseStage.Active => false,
        NotificationSubject.ReleaseApproved => facts.Status == ReleaseStatus.Approved,
        NotificationSubject.ReleaseReturned => facts.Status == ReleaseStatus.NeedsCorrection,
        _ => facts.Status == ReleaseStatus.PendingApproval,
    };

    private async Task<bool> SendAsync(Guid id, CancellationToken ct)
    {
        var notification = await Repository.Track<Notification>().SingleAsync(n => n.Id == id, ct);
        var facts = await Repository.Query<Notification>()
            .Where(n => n.Id == id)
            .Select(n => new Facts(
                n.Recipient.Account.Email,
                n.Recipient.Account.DisabledAt == null
                    && n.Establishment.Status == EstablishmentStatus.Active
                    && n.Recipient.Roles.Any(r => r.Role.IsActive && r.Role.Permissions.Contains(Permission.ReadCases)),
                (ReleaseStatus?)n.Release!.Status,
                n.Release.CorrectionReason,
                (FeedbackStatus?)n.Feedback!.Status,
                n.MatchProposal != null
                    && n.MatchProposal.Status == MatchStatus.Proposed
                    && n.MatchProposal.SearchRequest.Status == SearchStatus.Active
                    && n.Case.Stage != CaseStage.Closed,
                (int?)n.MatchProposal!.Score,
                n.Case.Stage,
                n.Case.CaseType.Name,
                n.Case.Reference))
            .SingleAsync(ct);
        if (!facts.CanReceive || !IsStillTrue(notification.Subject, facts))
        {
            notification.State = NotificationState.Skipped;
            return await Repository.SaveAsync(ct) == SaveOutcome.Saved;
        }

        // L'essai est compté avant l'envoi : un arrêt au mauvais moment ne provoque pas un envoi sans fin,
        // et deux instances ne prennent pas la même notification.
        var isLastAttempt = RetryDelays.IsLast(notification.Attempts);
        notification.NextAttemptAt = clock.GetUtcNow() + RetryDelays.After(notification.Attempts);
        notification.Attempts++;
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return false;
        }

        var isSent = await email.SendAsync(Compose(notification, facts), ct);
        if (isSent || isLastAttempt)
        {
            notification.State = isSent ? NotificationState.Sent : NotificationState.Failed;
            await Repository.SaveAsync(ct);
        }

        return isSent;
    }

    private EmailMessage Compose(Notification notification, Facts facts)
    {
        var link = $"{baseUrl}/espace/dossiers/{notification.CaseId}";
        return notification.Subject switch
        {
            NotificationSubject.ReleaseApproved => EmailTemplates.ReleaseApproved(facts.Email, facts.CaseType, facts.Reference, link),
            NotificationSubject.ReleaseReturned =>
                EmailTemplates.ReleaseReturned(facts.Email, facts.CaseType, facts.Reference, link, facts.Reason!.Value),
            NotificationSubject.FeedbackReceived => EmailTemplates.FeedbackReceived(facts.Email, facts.CaseType, facts.Reference, link),
            NotificationSubject.MatchProposed => EmailTemplates.MatchProposed(
                facts.Email, facts.CaseType, facts.Reference, $"{baseUrl}/espace/pistes/{notification.MatchProposalId}", facts.MatchScore!.Value),
            _ => EmailTemplates.ReleaseToApprove(
                facts.Email, facts.CaseType, facts.Reference, $"{link}/valider", notification.Subject == NotificationSubject.ReleaseReminder),
        };
    }

    private sealed record Due(Guid Id, Guid EstablishmentId);

    private sealed record Facts(
        string Email,
        bool CanReceive,
        ReleaseStatus? Status,
        CorrectionReason? Reason,
        FeedbackStatus? FeedbackStatus,
        bool IsMatchWaiting,
        int? MatchScore,
        CaseStage Stage,
        string CaseType,
        string Reference);
}
