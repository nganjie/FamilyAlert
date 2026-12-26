using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Extensions;

public static class AuditConfigurationExtensions
{
    private const string Annotation = "FamilyAlert:AuditedValue";
    private const string NoAuditAnnotation = "FamilyAlert:NoAudit";

    /// <summary>
    /// Autorise l'écriture de la valeur dans le journal. À réserver aux champs sans donnée personnelle :
    /// sans cet appel, seul le nom du champ modifié est écrit.
    /// </summary>
    public static PropertyBuilder<T> HasAuditedValue<T>(this PropertyBuilder<T> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Metadata.SetAnnotation(Annotation, true);
        return builder;
    }

    /// <summary>Exclut du journal un champ technique, sans intérêt pour qui le relit (compteur d'échecs, dernière connexion…).</summary>
    public static PropertyBuilder<T> HasNoAudit<T>(this PropertyBuilder<T> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Metadata.SetAnnotation(NoAuditAnnotation, true);
        return builder;
    }

    /// <summary>Exclut du journal une table technique, dont les lignes ne sont pas des actions.</summary>
    public static EntityTypeBuilder<T> HasNoAudit<T>(this EntityTypeBuilder<T> builder)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Metadata.SetAnnotation(NoAuditAnnotation, true);
        return builder;
    }

    internal static bool IsAudited(this IReadOnlyEntityType type) => type.FindAnnotation(NoAuditAnnotation)?.Value is not true;

    internal static bool IsAudited(this IReadOnlyProperty property) => property.FindAnnotation(NoAuditAnnotation)?.Value is not true;

    internal static bool IsAuditedValue(this IReadOnlyProperty property) => property.FindAnnotation(Annotation)?.Value is true;
}
