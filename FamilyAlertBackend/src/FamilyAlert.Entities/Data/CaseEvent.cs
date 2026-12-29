using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Changement d'état d'un dossier. Sa date et son auteur sont ceux de la création de la ligne.</summary>
public sealed class CaseEvent : EstablishmentEntity
{
    public required Guid CaseId { get; init; }

    public required CaseEventKind Kind { get; init; }

    public ClosureReason? ClosureReason { get; init; }

    public string? Comment { get; init; }
}
