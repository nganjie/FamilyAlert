using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class NotificationService(
    IRepository repository,
    ICurrentUserService currentUser,
    NotificationSignal signal,
    IOptions<NotificationOptions> options,
    TimeProvider clock)
    : BaseRepository(repository), INotificationService
{
    /// <summary>Une vague de messages sur un avis ne doit pas remplir les boîtes ; « À faire » les montre tous.</summary>
    private static readonly TimeSpan FeedbackPause = TimeSpan.FromMinutes(15);

    public async Task PrepareSubmittedAsync(ReleaseVersion release, CancellationToken ct)
    {
        var approvers = await FindAsync(Permission.ApproveReleases, ct);
        Add(release, NotificationSubject.ReleaseSubmitted, approvers, TimeSpan.Zero);
        Add(release, NotificationSubject.ReleaseReminder, approvers, TimeSpan.FromMinutes(options.Value.ReminderMinutes));
    }

    public async Task PrepareDecidedAsync(ReleaseVersion release, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(release);
        var isApproved = release.Status == ReleaseStatus.Approved;
        IEnumerable<Guid> recipients = isApproved ? await FindAsync(Permission.PublishReleases, ct) : [];
        if (release.CreatedBy is { } author)
        {
            recipients = recipients.Append(author);
        }

        Add(release, isApproved ? NotificationSubject.ReleaseApproved : NotificationSubject.ReleaseReturned, recipients, TimeSpan.Zero);
    }

    public async Task PrepareFeedbackAsync(Feedback feedback, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        var now = clock.GetUtcNow();
        var since = now - FeedbackPause;
        if (await Repository.Query<Notification>().AnyAsync(
                n => n.CaseId == feedback.CaseId && n.Subject == NotificationSubject.FeedbackReceived && n.CreatedAt > since, ct))
        {
            return;
        }

        Repository.AddRange((await FindAsync(Permission.RecordFeedback, ct)).Select(id => new Notification
        {
            Subject = NotificationSubject.FeedbackReceived,
            RecipientId = id,
            CaseId = feedback.CaseId,
            FeedbackId = feedback.Id,
            NextAttemptAt = now,
        }));
    }

    public async Task PrepareMatchAsync(MatchProposal proposal, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var now = clock.GetUtcNow();
        Repository.AddRange((await FindAsync(Permission.ReviewMatches, ct)).Select(id => new Notification
        {
            Subject = NotificationSubject.MatchProposed,
            RecipientId = id,
            CaseId = proposal.CaseId,
            MatchProposalId = proposal.Id,
            NextAttemptAt = now,
        }));
    }

    public void SendSoon() => signal.Raise();

    private Task<List<Guid>> FindAsync(Permission permission, CancellationToken ct)
        => Repository.Query<User>().AllowedTo(permission).Select(u => u.Id).ToListAsync(ct);

    /// <summary>Personne n'est prévenu de sa propre action.</summary>
    private void Add(ReleaseVersion release, NotificationSubject subject, IEnumerable<Guid> recipients, TimeSpan delay)
    {
        var at = clock.GetUtcNow() + delay;
        Repository.AddRange(recipients.Distinct().Where(id => id != currentUser.ActorId).Select(id => new Notification
        {
            Subject = subject,
            RecipientId = id,
            CaseId = release.CaseId,
            ReleaseId = release.Id,
            NextAttemptAt = at,
        }));
    }
}
