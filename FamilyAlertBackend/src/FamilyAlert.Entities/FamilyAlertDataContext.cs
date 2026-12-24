using System.Reflection;
using FamilyAlert.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FamilyAlert.Entities;

/// <summary>
/// Contexte de données. Il porte les règles qu'aucun service ne doit pouvoir oublier : isolation par établissement,
/// suppression logique, dates, auteurs et journal (docs/ARCHITECTURE.md). Les services passent par IRepository.
/// </summary>
public class FamilyAlertDataContext(DbContextOptions options, ICurrentContext current, TimeProvider clock) : DbContext(options)
{
    private static readonly MethodInfo EstablishmentRules = GetRuleMethod(nameof(ApplyEstablishmentRules));
    private static readonly MethodInfo SoftDeleteRules = GetRuleMethod(nameof(ApplySoftDeleteRules));

    /// <summary>Lu par le filtre global à chaque requête, sur l'instance de contexte en cours.</summary>
    public Guid? CurrentEstablishmentId => current.EstablishmentId;

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var log = PrepareChanges();
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch
        {
            Forget(log);
            throw;
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var log = PrepareChanges();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch
        {
            Forget(log);
            throw;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        ConfigureEntities(modelBuilder);

        // Le journal n'est pas une EstablishmentEntity (une action de plateforme n'a pas d'établissement),
        // mais il se lit avec la même isolation.
        modelBuilder.Entity<AuditLogEntry>().HasQueryFilter(
            QueryFilters.Establishment,
            e => e.EstablishmentId != null && e.EstablishmentId == CurrentEstablishmentId);

        foreach (var type in modelBuilder.Model.GetEntityTypes().Select(t => t.ClrType).ToList())
        {
            if (typeof(EstablishmentEntity).IsAssignableFrom(type))
            {
                EstablishmentRules.MakeGenericMethod(type).Invoke(this, [modelBuilder]);
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(type))
            {
                SoftDeleteRules.MakeGenericMethod(type).Invoke(null, [modelBuilder]);
            }

            if (typeof(IVersioned).IsAssignableFrom(type))
            {
                // Npgsql relie une propriété uint « row version » à la colonne système xmin.
                modelBuilder.Entity(type).Property<uint>(nameof(IVersioned.Version)).IsRowVersion();
            }
        }
    }

    /// <summary>Déclare les entités. Les règles communes sont posées ensuite, sur toutes.</summary>
    protected virtual void ConfigureEntities(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(FamilyAlertDataContext).Assembly);

    private static MethodInfo GetRuleMethod(string name)
        => typeof(FamilyAlertDataContext).GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)!;

    private void ApplyEstablishmentRules<T>(ModelBuilder modelBuilder)
        where T : EstablishmentEntity
        => modelBuilder.Entity<T>().HasQueryFilter(QueryFilters.Establishment, e => e.EstablishmentId == CurrentEstablishmentId);

    private static void ApplySoftDeleteRules<T>(ModelBuilder modelBuilder)
        where T : class, ISoftDeletable
        => modelBuilder.Entity<T>().HasQueryFilter(QueryFilters.SoftDelete, e => e.DeletedAt == null);

    /// <summary>Vérifie et complète les changements, puis ajoute leur journal au même enregistrement.</summary>
    private List<AuditLogEntry> PrepareChanges()
    {
        ChangeTracker.DetectChanges();
        var now = clock.GetUtcNow();
        var entries = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        // Tout est vérifié avant de modifier quoi que ce soit.
        foreach (var entry in entries.Where(e => e.Entity is EstablishmentEntity))
        {
            EnsureSameEstablishment(entry);
        }

        var log = new List<AuditLogEntry>();
        foreach (var entry in entries)
        {
            var action = AuditTrail.ActionOf(entry.State);
            if (entry is { State: EntityState.Deleted, Entity: ISoftDeletable deleted })
            {
                entry.State = EntityState.Unchanged;
                deleted.DeletedAt = now;
                entry.DetectChanges();
            }

            if (entry.Entity is AuditableEntity auditable)
            {
                Stamp(entry, auditable, now);
                if (AuditTrail.CreateEntry(entry, auditable, action, current, now) is { } line)
                {
                    log.Add(line);
                }
            }
        }

        AddRange(log);
        return log;
    }

    /// <summary>Après un échec, retire le journal préparé : un nouvel essai le reconstruira.</summary>
    private void Forget(List<AuditLogEntry> log)
    {
        foreach (var entry in log)
        {
            Entry(entry).State = EntityState.Detached;
        }
    }

    private void EnsureSameEstablishment(EntityEntry entry)
    {
        var property = entry.Property(nameof(EstablishmentEntity.EstablishmentId));
        if (entry.State == EntityState.Added && property.CurrentValue is Guid value && value == Guid.Empty)
        {
            property.CurrentValue = CurrentEstablishmentId ?? Guid.Empty;
        }

        var isCurrent = CurrentEstablishmentId is { } establishmentId
            && establishmentId != Guid.Empty
            && establishmentId.Equals(property.CurrentValue)
            && (entry.State == EntityState.Added || establishmentId.Equals(property.OriginalValue));
        if (!isCurrent)
        {
            throw new CrossEstablishmentWriteException(entry.Metadata.ClrType.Name);
        }
    }

    private void Stamp(EntityEntry entry, AuditableEntity entity, DateTimeOffset now)
    {
        if (entry.State == EntityState.Added)
        {
            entity.CreatedAt = now;
            entity.CreatedBy = current.ActorId;
        }

        if (entry.State is EntityState.Added or EntityState.Modified)
        {
            entity.UpdatedAt = now;
            entity.UpdatedBy = current.ActorId;
        }
    }
}
