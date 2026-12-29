namespace FamilyAlert.Entities.Extensions;

/// <summary>Motifs <c>ILIKE</c> construits à partir d'une saisie : <c>%</c> et <c>_</c> y sont des caractères ordinaires.</summary>
internal static class SearchPattern
{
    public const string Escape = "\\";

    public static string Contains(string text)
        => $"%{text.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
}
