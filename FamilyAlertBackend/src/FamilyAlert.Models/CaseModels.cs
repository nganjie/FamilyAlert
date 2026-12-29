using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

/// <summary>État d'une version d'avis. « Draft » n'est jamais enregistré : c'est un dossier sans version en cours.</summary>
public enum ReleaseStatus
{
    Draft,
    PendingApproval,
    NeedsCorrection,
    Approved,
    Published,

    /// <summary>Retirée après publication.</summary>
    Withdrawn,

    /// <summary>Reprise pour être modifiée, avant la décision ou après une approbation.</summary>
    Recalled,
}

/// <summary>Ce qu'il faut corriger dans un avis retourné.</summary>
public enum CorrectionReason
{
    MissingInformation,
    Wording,

    /// <summary>L'avis contient une donnée qui ne doit pas être publiée.</summary>
    DataToRemove,

    /// <summary>Exige un commentaire.</summary>
    Other,
}

/// <summary>Pourquoi un avis n'est plus en ligne.</summary>
public enum WithdrawalReason
{
    /// <summary>Remplacé par une version plus récente. Choisi par le système seulement.</summary>
    Replaced,
    Mistake,

    /// <summary>Demande de la personne ou de sa famille.</summary>
    Requested,
    NoLongerNeeded,

    /// <summary>Exige un commentaire.</summary>
    Other,

    /// <summary>Le dossier a été clôturé. Choisi par le système seulement.</summary>
    CaseClosed,
}

/// <summary>État d'un dossier. Ouvert, diffusé ou en vérification se déduisent de l'avis et des retours.</summary>
public enum CaseStage
{
    Active,

    /// <summary>L'avis est masqué, mais garde sa place.</summary>
    Suspended,
    Closed,
}

public enum CaseEventKind
{
    Closed,
    Reopened,
    Suspended,
    Resumed,
}

/// <summary>D'où viennent les informations de la fiche. Jamais publié.</summary>
public enum InformationSource
{
    Person,
    Document,
    Witness,
    Service,
}

public static class CaseLimits
{
    public const int Name = 100;
    public const int Nickname = 60;
    public const int Signs = 300;
    public const int Notes = 2000;
    public const int MaxAge = 120;
    public const int Reference = 20;
    public const int PublicCode = 20;
    public const int Comment = 500;
}

/// <summary>
/// Fiche d'une personne. Une propriété par <see cref="DictionaryField"/>, sauf l'âge et la date du décès ou du dépôt.
/// Une information inconnue reste vide (RG-03).
/// </summary>
public sealed record PersonInfoDto
{
    [StringLength(CaseLimits.Name)]
    public string? FullName { get; init; }

    [StringLength(CaseLimits.Nickname)]
    public string? Nickname { get; init; }

    public Sex? Sex { get; init; }

    /// <summary>Âge, ou début de la tranche si <see cref="AgeTo"/> est renseigné.</summary>
    [Range(0, CaseLimits.MaxAge)]
    public int? AgeFrom { get; init; }

    [Range(0, CaseLimits.MaxAge)]
    public int? AgeTo { get; init; }

    public bool IsAgeEstimated { get; init; }

    public DateOnly? BirthDate { get; init; }

    [StringLength(CaseLimits.Name)]
    public string? Origin { get; init; }

    public DateOnly? AdmissionDate { get; init; }

    public DateOnly? CareEndDate { get; init; }

    public DateOnly? DeathOrDepositDate { get; init; }

    public bool IsDeposit { get; init; }

    public DateOnly? DispositionDeadline { get; init; }

    public Circumstance? Circumstance { get; init; }

    [StringLength(CaseLimits.Signs)]
    public string? DescriptiveSigns { get; init; }

    public bool? CompanionPresent { get; init; }

    [StringLength(CaseLimits.Name)]
    public string? DepositingAuthority { get; init; }

    [StringLength(CaseLimits.Name)]
    public string? OriginService { get; init; }

    public InformationSource? InformationSource { get; init; }

