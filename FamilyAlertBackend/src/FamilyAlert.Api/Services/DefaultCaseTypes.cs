using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Catalogue fourni à chaque établissement (DA-00 §4.2, DA-02 §6). Il peut ensuite tout adapter, sauf la famille.</summary>
internal static class DefaultCaseTypes
{
    private const string Contact = "\n\nToute personne qui peut aider à retrouver ses proches est priée de contacter l'établissement.";

    private const string Deadline = "\n[Sans nouvelles des proches avant le {delai}, l'établissement prendra les dispositions prévues.]";

    private static readonly DictionaryField[] Known =
    [
        DictionaryField.FullName, DictionaryField.Nickname, DictionaryField.Sex, DictionaryField.Age, DictionaryField.Origin,
    ];

    /// <summary>Une morgue rattachée commence par les personnes décédées, les autres par les personnes vivantes.</summary>
    public static CaseType Create(CatalogCaseType type, EstablishmentType establishment)
    {
        var caseType = Create(type);
        caseType.IsActive = caseType.Family == (establishment == EstablishmentType.AttachedMorgue ? CaseFamily.Deceased : CaseFamily.Living);
        return caseType;
    }

    public static IEnumerable<CaseType> All(EstablishmentType establishment)
        => Enum.GetValues<CatalogCaseType>().Select(t => Create(t, establishment));

    public static CaseType Create(CatalogCaseType type) => type switch
    {
        CatalogCaseType.UnidentifiedPatient => New(
            type,
            CaseFamily.Living,
            "Patient non identifié",
            [
                DictionaryField.Sex, DictionaryField.Age, DictionaryField.AdmissionDate, DictionaryField.Circumstance,
                DictionaryField.DescriptiveSigns,
            ],
            [DictionaryField.Sex, DictionaryField.Age, DictionaryField.AdmissionDate],
            [ClosureReason.RelativesFound, ClosureReason.IdentityConfirmed, ClosureReason.Transferred, ClosureReason.NoFollowUp],
            "Recherche des proches de {personne} de {age}",
            "{personne} de {age}, dont l'identité est inconnue, est admis{e} dans notre établissement depuis le {date_admission}[, {circonstance}]."
                + "\n[Signes descriptifs : {signes}.]" + Contact),
        CatalogCaseType.IdentifiedWithoutRelatives => New(
            type,
            CaseFamily.Living,
            "Patient identifié sans proche",
            [.. Known, DictionaryField.AdmissionDate, DictionaryField.Circumstance],
            [DictionaryField.FullName, DictionaryField.Sex, DictionaryField.AdmissionDate],
            [ClosureReason.RelativesFound, ClosureReason.Transferred, ClosureReason.NoFollowUp],
            "Recherche des proches de {nom}",
            "{nom}[, âgé{e} de {age}][, originaire de {origine}][, connu{e} sous le nom de « {surnom} »], est hospitalisé{e} dans notre "
                + "établissement depuis le {date_admission}[, {circonstance}]. {il} est sans nouvelles de ses proches." + Contact),
        CatalogCaseType.PartiallyIdentified => New(
            type,
            CaseFamily.Living,
            "Patient partiellement identifié",
            [.. Known, DictionaryField.AdmissionDate, DictionaryField.Circumstance, DictionaryField.DescriptiveSigns],
            [DictionaryField.Sex, DictionaryField.Age, DictionaryField.AdmissionDate],
            [ClosureReason.RelativesFound, ClosureReason.IdentityConfirmed, ClosureReason.Transferred, ClosureReason.NoFollowUp],
            "Recherche des proches de {personne} de {age}",
            "{personne} de {age}[, qui serait {nom}][, connu{e} sous le nom de « {surnom} »][, originaire de {origine}], est admis{e} dans "
                + "notre établissement depuis le {date_admission}[, {circonstance}].\n[Signes descriptifs : {signes}.]" + Contact),
        CatalogCaseType.RecoveredNotCollected => New(
            type,
            CaseFamily.Living,
            "Patient rétabli non récupéré",
            [.. Known, DictionaryField.AdmissionDate, DictionaryField.CareEndDate, DictionaryField.Circumstance],
            [DictionaryField.FullName, DictionaryField.Sex, DictionaryField.AdmissionDate],
            [ClosureReason.RelativesFound, ClosureReason.Transferred, ClosureReason.NoFollowUp],
            "{nom} attend ses proches",
            "{nom}[, âgé{e} de {age}][, originaire de {origine}][, connu{e} sous le nom de « {surnom} »], a été admis{e} dans notre "
                + "établissement le {date_admission}[, {circonstance}]. Ses soins sont terminés[ depuis le {date_fin_soins}]. "
                + "{il} attend ses proches." + Contact),
        CatalogCaseType.UnidentifiedBody => New(
            type,
            CaseFamily.Deceased,
            "Corps non identifié",
            [
                DictionaryField.Sex, DictionaryField.Age, DictionaryField.DeathOrDepositDate, DictionaryField.DispositionDeadline,
                DictionaryField.Circumstance, DictionaryField.DescriptiveSigns, DictionaryField.DepositingAuthority,
            ],
            [DictionaryField.Sex, DictionaryField.Age, DictionaryField.DeathOrDepositDate],
            [
                ClosureReason.RelativesFound, ClosureReason.IdentityConfirmed, ClosureReason.BodyReturned, ClosureReason.DispositionsTaken,
                ClosureReason.NoFollowUp,
            ],
            "Recherche des proches de {personne} de {age}, décédé{e}",
            "Le corps de {personne} de {age}, {deces_ou_depot}, n'a pas été identifié.[ Il a été {circonstance}.]"
                + "\n[Signes descriptifs : {signes}.]" + Deadline + Contact),
        CatalogCaseType.UnclaimedBody => New(
            type,
            CaseFamily.Deceased,
            "Corps non réclamé",
            [
                .. Known, DictionaryField.DeathOrDepositDate, DictionaryField.DispositionDeadline, DictionaryField.Circumstance,
                DictionaryField.DescriptiveSigns, DictionaryField.DepositingAuthority,
            ],
            [DictionaryField.FullName, DictionaryField.Sex, DictionaryField.DeathOrDepositDate],
            [ClosureReason.RelativesFound, ClosureReason.BodyReturned, ClosureReason.DispositionsTaken, ClosureReason.NoFollowUp],
            "Recherche des proches de {nom}, décédé{e}",
            "Le corps de {nom}[, âgé{e} de {age}][, originaire de {origine}][, connu{e} sous le nom de « {surnom} »], {deces_ou_depot}, "
                + "n'a été réclamé par aucun proche.[ Il a été {circonstance}.]\n[Signes descriptifs : {signes}.]" + Deadline + Contact),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Type absent du catalogue."),
    };

    private static CaseType New(
        CatalogCaseType type,
        CaseFamily family,
        string name,
        DictionaryField[] fields,
        DictionaryField[] requiredFields,
        ClosureReason[] reasons,
        string title,
        string body)
        => new()
        {
            CatalogType = type,
            Family = family,
            Name = name,
            Fields = CaseDictionary.Normalize(fields.Append(DictionaryField.InternalNotes)),
            RequiredFields = CaseDictionary.Normalize(requiredFields),
            ClosureReasons = CaseDictionary.Normalize(reasons),
            Title = title,
            Body = body,
        };
}
