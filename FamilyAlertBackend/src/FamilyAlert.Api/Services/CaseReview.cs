using System.Security.Cryptography;
using System.Text.Json;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Contrôles d'une fiche avant son envoi. Calculs purs : le brouillon, lui, s'enregistre toujours.</summary>
public static class CaseReview
{
    /// <summary>En dessous, un mot interne se retrouverait par hasard dans un avis.</summary>
    private const int MinInternalLength = 4;

    private static readonly HashSet<string> Fillers =
    [
        "aucun", "aucune", "inconnu", "inconnue", "inconnus", "na", "n a", "neant", "nd", "non connu", "non connue", "non identifie", "non identifiee",
        "non precise", "non renseigne", "nsp", "pas connu", "rien", "sans nom", "x", "xx", "xxx", "xxxx",
    ];

    /// <param name="adjusted">Texte ajusté à la main, ou vide si l'avis suit la fiche.</param>
    public static IReadOnlyList<CaseProblem> Check(CaseSheetTypeDto type, PersonInfoDto person, AdjustedText? adjusted, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(person);
        var problems = new List<CaseProblem>();
        foreach (var field in type.Fields)
        {
            if (!IsFilled(person, field, type.Family))
            {
                if (type.RequiredFields.Contains(field))
                {
                    problems.Add(new CaseProblem(CaseProblemKind.MissingField, field));
                }

                continue;
            }

            if (ProblemOf(person, field, today) is { } kind)
            {
                problems.Add(new CaseProblem(kind, field));
            }
        }

        if (adjusted is not null)
        {
            problems.AddRange(CheckText($"{adjusted.Title}\n{adjusted.Body}", type, person));
        }

        return problems;
    }

    /// <summary>Preuve que l'avis publié est celui qui a été envoyé.</summary>
    public static string Fingerprint<T>(T content)
        => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(content, JsonDefaults.Options)));

    private static CaseProblemKind? ProblemOf(PersonInfoDto person, DictionaryField field, DateOnly today)
    {
        if (TextOf(person, field) is { } text && CaseDictionary.IsPublishable(field))
        {
            var simple = TextNormalizer.Simplify(text);
            if (simple.Length == 0 || Fillers.Contains(simple))
            {
                return CaseProblemKind.FillerValue;
            }

            return ReleaseComposer.ContainsPhoneNumber(text) ? CaseProblemKind.PhoneNumber : null;
        }

        var date = field switch
        {
            DictionaryField.BirthDate => person.BirthDate,
            DictionaryField.AdmissionDate => person.AdmissionDate,
            DictionaryField.DeathOrDepositDate => person.DeathOrDepositDate,
            _ => null,
        };
        if (date > today)
        {
            return CaseProblemKind.FutureDate;
        }

        return field == DictionaryField.Age && person.AgeTo < person.AgeFrom ? CaseProblemKind.InvalidAge : null;
    }

    private static IEnumerable<CaseProblem> CheckText(string text, CaseSheetTypeDto type, PersonInfoDto person)
    {
        if (ReleaseComposer.ContainsPhoneNumber(text))
        {
            yield return new CaseProblem(CaseProblemKind.PhoneNumber);
        }

        var simpleText = $" {TextNormalizer.Simplify(text)} ";
        foreach (var field in type.Fields.Where(f => !CaseDictionary.IsPublishable(f)))
        {
            var value = TextNormalizer.Simplify(TextOf(person, field) ?? string.Empty);
            if (value.Length >= MinInternalLength && simpleText.Contains($" {value} ", StringComparison.Ordinal))
            {
                yield return new CaseProblem(CaseProblemKind.InternalValue, field);
            }
        }
    }

    private static bool IsFilled(PersonInfoDto person, DictionaryField field, CaseFamily family) => field switch
    {
        DictionaryField.Sex => person.Sex is not null,
        DictionaryField.Age => person.AgeFrom is not null,
        DictionaryField.BirthDate => person.BirthDate is not null,
        DictionaryField.AdmissionDate => person.AdmissionDate is not null,
        DictionaryField.CareEndDate => person.CareEndDate is not null,
        DictionaryField.DeathOrDepositDate => person.DeathOrDepositDate is not null,
        DictionaryField.DispositionDeadline => person.DispositionDeadline is not null,
        DictionaryField.Circumstance => person.Circumstance is { } c && CaseDictionary.CircumstancesOf(family).Contains(c),
        DictionaryField.CompanionPresent => person.CompanionPresent is not null,
        DictionaryField.InformationSource => person.InformationSource is not null,
        _ => TextOf(person, field) is not null,
    };

    private static string? TextOf(PersonInfoDto person, DictionaryField field) => field switch
    {
        DictionaryField.FullName => person.FullName,
        DictionaryField.Nickname => person.Nickname,
        DictionaryField.Origin => person.Origin,
        DictionaryField.DescriptiveSigns => person.DescriptiveSigns,
        DictionaryField.DepositingAuthority => person.DepositingAuthority,
        DictionaryField.OriginService => person.OriginService,
        DictionaryField.InternalNotes => person.InternalNotes,
        _ => null,
    };
}