    /// <summary>Vide pour qui ne peut ni modifier un dossier ni valider un avis.</summary>
    [StringLength(CaseLimits.Notes)]
    public string? InternalNotes { get; init; }
}

/// <summary>Tout ce que le public verra. Figé à l'envoi, avec le contact officiel du moment.</summary>
public sealed record ReleaseContent(
    string Title, string Body, string Reference, string EstablishmentName, string EstablishmentCity, string EstablishmentPhone);

public enum CaseProblemKind
{
    MissingField,

    /// <summary>« Inconnu », « X »… : le champ doit rester vide.</summary>
    FillerValue,
    FutureDate,

    /// <summary>La fin de la tranche précède son début.</summary>
    InvalidAge,

    /// <summary>L'avis contient un numéro. Le contact publié est toujours celui de l'établissement.</summary>
    PhoneNumber,

    /// <summary>Le texte ajusté contient la valeur d'un champ interne (RG-08).</summary>
    InternalValue,
}

/// <param name="Field">Champ à corriger ; vide si le problème est dans le texte ajusté.</param>
public sealed record CaseProblem(CaseProblemKind Kind, DictionaryField? Field = null);

/// <param name="Q">Nom, surnom ou référence.</param>
/// <param name="Status">État de l'avis, parmi les dossiers actifs.</param>
/// <param name="Stage">Sans état ni texte cherché, les dossiers clôturés n'apparaissent pas.</param>
public sealed record CaseFilter(
    string? Q = null, ReleaseStatus? Status = null, CaseStage? Stage = null, int Offset = 0, int Limit = PageRequest.DefaultLimit)
    : PageRequest(Offset, Limit);

public sealed record CaseListItemDto(
    Guid Id,
    string Reference,
    string TypeName,
    CaseFamily Family,
    ReleaseStatus Status,
    bool IsOnline,
    CaseStage Stage,
    int PendingFeedbacks,
    string? FullName,
    string? Nickname,
    Sex? Sex,
    int? AgeFrom,
    int? AgeTo,
    bool IsAgeEstimated,
    DateTimeOffset UpdatedAt);

/// <param name="Comment">Vide aussi pour qui ne peut ni modifier un dossier, ni valider, ni clôturer.</param>
public sealed record CaseEventDto(CaseEventKind Kind, DateTimeOffset At, string? By, ClosureReason? Reason, string? Comment);

public sealed record CaseSheetTypeDto(
    Guid Id, string Name, CaseFamily Family, IReadOnlyList<DictionaryField> Fields, IReadOnlyList<DictionaryField> RequiredFields);

/// <param name="Reason">Motif du retour ; vide pour une approbation.</param>
/// <param name="Comment">Vide aussi pour qui ne peut ni modifier un dossier ni valider un avis.</param>
/// <param name="IsSelfApproved">Approuvé par la personne qui l'a envoyé.</param>
public sealed record DecisionDto(DateTimeOffset DecidedAt, string? DecidedBy, CorrectionReason? Reason, string? Comment, bool IsSelfApproved);

/// <param name="WithdrawnAt">Vide tant que l'avis est en ligne.</param>
/// <param name="Comment">Vide aussi pour qui ne peut ni modifier un dossier, ni valider, ni retirer un avis.</param>
public sealed record PublicationDto(
    DateTimeOffset PublishedAt,
    string? PublishedBy,
    DateTimeOffset? WithdrawnAt,
    string? WithdrawnBy,
    WithdrawalReason? Reason,
    string? Comment);

/// <param name="Publication">Vide si la version n'a jamais été en ligne.</param>
/// <param name="EndedAt">Date de la reprise ; vide tant que l'état n'a pas changé.</param>
public sealed record ReleaseVersionDto(
    int Number,
    ReleaseStatus Status,
    ReleaseContent Content,
    string Fingerprint,
    bool IsTextAdjusted,
    DateTimeOffset SubmittedAt,
    string? SubmittedBy,
    DecisionDto? Decision,
    PublicationDto? Publication,
    DateTimeOffset? EndedAt,
    string? EndedBy);

