namespace FamilyAlert.Models;

public enum CaseFamily
{
    Living,
    Deceased,
}

/// <summary>Seuls champs qu'une fiche peut contenir, dans l'ordre de la fiche (DA-03 §3.2, RG-19). Règles : <see cref="CaseDictionary"/>.</summary>
public enum DictionaryField
{
    FullName,
    Nickname,
    Sex,
    Age,
    BirthDate,
    Origin,
    AdmissionDate,
    CareEndDate,
    DeathOrDepositDate,
    DispositionDeadline,
    Circumstance,
    DescriptiveSigns,
    CompanionPresent,
    DepositingAuthority,
    OriginService,
    InformationSource,
    InternalNotes,
}

public enum Sex
{
    Male,
    Female,
    Undetermined,
}

/// <summary>Circonstance générale, sans précision médicale. Pour un décès, voir <see cref="CaseDictionary.CircumstancesOf"/>.</summary>
public enum Circumstance
{
    RoadAccident,
    IllnessInPublic,
    FoundInPublic,
    FoundAlone,
}

public enum ClosureReason
{
    RelativesFound,
    IdentityConfirmed,
    Transferred,
    BodyReturned,
    DispositionsTaken,
    NoFollowUp,
    Other,
}

/// <summary>Types fournis par la plateforme (DA-00 §4.2).</summary>
public enum CatalogCaseType
{
    UnidentifiedPatient,
    IdentifiedWithoutRelatives,
    PartiallyIdentified,
    RecoveredNotCollected,
    UnidentifiedBody,
    UnclaimedBody,
}
