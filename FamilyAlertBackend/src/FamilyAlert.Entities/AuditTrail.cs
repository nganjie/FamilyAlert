using System.Globalization;
using System.Text.Json;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FamilyAlert.Entities;

/// <summary>Construit les lignes du journal à partir des changements suivis par EF Core.</summary>
internal static class AuditTrail
{
    /// <summary>Champs déjà portés par la ligne du journal, ou sans intérêt métier.</summary>
    private static readonly HashSet<string> IgnoredProperties =
    [
        nameof(EntityBase.Id),
        nameof(EstablishmentEntity.EstablishmentId),
        nameof(AuditableEntity.CreatedAt),
        nameof(AuditableEntity.CreatedBy),
        nameof(AuditableEntity.UpdatedAt),
        nameof(AuditableEntity.UpdatedBy),
        nameof(ISoftDeletable.DeletedAt),
        nameof(IVersioned.Version),
    ];

    public static AuditAction ActionOf(EntityState state) => state switch
    {
        EntityState.Added => AuditAction.Created,
        EntityState.Deleted => AuditAction.Deleted,
        _ => AuditAction.Updated,
    };

    public static AuditLogEntry CreateEntry(
        EntityEntry entry, AuditableEntity entity, AuditAction action, ICurrentContext current, DateTimeOffset now)
        => new()
        {
            OccurredAt = now,
            ActorType = current.ActorType,
            ActorId = current.ActorId,
            EstablishmentId = entity is EstablishmentEntity owned ? owned.EstablishmentId : current.EstablishmentId,
            EntityType = entry.Metadata.ClrType.Name,
            EntityId = entity.Id,
            Action = action,
            Changes = action == AuditAction.Deleted ? [] : ReadChanges(entry, action),
        };

    private static List<AuditChange> ReadChanges(EntityEntry entry, AuditAction action)
        => entry.Properties
            .Where(p => !IgnoredProperties.Contains(p.Metadata.Name))
            .Where(p => action == AuditAction.Created ? p.CurrentValue is not null : p.IsModified)
            .OrderBy(p => p.Metadata.Name, StringComparer.Ordinal)
            .Select(p => ToChange(p, action))
            .ToList();

    private static AuditChange ToChange(PropertyEntry property, AuditAction action)
    {
        var field = JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Metadata.Name);
        return property.Metadata.IsAuditedValue()
            ? new AuditChange(field, false, action == AuditAction.Created ? null : Format(property.OriginalValue), Format(property.CurrentValue))
            : new AuditChange(field, true);
    }

    private static string? Format(object? value) => value switch
    {
        null => null,
        DateTimeOffset date => date.ToString("O", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };
}
