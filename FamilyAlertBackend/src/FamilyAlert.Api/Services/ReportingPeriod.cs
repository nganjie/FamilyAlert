using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Jours couverts par une période, découpés pour un graphique : 30 jours, 13 semaines ou 12 mois.</summary>
internal sealed record ReportingPeriod(DateOnly From, DateTimeOffset Since, IReadOnlyList<DateOnly> Starts)
{
    public static ReportingPeriod Create(StatisticsPeriod period, DateOnly today)
    {
        var month = new DateOnly(today.Year, today.Month, 1);
        IReadOnlyList<DateOnly> starts = period switch
        {
            StatisticsPeriod.Month => [.. Enumerable.Range(0, 30).Select(i => today.AddDays(i - 29))],
            StatisticsPeriod.Quarter => [.. Enumerable.Range(0, 13).Select(i => today.AddDays((7 * i) - 90))],
            _ => [.. Enumerable.Range(0, 12).Select(i => month.AddMonths(i - 11))],
        };
        return new ReportingPeriod(starts[0], CameroonTime.StartOf(starts[0]), starts);
    }

    /// <summary>Début de la tranche qui contient ce jour.</summary>
    public DateOnly StartOf(DateOnly day) => Starts.Last(s => s <= day);
}
