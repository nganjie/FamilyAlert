using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Ce que le moteur lit d'un dossier, et rien d'autre.</summary>
public sealed record ComparableCase(
    Guid Id,
    Guid EstablishmentId,
    CaseFamily Family,
    string? FullName,
    string? Nickname,
    Sex? Sex,
    int? AgeFrom,
    int? AgeTo,
    DateOnly? BirthDate,
    string? Origin,
    DateOnly? AdmissionDate,
    DateOnly? DeathOrDepositDate,
    string? DescriptiveSigns,
    string City,
    Region Region);

public sealed record MatchScore(int Score, IReadOnlyList<MatchCriterion> Criteria);

/// <summary>
/// Compare une personne recherchée et un dossier (DA-03 §11.4). Une information absente d'un côté ne compte pas, mais
/// le score reste rapporté à 60 points au moins : quelques indices communs à beaucoup de gens ne font pas une piste.
/// </summary>
public static class MatchScorer
{
    public const int MinimumBase = 60;

    private const int MaxAgeGap = 15;
    private const int DateTolerance = 3;
    private const double SimilarName = 0.6;

    /// <summary>Mots trop courants pour reconnaître quelqu'un.</summary>
    private static readonly HashSet<string> CommonWords =
    [
        "avec", "dans", "sans", "sous", "pour", "une", "des", "les", "aux", "sur", "par", "est", "son", "ses", "elle", "lui",
        "porte", "portait", "portant", "vetu", "vetue", "vetement", "vetements", "habit", "habits", "personne", "homme", "femme",
        "taille", "moyenne", "petit", "petite", "grand", "grande", "couleur", "visible", "signe", "signes", "peau", "environ",
        "main", "bras", "gauche", "droit", "droite", "cote",
    ];

    /// <returns>Rien si un critère écarte le dossier, ou si rien n'est comparable.</returns>
    public static MatchScore? Compare(SearchedPersonDto person, ComparableCase candidate, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(candidate);
        var criteria = new List<MatchCriterion>();
        if (!CompareSex(person, candidate, criteria)
            || !CompareSituation(person, candidate, criteria)
            || !CompareTiming(person, candidate, criteria)
            || !CompareAge(person, candidate, today, criteria))
        {
            return null;
        }

        CompareNames(person, candidate, criteria);
        ComparePlaces(person, candidate, criteria);
        CompareSigns(person, candidate, criteria);
        var points = criteria.Sum(c => c.Points);
        if (points == 0)
        {
            return null;
        }

        var score = (int)Math.Round(100.0 * points / Math.Max(criteria.Sum(c => c.MaxPoints), MinimumBase), MidpointRounding.AwayFromZero);
        return new MatchScore(score, [.. criteria.OrderBy(c => c.Kind)]);
    }

    /// <summary>De quoi atteindre un score utile : un nom, un surnom, ou l'âge avec un lieu.</summary>
    public static bool IsComparable(SearchedPersonDto person)
    {
        ArgumentNullException.ThrowIfNull(person);
        return (person.FullName ?? person.Nickname) is not null
            || (person.Age is not null && (person.Origin is not null || person.LastCity is not null || person.LastRegion is not null));
    }

    private static MatchCriterion Rate(MatchCriterionKind kind, int points, int max)
        => new(kind, points == max ? MatchResult.Match : points > 0 ? MatchResult.Partial : MatchResult.Different, points, max);

    private static bool CompareSex(SearchedPersonDto person, ComparableCase candidate, List<MatchCriterion> criteria)
    {
        if (person.Sex is null or Sex.Undetermined || candidate.Sex is null or Sex.Undetermined)
        {
            return true;
        }

        criteria.Add(new MatchCriterion(MatchCriterionKind.Sex, MatchResult.Match, 0, 0));
        return person.Sex == candidate.Sex;
    }

    private static bool CompareSituation(SearchedPersonDto person, ComparableCase candidate, List<MatchCriterion> criteria)
    {
        if (person.Situation == AssumedSituation.Unknown)
        {
            return true;
        }

        criteria.Add(new MatchCriterion(MatchCriterionKind.Situation, MatchResult.Match, 0, 0));
        return (person.Situation == AssumedSituation.Deceased) == (candidate.Family == CaseFamily.Deceased);
    }

    private static bool CompareTiming(SearchedPersonDto person, ComparableCase candidate, List<MatchCriterion> criteria)
    {
        if (person.LastNewsDate is not { } news || (candidate.AdmissionDate ?? candidate.DeathOrDepositDate) is not { } arrival)
        {
            return true;
        }

        var days = arrival.DayNumber - news.DayNumber;
        if (days < -DateTolerance)
        {
            return false;
        }

        criteria.Add(Rate(MatchCriterionKind.Timing, days <= 14 ? 10 : days <= 60 ? 5 : 0, 10));
        return true;
    }

