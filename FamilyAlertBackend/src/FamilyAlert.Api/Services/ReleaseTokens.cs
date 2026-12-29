using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <param name="IsAlwaysPresent">Vrai si le repère a une valeur même quand le champ est vide.</param>
internal sealed record ReleaseToken(string Name, DictionaryField Field, Func<PersonValues, string?> Read, bool IsAlwaysPresent = false);

/// <summary>Repères utilisables dans un modèle, et leur texte en français.</summary>
internal static class ReleaseTokens
{
    private static readonly string[] Months =
    [
        "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre",
    ];

    public static IReadOnlyList<ReleaseToken> All { get; } =
    [
        new("nom", DictionaryField.FullName, NameOf),
        new("surnom", DictionaryField.Nickname, p => p.Nickname),
        new("personne", DictionaryField.Sex, PersonOf, IsAlwaysPresent: true),
        new("e", DictionaryField.Sex, p => IsMale(p) ? string.Empty : "e", IsAlwaysPresent: true),
        new("il", DictionaryField.Sex, p => IsMale(p) ? "il" : "elle", IsAlwaysPresent: true),
        new("age", DictionaryField.Age, p => AgeOf(p.Age)),
        new("date_naissance", DictionaryField.BirthDate, p => DateOf(p.BirthDate)),
        new("origine", DictionaryField.Origin, p => p.Origin),
        new("date_admission", DictionaryField.AdmissionDate, p => DateOf(p.AdmissionDate)),
        new("date_fin_soins", DictionaryField.CareEndDate, p => DateOf(p.CareEndDate)),
        new("deces_ou_depot", DictionaryField.DeathOrDepositDate, DeathOrDepositOf),
        new("delai", DictionaryField.DispositionDeadline, p => DateOf(p.DispositionDeadline)),
        new("circonstance", DictionaryField.Circumstance, CircumstanceOf),
        new("signes", DictionaryField.DescriptiveSigns, p => p.DescriptiveSigns),
    ];

    private static readonly Dictionary<string, ReleaseToken> ByName = All.ToDictionary(t => t.Name, StringComparer.Ordinal);

    public static ReleaseToken? Find(string name) => ByName.GetValueOrDefault(name);

    /// <summary>Sans sexe connu, le texte parle d'« une personne » : l'accord est au féminin.</summary>
    private static bool IsMale(PersonValues person) => person.Sex == Sex.Male;

    private static string PersonOf(PersonValues person) => person.Sex switch
    {
        Sex.Male => "un homme",
        Sex.Female => "une femme",
        _ => "une personne",
    };

    private static string? NameOf(PersonValues person)
    {
        if (string.IsNullOrWhiteSpace(person.FullName))
        {
            return null;
        }

        return person.Sex switch
        {
            Sex.Male => $"M. {person.FullName}",
            Sex.Female => $"Mme {person.FullName}",
            _ => person.FullName,
        };
    }

    private static string? AgeOf(PersonAge? age)
    {
        if (age is null)
        {
            return null;
        }

        if (age.To is { } to && to > age.From)
        {
            return $"{age.From} à {to} ans";
        }

        return age switch
        {
            { From: 0 } => "moins d'un an",
            _ => $"{(age.IsEstimated ? "environ " : string.Empty)}{age.From} {(age.From == 1 ? "an" : "ans")}",
        };
    }

    private static string? DateOf(DateOnly? date)
        => date is { } d ? $"{(d.Day == 1 ? "1er" : d.Day)} {Months[d.Month - 1]} {d.Year}" : null;

    /// <summary>Un dépôt s'accorde avec « le corps », un décès avec la personne.</summary>
    private static string? DeathOrDepositOf(PersonValues person)
    {
        if (DateOf(person.DeathOrDepositDate) is not { } date)
        {
            return null;
        }

        return person.IsDeposit ? $"déposé à la morgue le {date}" : $"décédé{(IsMale(person) ? string.Empty : "e")} le {date}";
    }

    private static string? CircumstanceOf(PersonValues person)
    {
        var agreement = IsMale(person) ? string.Empty : "e";
        return (person.Family, person.Circumstance) switch
        {
            (CaseFamily.Living, Circumstance.RoadAccident) => "à la suite d'un accident de la voie publique",
            (CaseFamily.Living, Circumstance.IllnessInPublic) => "à la suite d'un malaise sur la voie publique",
            (CaseFamily.Living, Circumstance.FoundInPublic) => $"après avoir été trouvé{agreement} sur la voie publique",
            (CaseFamily.Living, Circumstance.FoundAlone) => $"après avoir été trouvé{agreement} seul{agreement}",
            (CaseFamily.Deceased, Circumstance.FoundInPublic) => "trouvé sur la voie publique",
            (CaseFamily.Deceased, Circumstance.FoundAlone) => "trouvé seul",
            _ => null,
        };
    }
}
