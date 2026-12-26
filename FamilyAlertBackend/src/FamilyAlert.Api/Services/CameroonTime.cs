namespace FamilyAlert.Api.Services;

/// <summary>Date vécue par les établissements : UTC+1 toute l'année.</summary>
internal static class CameroonTime
{
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(1));
}