    private static bool CompareAge(SearchedPersonDto person, ComparableCase candidate, DateOnly today, List<MatchCriterion> criteria)
    {
        var from = candidate.AgeFrom ?? (candidate.BirthDate is { } birth ? YearsBetween(birth, today) : null);
        if (person.Age is not { } age || from is not { } low)
        {
            return true;
        }

        var high = Math.Max(candidate.AgeTo ?? low, low);
        var gap = Math.Max(0, Math.Max(low - age, age - high));
        if (gap > MaxAgeGap)
        {
            return false;
        }

        criteria.Add(Rate(MatchCriterionKind.Age, gap <= 5 ? 15 : gap <= 10 ? 7 : 0, 15));
        return true;
    }

    private static int YearsBetween(DateOnly birth, DateOnly today) => today.Year - birth.Year - (today < birth.AddYears(today.Year - birth.Year) ? 1 : 0);

    private static void CompareNames(SearchedPersonDto person, ComparableCase candidate, List<MatchCriterion> criteria)
    {
        if (person.FullName is not null && candidate.FullName is not null)
        {
            var likeness = NameMatcher.Compare(person.FullName, candidate.FullName);
            var points = likeness < SimilarName ? 0 : (int)Math.Round(35 * likeness);

            // Un prénom seul est partagé par trop de monde : il ne vaut pas plus qu'un surnom.
            var isSingleWord = NameMatcher.Words(person.FullName).Count < 2 || NameMatcher.Words(candidate.FullName).Count < 2;
            criteria.Add(Rate(MatchCriterionKind.FullName, isSingleWord ? Math.Min(points, 15) : points, 35));
        }

        var likenesses = new[]
        {
            Likeness(person.Nickname, candidate.Nickname),
            ContainsWord(candidate.FullName, person.Nickname),
            ContainsWord(person.FullName, candidate.Nickname),
        };
        var nicknamePoints = (int)Math.Round(15 * likenesses.Max());
        if (nicknamePoints > 0 || (person.Nickname is not null && candidate.Nickname is not null))
        {
            criteria.Add(Rate(MatchCriterionKind.Nickname, nicknamePoints, 15));
        }
    }

    private static double Likeness(string? a, string? b)
        => a is null || b is null || NameMatcher.Compare(a, b) is not (>= SimilarName and var likeness) ? 0 : likeness;

    /// <summary>Un nom d'usage est souvent une partie du nom complet.</summary>
    private static double ContainsWord(string? fullName, string? nickname)
    {
        if (fullName is null || nickname is null)
        {
            return 0;
        }

        var names = NameMatcher.Words(fullName);
        var words = NameMatcher.Words(nickname);
        return words.Count > 0 && words.TrueForAll(w => names.Exists(n => NameMatcher.IsSameWord(w, n))) ? 1 : 0;
    }

    private static void ComparePlaces(SearchedPersonDto person, ComparableCase candidate, List<MatchCriterion> criteria)
    {
        if (person.Origin is not null && candidate.Origin is not null)
        {
            var (left, right) = (CameroonPlaces.FindRegion(person.Origin), CameroonPlaces.FindRegion(candidate.Origin));
            if (IsSamePlace(person.Origin, candidate.Origin))
            {
                criteria.Add(Rate(MatchCriterionKind.Origin, 10, 10));
            }
            else if (left is not null && right is not null)
            {
                criteria.Add(Rate(MatchCriterionKind.Origin, left == right ? 5 : 0, 10));
            }
        }

        var region = person.LastRegion ?? CameroonPlaces.FindRegion(person.LastCity);
        if (person.LastCity is not null && IsSamePlace(person.LastCity, candidate.City))
        {
            criteria.Add(Rate(MatchCriterionKind.Place, 10, 10));
        }
        else if (region is not null)
        {
            criteria.Add(Rate(MatchCriterionKind.Place, region == candidate.Region ? 5 : 0, 10));
        }
    }

    private static bool IsSamePlace(string a, string b) => NameMatcher.Compare(a, b) >= 0.8;

    private static void CompareSigns(SearchedPersonDto person, ComparableCase candidate, List<MatchCriterion> criteria)
    {
        var common = Keywords(person.DescriptiveSigns).Intersect(Keywords(candidate.DescriptiveSigns), StringComparer.Ordinal).Count();
        if (common > 0)
        {
            criteria.Add(Rate(MatchCriterionKind.Signs, common == 1 ? 3 : 5, 5));
        }
    }

    /// <summary>« Robes bleues » et « robe bleue » donnent les mêmes mots.</summary>
    private static IEnumerable<string> Keywords(string? signs)
        => TextNormalizer.Simplify(signs ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 2 && !CommonWords.Contains(w))
            .Select(w => w.TrimEnd('s', 'e'))
            .Where(w => w.Length > 1)
            .Distinct(StringComparer.Ordinal);
}
