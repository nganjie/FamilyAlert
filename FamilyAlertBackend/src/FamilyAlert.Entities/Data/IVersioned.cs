namespace FamilyAlert.Entities.Data;

/// <summary>Entité protégée contre les modifications simultanées.</summary>
public interface IVersioned
{
    /// <summary>Colonne système « xmin » de PostgreSQL, changée à chaque écriture de la ligne.</summary>
    uint Version { get; }
}
