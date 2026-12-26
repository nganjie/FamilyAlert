using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>
/// Consultations ou partages d'un avis pendant un jour. Aucune trace du visiteur.
/// Écrit seulement par <see cref="Repositories.IPageCounter"/>.
/// </summary>
public sealed class PageCounter : EstablishmentEntity
{
    public required Guid CaseId { get; init; }

    public Case Case { get; private set; } = null!;

    public required DateOnly Day { get; init; }

    public required PageCountKind Kind { get; init; }

    public required int Count { get; init; }
}
