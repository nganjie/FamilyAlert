using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Extensions;

public static class AuditConfigurationExtensions
{
    private const string Annotation = "FamilyAlert:AuditedValue";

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

    internal static bool IsAuditedValue(this IReadOnlyProperty property) => property.FindAnnotation(Annotation)?.Value is true;
}
