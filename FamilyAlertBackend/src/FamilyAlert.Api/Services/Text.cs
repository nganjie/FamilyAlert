namespace FamilyAlert.Api.Services;

internal static class Text
{
    public static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
