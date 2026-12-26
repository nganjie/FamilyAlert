using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class StatisticsService(IRepository repository, TimeProvider clock) : BaseRepository(repository), IStatisticsService
{
    private const int TopCount = 5;

    public async Task<ApiResponse<StatisticsDto>> GetAsync(StatisticsPeriod period, CancellationToken ct)
    {
        var range = ReportingPeriod.Create(period, CameroonTime.Today(clock));
        var since = range.Since;

        var published = await Repository.Query<Case>()
            .Select(c => new { c.CreatedAt, First = c.Releases.Min(v => v.PublishedAt) })
            .Where(c => c.First >= since)
            .ToListAsync(ct);
        var decided = await Repository.Query<ReleaseVersion>()
            .Where(v => v.DecidedAt >= since)
            .Select(v => new { v.CreatedAt, At = v.DecidedAt!.Value, IsReturned = v.CorrectionReason != null })
            .ToListAsync(ct);
        var feedback = await Repository.Query<Feedback>()
            .Where(f => f.CreatedAt >= since)
            .GroupBy(f => f.Channel == FeedbackChannel.PublicForm)
            .Select(g => new { IsFromForm = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var media = await Repository.Query<Publication>()
            .Where(p => p.Channel == Channel.Media
                && p.CreatedAt >= since
                && (p.State == DeliveryState.Done || p.State == DeliveryState.Failed))
            .GroupBy(p => p.State)
            .Select(g => new { State = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var days = await Repository.Query<PageCounter>()
            .Where(c => c.Day >= range.From)
            .GroupBy(c => new { c.Day, IsView = c.Kind == PageCountKind.View })
            .Select(g => new { g.Key.Day, g.Key.IsView, Count = g.Sum(c => c.Count) })
            .ToListAsync(ct);

        var views = days.Where(d => d.IsView).GroupBy(d => range.StartOf(d.Day)).ToDictionary(g => g.Key, g => g.Sum(d => d.Count));
        return ApiResponse<StatisticsDto>.Ok(new StatisticsDto(
            range.From,
            await Repository.Query<Case>().CountAsync(c => c.CreatedAt >= since, ct),
            published.Count,
            MedianHours(published.Select(c => c.First!.Value - c.CreatedAt)),
            decided.Count,
            MedianHours(decided.Select(v => v.At - v.CreatedAt)),
            decided.Count(v => v.IsReturned),
            await Repository.Query<Case>().CountAsync(
                c => c.Releases.Any(v => v.PublishedAt != null && (v.WithdrawnAt == null || v.WithdrawnAt >= since)), ct),
            feedback.Sum(f => f.Count),
            feedback.Where(f => f.IsFromForm).Sum(f => f.Count),
            media.Sum(m => m.Count),
            media.Where(m => m.State == DeliveryState.Failed).Sum(m => m.Count),
            new AudienceDto(views.Values.Sum(), days.Where(d => !d.IsView).Sum(d => d.Count)),
            [.. range.Starts.Select(s => new ViewsPointDto(s, views.GetValueOrDefault(s)))],
            await CountClosuresAsync(since, ct),
            await ListTopAsync(range.From, ct)));
    }

    private static double? MedianHours(IEnumerable<TimeSpan> durations)
    {
        var hours = durations.Select(d => d.TotalHours).Order().ToList();
        return hours.Count == 0 ? null : (hours[(hours.Count - 1) / 2] + hours[hours.Count / 2]) / 2;
    }

    /// <summary>Un dossier rouvert ne compte plus ; un dossier clôturé deux fois compte pour son dernier motif.</summary>
    private async Task<IReadOnlyList<ClosureCountDto>> CountClosuresAsync(DateTimeOffset since, CancellationToken ct)
    {
        var events = Repository.Query<CaseEvent>().Where(e => e.Kind == CaseEventKind.Closed);
        var reasons = await Repository.Query<Case>()
            .Where(c => c.Stage == CaseStage.Closed && c.StageChangedAt >= since)
            .Select(c => events.Where(e => e.CaseId == c.Id).OrderByDescending(e => e.CreatedAt).Select(e => e.ClosureReason).First())
            .ToListAsync(ct);
        return [.. reasons
            .GroupBy(r => r ?? ClosureReason.Other)
            .Select(g => new ClosureCountDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Reason)];
    }

    private async Task<IReadOnlyList<TopReleaseDto>> ListTopAsync(DateOnly from, CancellationToken ct)
        => await Repository.Query<PageCounter>()
            .Where(c => c.Day >= from)
            .GroupBy(c => new { c.CaseId, c.Case.Reference })
            .Select(g => new
            {
                g.Key.CaseId,
                g.Key.Reference,
                Views = g.Sum(c => c.Kind == PageCountKind.View ? c.Count : 0),
                Shares = g.Sum(c => c.Kind == PageCountKind.View ? 0 : c.Count),
            })
            .OrderByDescending(t => t.Views)
            .ThenByDescending(t => t.Shares)
            .ThenBy(t => t.Reference)
            .Take(TopCount)
            .Select(t => new TopReleaseDto(t.CaseId, t.Reference, t.Views, t.Shares))
            .ToListAsync(ct);
}
