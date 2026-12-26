using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class SearchMessageSender(IRepository repository, ISmsSender sms, IOptions<SiteOptions> site, TimeProvider clock)
    : BaseRepository(repository), ISearchMessageSender
{
    private const int BatchSize = 100;

    public async Task SendDueAsync(CancellationToken ct)
    {
        if (!sms.IsAvailable)
        {
            return;
        }

        List<Guid> batch;
        do
        {
            var now = clock.GetUtcNow();
            batch = await Repository.Query<SearchMessage>()
                .Where(m => m.State == NotificationState.Pending && m.NextAttemptAt <= now)
                .OrderBy(m => m.NextAttemptAt)
                .ThenBy(m => m.Id)
                .Select(m => m.Id)
                .Take(BatchSize)
                .ToListAsync(ct);
            foreach (var id in batch)
            {
                await SendAsync(id, ct);
            }
        }
        while (batch.Count == BatchSize);
    }

    private static bool IsStillTrue(SearchMessageSubject subject, SearchStatus status) => subject switch
    {
        SearchMessageSubject.Exhausted => status == SearchStatus.Exhausted,
        SearchMessageSubject.Disabled => status == SearchStatus.Disabled,
        _ => status == SearchStatus.Active,
    };

    private async Task SendAsync(Guid id, CancellationToken ct)
    {
        var message = await Repository.Track<SearchMessage>().Include(m => m.SearchRequest).SingleAsync(m => m.Id == id, ct);
        var search = message.SearchRequest;
        if (search.RequesterPhone is not { } phone || !IsStillTrue(message.Subject, search.Status))
        {
            message.State = NotificationState.Skipped;
            await Repository.SaveAsync(ct);
            return;
        }

        // L'essai est compté avant l'envoi, comme pour les e-mails.
        var isLastAttempt = RetryDelays.IsLast(message.Attempts);
        message.NextAttemptAt = clock.GetUtcNow() + RetryDelays.After(message.Attempts);
        message.Attempts++;
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return;
        }

        var link = $"{site.Value.BaseUrl.TrimEnd('/')}/ma-recherche/{search.TrackingCode}";
        var text = message.Subject switch
        {
            SearchMessageSubject.Confirmed => SmsTexts.Confirmed(search.Reference!, link),
            SearchMessageSubject.EndingSoon => SmsTexts.EndingSoon(search.Reference!, link),
            SearchMessageSubject.Exhausted => SmsTexts.Exhausted(search.Reference!, link),
            _ => SmsTexts.Disabled(search.Reference!),
        };
        var isSent = await sms.SendAsync(phone, text, ct);
        if (isSent || isLastAttempt)
        {
            message.State = isSent ? NotificationState.Sent : NotificationState.Failed;
            await Repository.SaveAsync(ct);
        }
    }
}
