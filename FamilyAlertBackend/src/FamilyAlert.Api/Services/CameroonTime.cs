using System.Globalization;

namespace FamilyAlert.Api.Services;

/// <summary>Date vécue par les établissements : UTC+1 toute l'année.</summary>
internal static class CameroonTime
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(1));

    /// <summary>Minuit de ce jour, en UTC.</summary>
    public static DateTimeOffset StartOf(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue).AddHours(-1), TimeSpan.Zero);

    /// <summary>Par exemple « 5 janvier 2026 ».</summary>
    public static string LongDate(DateTimeOffset at) => at.UtcDateTime.AddHours(1).ToString("d MMMM yyyy", French);
}
