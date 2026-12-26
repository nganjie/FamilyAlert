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

    /// <summary>Attente avant chaque nouvel essai. Après le dernier, l'envoi est abandonné.</summary>
    private static readonly TimeSpan[] Delays =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(60)];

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
        var isLastAttempt = notification.Attempts == Delays.Length;
        notification.NextAttemptAt = clock.GetUtcNow() + Delays[Math.Min(notification.Attempts, Delays.Length - 1)];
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
        CaseStage Stage,
        string CaseType,
        string Reference);
}
