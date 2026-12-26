using System.Globalization;
using System.Text;

namespace FamilyAlert.Api.Services;

internal static class TextNormalizer
{
    /// <summary>Minuscules sans accents, et un seul espace entre deux mots : pour comparer, jamais pour afficher.</summary>
    public static string Simplify(string text)
    {
        var letters = text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        return string.Join(' ', string.Concat(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
