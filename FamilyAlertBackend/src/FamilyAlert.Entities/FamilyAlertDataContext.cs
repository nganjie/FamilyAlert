using FamilyAlert.Entities.Data;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities;

public class FamilyAlertDataContext(DbContextOptions options, ICurrentContext current, TimeProvider clock) : DbContext(options)
{
    public Guid? CurrentEstablishmentId => current.EstablishmentId;

    protected TimeProvider Clock => clock;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        ConfigureEntities(modelBuilder);
    }

    /// <summary>Déclare les entités. Les règles communes sont posées ensuite, sur toutes.</summary>
    protected virtual void ConfigureEntities(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(FamilyAlertDataContext).Assembly);
}
