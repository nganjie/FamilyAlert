namespace FamilyAlert.Entities.Repositories;

/// <summary>Issue d'un enregistrement. Les échecs attendus sont des valeurs, pas des exceptions : le service en fait un refus métier.</summary>
public enum SaveOutcome
{
    Saved,

    /// <summary>La ligne a été modifiée ou supprimée par quelqu'un d'autre entre-temps.</summary>
    ConcurrentUpdate,

    /// <summary>Une ligne identique existe déjà (index unique).</summary>
    UniqueViolation,
}
