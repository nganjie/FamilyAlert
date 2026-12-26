using System.Text;

namespace FamilyAlert.Api.Services;

/// <summary>Ressemblance entre deux noms : l'ordre des mots, les accents et une orthographe proche ne comptent pas.</summary>
public static class NameMatcher
{
    /// <summary>En dessous, deux mots sont deux noms différents.</summary>
    private const double SameWord = 0.85;

    private const double SameSound = 0.92;
    private const int MinLettersToCompare = 4;

    private static readonly (string From, string To)[] Sounds =
        [("ph", "f"), ("ou", "u"), ("oo", "u"), ("w", "u"), ("eau", "o"), ("au", "o"), ("qu", "k"), ("ch", "sh"), ("q", "k"), ("c", "k"), ("y", "i"), ("z", "s"), ("dj", "j")];

    /// <summary>De 0 à 1. Un prénom commun ne suffit pas quand le reste diffère.</summary>
    public static double Compare(string left, string right)
    {
        var a = Words(left);
        var b = Words(right);
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var (few, many) = a.Count <= b.Count ? (a, b) : (b, a);
        var coverage = 0.7 + (0.3 * few.Count / many.Count);
        var sum = 0.0;
        var remaining = new List<string>(many);
        foreach (var word in few)
        {
            var best = remaining.Select(other => (Other: other, Likeness: CompareWords(word, other))).MaxBy(x => x.Likeness);
            if (best.Likeness >= SameWord)
            {
                sum += best.Likeness;
                remaining.Remove(best.Other);
            }
        }

        return sum / few.Count * coverage;
    }

    /// <summary>Mots d'un nom, sans les initiales.</summary>
    public static List<string> Words(string text)
        => [.. TextNormalizer.Simplify(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 1)];

    public static bool IsSameWord(string a, string b) => CompareWords(a, b) >= SameWord;

    private static double CompareWords(string a, string b)
    {
        if (a == b)
        {
            return 1;
        }

        // Dans un mot très court, une lettre change tout.
        if (Math.Min(a.Length, b.Length) < MinLettersToCompare)
        {
            return 0;
        }

        return Sound(a) == Sound(b) ? SameSound : 1 - ((double)Distance(a, b) / Math.Max(a.Length, b.Length));
    }

    private static string Sound(string word)
    {
        foreach (var (from, to) in Sounds)
        {
            word = word.Replace(from, to, StringComparison.Ordinal);
        }

        var sound = new StringBuilder(word.Length);
        foreach (var letter in word)
        {
            // « h » muet et lettre doublée.
            if ((letter != 'h' || (sound.Length > 0 && sound[^1] == 's')) && (sound.Length == 0 || sound[^1] != letter))
            {
                sound.Append(letter);
            }
        }

        return sound.ToString().TrimEnd('e', 's', 't');
    }

    /// <summary>Nombre de lettres à changer, ajouter ou retirer.</summary>
    private static int Distance(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                current[j] = Math.Min(
                    Math.Min(current[j - 1], previous[j]) + 1,
                    previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            }

            previous = current;
        }

        return previous[b.Length];
    }
}
