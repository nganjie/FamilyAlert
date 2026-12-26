using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

public static class CaseTypeLimits
{
    public const int Name = 80;
    public const int Title = 150;
    public const int Body = 2000;
}

/// <param name="Tokens">Repères à écrire dans un modèle, par exemple « nom ». Vide pour un champ interne.</param>
public sealed record DictionaryFieldDto(
    DictionaryField Field, bool IsPublishable, IReadOnlyList<CaseFamily> Families, IReadOnlyList<string> Tokens);

public sealed record ClosureReasonDto(ClosureReason Reason, IReadOnlyList<CaseFamily> Families);

public sealed record CaseDictionaryDto(IReadOnlyList<DictionaryFieldDto> Fields, IReadOnlyList<ClosureReasonDto> ClosureReasons);

/// <param name="RequiredFields">Champs à remplir avant de demander la validation.</param>
public sealed record CaseTypeDto(
    Guid Id,
    string Name,
    CaseFamily Family,
    bool IsActive,
    IReadOnlyList<DictionaryField> Fields,
    IReadOnlyList<DictionaryField> RequiredFields,
    IReadOnlyList<ClosureReason> ClosureReasons,
    string Title,
    string Body,
    string DefaultTitle,
    string DefaultBody,
    uint Version);

/// <param name="MissingFromCatalog">Nombre de types fournis par la plateforme que l'établissement n'a pas encore.</param>
public sealed record CaseTypeListDto(IReadOnlyList<CaseTypeDto> CaseTypes, int MissingFromCatalog);

public sealed record UpdateCaseTypeRequest(
    [Required, StringLength(CaseTypeLimits.Name, MinimumLength = 2)] string Name,
    bool IsActive,
    [Required] IReadOnlyList<DictionaryField> Fields,
    [Required] IReadOnlyList<DictionaryField> RequiredFields,
    [Required] IReadOnlyList<ClosureReason> ClosureReasons,
    [Required, StringLength(CaseTypeLimits.Title)] string Title,
    [Required, StringLength(CaseTypeLimits.Body)] string Body,
    uint Version);

public sealed record PreviewReleaseRequest(
    CaseFamily Family,
    [Required] IReadOnlyList<DictionaryField> Fields,
    [Required] IReadOnlyList<DictionaryField> RequiredFields,
    [Required(AllowEmptyStrings = true), StringLength(CaseTypeLimits.Title)] string Title,
    [Required(AllowEmptyStrings = true), StringLength(CaseTypeLimits.Body)] string Body);

public sealed record ReleaseTextDto(string Title, string Body);

public enum TemplateProblemKind
{
    /// <summary>Crochet ou accolade mal fermé, ou crochets imbriqués : le texte ne peut pas être composé.</summary>
    UnbalancedBrackets,
    UnknownToken,
    FieldNotSelected,
    OptionalOutsideBrackets,
    BracketsWithoutToken,
    PhoneNumber,
}

/// <param name="Text">Repère ou passage en cause.</param>
public sealed record TemplateProblem(TemplateProblemKind Kind, string? Text);

/// <param name="Complete">Avis d'une fiche fictive entièrement remplie. Absent si le modèle ne peut pas être composé.</param>
/// <param name="Minimal">Le même avec les seuls champs obligatoires.</param>
public sealed record ReleasePreviewDto(ReleaseTextDto? Complete, ReleaseTextDto? Minimal, IReadOnlyList<TemplateProblem> Problems);
