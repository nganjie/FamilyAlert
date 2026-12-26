using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

internal static class MatchingRules
{
    /// <summary>Réglages du superadmin, ou ceux fournis.</summary>
    public static async Task<MatchingSettingsDto> ReadAsync(IRepository repository, CancellationToken ct)
        => await repository.Query<MatchingSettings>()
            .Select(s => new MatchingSettingsDto(s.Threshold, s.ProposalsPerAnalysis, s.AnalysisDays))
            .SingleOrDefaultAsync(ct) ?? MatchingSettings.Default;

    /// <summary>La première analyse est immédiate, et les suivantes vont dans l'ordre.</summary>
    public static bool IsValid(MatchingSettingsDto settings)
        => settings.AnalysisDays[0] == 0
            && settings.AnalysisDays[^1] <= SearchLimits.MaxDays
            && settings.AnalysisDays.Zip(settings.AnalysisDays.Skip(1)).All(pair => pair.First < pair.Second);
}
