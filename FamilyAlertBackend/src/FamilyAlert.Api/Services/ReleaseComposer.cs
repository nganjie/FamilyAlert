using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>
/// Compose le texte d'un communiqué à partir d'un modèle. <c>{repère}</c> est remplacé par l'information ;
/// un passage <c>[entre crochets]</c> disparaît si l'une de ses informations manque.
/// Seul endroit qui compose ce texte : l'aperçu, la version validée et la publication sont donc identiques.
/// </summary>
public static partial class ReleaseComposer
{
    /// <summary>Marque la place d'un passage retiré. PostgreSQL refuse ce caractère : aucune saisie ne peut le contenir.</summary>
    private const char Removed = '\0';

    /// <summary>Remplace, dans un brouillon, une information attendue et pas encore saisie.</summary>
    private const string Missing = "…";

    /// <summary>À appeler sur un modèle sans <see cref="TemplateProblemKind.UnbalancedBrackets"/>.</summary>
    public static string Compose(string template, PersonValues person) => Compose(template, person, string.Empty);

    /// <summary>Comme <see cref="Compose(string, PersonValues)"/>, pour une fiche en cours de saisie : les trous restent visibles.</summary>
    public static string ComposeDraft(string template, PersonValues person) => Compose(template, person, Missing);

    public static bool ContainsPhoneNumber(string text) => PhoneNumber().IsMatch(text);

    public static string MaskPhoneNumbers(string text) => PhoneNumber().Replace(text, "••• ");

    private static string Compose(string template, PersonValues person, string missing)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(person);
        var text = string.Empty;
        foreach (var part in Parse(template))
        {
            var (next, isComplete) = Append(text, part.Text, person, missing);
            text = part.IsOptional && !isComplete ? text + Removed : next;
        }

        return Clean(text);
    }

    /// <summary>Ce qui empêche d'utiliser ce modèle avec ces champs.</summary>
    public static IReadOnlyList<TemplateProblem> Check(
        string template, IReadOnlyCollection<DictionaryField> fields, IReadOnlyCollection<DictionaryField> requiredFields)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(requiredFields);
        var problems = new List<TemplateProblem>();
        if (!IsBalanced(template))
        {
            problems.Add(new TemplateProblem(TemplateProblemKind.UnbalancedBrackets, null));
            return problems;
        }

        if (PhoneNumber().Match(template) is { Success: true } phone)
        {
            problems.Add(new TemplateProblem(TemplateProblemKind.PhoneNumber, phone.Value.Trim(' ', '.', '-')));
        }

        foreach (var part in Parse(template))
        {
            var tokens = TokenPattern().Matches(part.Text).Select(m => (Text: m.Value, Token: ReleaseTokens.Find(m.Groups[1].Value))).ToList();
            foreach (var (text, token) in tokens)
            {
                if (ProblemOf(token, part.IsOptional, fields, requiredFields) is { } kind)
                {
                    problems.Add(new TemplateProblem(kind, text));
                }
            }

            if (part.IsOptional && tokens.TrueForAll(t => t.Token is { IsAlwaysPresent: true }))
            {
                problems.Add(new TemplateProblem(TemplateProblemKind.BracketsWithoutToken, $"[{part.Text}]"));
            }
        }

        return [.. problems.Distinct()];
    }

    private static TemplateProblemKind? ProblemOf(
        ReleaseToken? token,
        bool isOptional,
        IReadOnlyCollection<DictionaryField> fields,
        IReadOnlyCollection<DictionaryField> requiredFields)
    {
        if (token is null)
        {
            return TemplateProblemKind.UnknownToken;
        }

        if (!fields.Contains(token.Field))
        {
            return TemplateProblemKind.FieldNotSelected;
        }

        return isOptional || token.IsAlwaysPresent || requiredFields.Contains(token.Field)
            ? null
            : TemplateProblemKind.OptionalOutsideBrackets;
    }

    private static bool IsBalanced(string template)
    {
        var isInBrackets = false;
        var isInBraces = false;
        foreach (var c in template)
        {
            switch (c)
            {
                case '[' when !isInBrackets && !isInBraces:
                    isInBrackets = true;
                    break;
                case ']' when isInBrackets && !isInBraces:
                    isInBrackets = false;
                    break;
                case '{' when !isInBraces:
                    isInBraces = true;
                    break;
                case '}' when isInBraces:
                    isInBraces = false;
                    break;
                case '[' or ']' or '{' or '}':
                    return false;
                default:
                    break;
            }
        }

        return !isInBrackets && !isInBraces;
    }

    private static IEnumerable<(string Text, bool IsOptional)> Parse(string template)
        => PartPattern().Matches(template.ReplaceLineEndings("\n"))
            .Select(m => m.Value.StartsWith('[') ? (m.Value[1..^1], true) : (m.Value, false));

    private static (string Text, bool IsComplete) Append(string text, string part, PersonValues person, string missing)
    {
        var position = 0;
        var isComplete = true;
        foreach (Match match in TokenPattern().Matches(part))
        {
            text += part[position..match.Index];
            position = match.Index + match.Length;
            var token = ReleaseTokens.Find(match.Groups[1].Value);
            var value = token is null ? match.Value : token.Read(person);
            isComplete &= value is not null && (value.Length > 0 || token!.IsAlwaysPresent);
            text = Join(text, value ?? missing);
        }

        return (text + part[position..], isComplete);
    }

    private static string Join(string text, string value)
    {
        if (value.Length == 0)
        {
            return text;
        }

        if (StartsSentence(text))
        {
            return text + char.ToUpperInvariant(value[0]) + value[1..];
        }

        return EndsWithDe().IsMatch(text) && StartsWithVowel(value) ? $"{text[..^2]}'{value}" : text + value;
    }

    private static bool StartsSentence(string text)
    {
        var before = text.TrimEnd(' ', Removed);
        return before.Length == 0 || before[^1] is '.' or '!' or '?' or '\n';
    }

    private static bool StartsWithVowel(string value)
        => "aeiouy".Contains(char.ToLowerInvariant(value[..1].Normalize(NormalizationForm.FormD)[0]), StringComparison.Ordinal);

    /// <summary>Retire les lignes et les espaces laissés par les passages disparus.</summary>
    private static string Clean(string text)
    {
        var lines = text.Split('\n').Where(l => !l.Contains(Removed, StringComparison.Ordinal) || l.Trim(' ', Removed).Length > 0);
        return SpaceBeforeRemoved().Replace(string.Join('\n', lines), string.Empty)
            .Replace(Removed.ToString(CultureInfo.InvariantCulture), string.Empty, StringComparison.Ordinal)
            .Trim();
    }

    [GeneratedRegex(@"\[[^\]]*\]|[^\[]+")]
    private static partial Regex PartPattern();

    [GeneratedRegex(@"\{([^{}]*)\}")]
    private static partial Regex TokenPattern();

    [GeneratedRegex(@"(?<![\p{L}\d])[dD]e $")]
    private static partial Regex EndsWithDe();

    [GeneratedRegex(@" \0+(?=[ .,\n]|$)")]
    private static partial Regex SpaceBeforeRemoved();

    /// <summary>Neuf chiffres ou plus, avec ou sans séparateurs. Le contact publié vient des réglages (DA-03 §7).</summary>
    [GeneratedRegex(@"\+?(?:\d[ .\-]?){9,}")]
    private static partial Regex PhoneNumber();
}
