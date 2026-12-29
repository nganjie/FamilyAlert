using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>
/// Situation pour laquelle l'établissement recherche des proches : champs de la fiche, texte type de l'avis et motifs
/// de clôture. Désactivable, jamais supprimé. Les listes sont à remplacer, jamais à modifier sur place.
/// </summary>
public sealed class CaseType : EstablishmentEntity, IVersioned
{
    public required string Name { get; set; }

    /// <summary>Calculé par la base : unicité sans tenir compte de la casse.</summary>
    public string NormalizedName { get; private set; } = null!;

    public required CaseFamily Family { get; init; }

    /// <summary>Type fourni par la plateforme dont celui-ci est issu.</summary>
    public required CatalogCaseType CatalogType { get; init; }

    public bool IsActive { get; set; }

    public required List<DictionaryField> Fields { get; set; }

    /// <summary>Champs à remplir avant de demander la validation. Tous sont dans <see cref="Fields"/>.</summary>
    public required List<DictionaryField> RequiredFields { get; set; }

    public required List<ClosureReason> ClosureReasons { get; set; }

    /// <summary>Titre type de l'avis. Écriture : ReleaseComposer.</summary>
    public required string Title { get; set; }

    public required string Body { get; set; }

    public uint Version { get; private set; }
}
