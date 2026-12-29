namespace FamilyAlert.Entities.Data;

/// <summary>Au nom de qui, et pour quel établissement, s'exécute l'opération en cours.</summary>
public interface ICurrentContext
{
    /// <summary>Établissement en cours. Sans lui, les données d'établissement sont invisibles et non modifiables.</summary>
    Guid? EstablishmentId { get; }

    Guid? ActorId { get; }

    ActorType ActorType { get; }
}
