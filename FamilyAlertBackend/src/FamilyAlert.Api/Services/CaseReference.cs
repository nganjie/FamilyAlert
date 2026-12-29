using System.Globalization;

namespace FamilyAlert.Api.Services;

/// <summary>Référence d'un dossier, par exemple <c>HL-2026-0142</c> (DA-03 §3.3).</summary>
public static class CaseReference
{
    private const int MaxInitials = 4;

    private static readonly HashSet<string> LinkWords = ["a", "au", "aux", "d", "de", "des", "du", "en", "et", "l", "la", "le", "les"];

    public static string Create(string establishmentName, int year, int number)
        => string.Create(CultureInfo.InvariantCulture, $"{InitialsOf(establishmentName)}-{year}-{number:D4}");

    /// <summary>Initiales des mots qui comptent, ou début du nom s'il n'a qu'un mot.</summary>
    private static string InitialsOf(string name)
    {
        var words = TextNormalizer.Simplify(name).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !LinkWords.Contains(w)).ToList();
        var initials = words.Count switch
        {
            0 => "FA",
            1 => words[0][..Math.Min(words[0].Length, 3)],
            _ => string.Concat(words.Take(MaxInitials).Select(w => w[0])),
        };
        return initials.ToUpperInvariant();
    }
}