/// <param name="Preview">Avis tel que la fiche le compose maintenant ; « … » remplace une information obligatoire absente.</param>
/// <param name="Problems">Ce qui empêche l'envoi.</param>
/// <param name="IsTextOutdated">La fiche a changé depuis l'ajustement du texte.</param>
/// <param name="CanDecide">La personne connectée peut approuver ou retourner l'avis en attente.</param>
/// <param name="HasApprover">Quelqu'un peut valider l'avis envoyé, ou celui que la personne connectée enverrait.</param>
/// <param name="PublicCode">Fin de l'adresse publique ; vide avant la première publication.</param>
/// <param name="OnlineVersion">Numéro de la version en ligne, qui peut précéder celle en préparation.</param>
/// <param name="IsUnchanged">L'avis composé par la fiche est exactement celui en ligne : il n'y a rien à envoyer.</param>
/// <param name="ClosureReasons">Motifs proposés à la clôture, en plus de « autre ».</param>
/// <param name="Events">Suspensions, clôtures et leurs suites, de la plus récente à la plus ancienne.</param>
/// <param name="Versions">De la plus récente à la plus ancienne.</param>
public sealed record CaseDetailDto(
    Guid Id,
    string Reference,
    ReleaseStatus Status,
    CaseSheetTypeDto Type,
    PersonInfoDto Person,
    ReleaseContent Preview,
    IReadOnlyList<CaseProblem> Problems,
    bool IsTextAdjusted,
    bool IsTextOutdated,
    bool CanDecide,
    bool HasApprover,
    string? PublicCode,
    int? OnlineVersion,
    bool IsUnchanged,
    CaseStage Stage,
    IReadOnlyList<ClosureReason> ClosureReasons,
    IReadOnlyList<CaseEventDto> Events,
    IReadOnlyList<ReleaseVersionDto> Versions,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    uint Version);

public sealed record AdjustedText(
    [Required, StringLength(CaseTypeLimits.Title)] string Title, [Required, StringLength(CaseTypeLimits.Body)] string Body);

/// <param name="Text">Texte ajusté à la main ; vide si l'avis suit la fiche.</param>
/// <param name="Version">Version lue ; sans effet à la création.</param>
/// <param name="Id">
/// À la création, identifiant choisi par l'écran : si la réponse se perd, renvoyer la demande n'ouvre pas un second dossier.
/// </param>
public sealed record SaveCaseRequest(Guid CaseTypeId, PersonInfoDto Person, AdjustedText? Text = null, uint Version = 0, Guid? Id = null);

/// <param name="Version">Version lue du dossier : l'envoi porte sur ce que la personne a sous les yeux.</param>
public sealed record SubmitCaseRequest(uint Version);

public sealed record ReturnReleaseRequest(CorrectionReason Reason, [StringLength(CaseLimits.Comment)] string? Comment = null);

public sealed record WithdrawReleaseRequest(WithdrawalReason Reason, [StringLength(CaseLimits.Comment)] string? Comment = null);

public sealed record CloseCaseRequest(ClosureReason Reason, [StringLength(CaseLimits.Comment)] string? Comment = null);

public sealed record SuspendCaseRequest([StringLength(CaseLimits.Comment)] string? Comment = null);

/// <param name="Cases">Les premiers, à traiter dans l'ordre.</param>
public sealed record ToDoListDto(int Total, IReadOnlyList<CaseListItemDto> Cases);

/// <summary>Ce qui attend la personne connectée. Une liste est vide si elle n'a pas la permission d'agir.</summary>
/// <param name="Quiet">En ligne, sans retour ni action depuis le délai de l'établissement.</param>
/// <param name="ToCheck">Envoi en échec, ou avis à retirer d'une affiche, d'un partage ou d'un média.</param>
public sealed record ToDoDto(
    ToDoListDto ToApprove, ToDoListDto ToCorrect, ToDoListDto ToPublish, ToDoListDto ToCheck, ToDoListDto Quiet, FeedbackToDoDto Feedback,
    MatchToDoDto Matches);
