using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

/// <summary>Ne lit que des nombres : aucun contenu de dossier ne sort d'un établissement.</summary>
public sealed class PlatformStatisticsService(IRepository repository, TimeProvider clock)
    : BaseRepository(repository), IPlatformStatisticsService
{
    public async Task<ApiResponse<PlatformStatisticsDto>> GetAsync(StatisticsPeriod period, CancellationToken ct)
    {
        var range = ReportingPeriod.Create(period, CameroonTime.Today(clock));
        var since = range.Since;
        var establishments = await Repository.Query<Establishment>()
            .GroupBy(e => e.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count, ct);
        var closed = Repository.QueryAcrossEstablishments<Case>().Where(c => c.Stage == CaseStage.Closed && c.StageChangedAt >= since);
        var closings = Repository.QueryAcrossEstablishments<CaseEvent>().Where(e => e.Kind == CaseEventKind.Closed);
        var counters = Repository.QueryAcrossEstablishments<PageCounter>().Where(c => c.Day >= range.From);

        return ApiResponse<PlatformStatisticsDto>.Ok(new PlatformStatisticsDto(
            range.From,
            establishments.GetValueOrDefault(EstablishmentStatus.Active),
            establishments.GetValueOrDefault(EstablishmentStatus.Pending),
            establishments.GetValueOrDefault(EstablishmentStatus.Suspended),
            await Repository.QueryAcrossEstablishments<ReleaseVersion>().VisibleToPublic().CountAsync(ct),
            await Repository.QueryAcrossEstablishments<Case>().CountAsync(c => c.Releases.Min(v => v.PublishedAt) >= since, ct),
            await closed.CountAsync(ct),
            await closed.CountAsync(
                c => closings.Where(e => e.CaseId == c.Id).OrderByDescending(e => e.CreatedAt).Select(e => e.ClosureReason).First()
                    == ClosureReason.RelativesFound,
                ct),
            await Repository.QueryAcrossEstablishments<Feedback>().CountAsync(f => f.CreatedAt >= since, ct),
            new AudienceDto(
                await counters.Where(c => c.Kind == PageCountKind.View).SumAsync(c => c.Count, ct),
                await counters.Where(c => c.Kind != PageCountKind.View).SumAsync(c => c.Count, ct))));
    }
}
