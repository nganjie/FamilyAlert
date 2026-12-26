namespace FamilyAlert.Models;

/// <summary>Ce que chaque champ et chaque liste autorisent, selon la famille du cas (DA-00 §4, DA-03 §3).</summary>
public static class CaseDictionary
{
    private static readonly HashSet<DictionaryField> Internal =
    [
        DictionaryField.CompanionPresent,
        DictionaryField.DepositingAuthority,
        DictionaryField.OriginService,
        DictionaryField.InformationSource,
        DictionaryField.InternalNotes,
    ];

    private static readonly HashSet<DictionaryField> LivingOnly =
        [DictionaryField.AdmissionDate, DictionaryField.CareEndDate, DictionaryField.CompanionPresent];

    private static readonly HashSet<DictionaryField> DeceasedOnly =
        [DictionaryField.DeathOrDepositDate, DictionaryField.DispositionDeadline, DictionaryField.DepositingAuthority];

    private static readonly HashSet<ClosureReason> ReasonsForDeceasedOnly = [ClosureReason.BodyReturned, ClosureReason.DispositionsTaken];

    /// <summary>Un champ interne n'apparaît jamais dans un communiqué (RG-08).</summary>
    public static bool IsPublishable(DictionaryField field) => !Internal.Contains(field);

    public static bool Allows(CaseFamily family, DictionaryField field)
        => !(family == CaseFamily.Living ? DeceasedOnly : LivingOnly).Contains(field);

    public static bool Allows(CaseFamily family, ClosureReason reason)
        => family == CaseFamily.Deceased || !ReasonsForDeceasedOnly.Contains(reason);

    /// <summary>Un accident ou un malaise dirait la cause d'un décès, jamais saisie ni publiée (DA-00 §4.2).</summary>
    public static IReadOnlyList<Circumstance> CircumstancesOf(CaseFamily family)
        => family == CaseFamily.Living ? Enum.GetValues<Circumstance>() : [Circumstance.FoundInPublic, Circumstance.FoundAlone];

    /// <summary>« Autre » reste toujours possible.</summary>
    public static List<ClosureReason> Normalize(IEnumerable<ClosureReason> reasons)
        => [.. reasons.Append(ClosureReason.Other).Distinct().Order()];

    /// <summary>Liste sans doublon, dans l'ordre de la fiche.</summary>
    public static List<DictionaryField> Normalize(IEnumerable<DictionaryField> fields) => [.. fields.Distinct().Order()];
}
