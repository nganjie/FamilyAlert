using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

public sealed class CaseTypeConfiguration : IEntityTypeConfiguration<CaseType>
{
    public void Configure(EntityTypeBuilder<CaseType> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("case_types");
        builder.Property(t => t.Name).HasMaxLength(CaseTypeLimits.Name).HasAuditedValue();
        builder.Property(t => t.NormalizedName).HasMaxLength(CaseTypeLimits.Name).HasComputedColumnSql("lower(name)", stored: true).HasNoAudit();
        builder.Property(t => t.Family).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(t => t.CatalogType).HasConversion<string>().HasMaxLength(40).HasAuditedValue();
        builder.Property(t => t.IsActive).HasAuditedValue();
        builder.Property(t => t.Fields).HasAuditedValue();
        builder.PrimitiveCollection(t => t.Fields).ElementType().HasConversion<string>();
        builder.Property(t => t.RequiredFields).HasAuditedValue();
        builder.PrimitiveCollection(t => t.RequiredFields).ElementType().HasConversion<string>();
        builder.Property(t => t.ClosureReasons).HasAuditedValue();
        builder.PrimitiveCollection(t => t.ClosureReasons).ElementType().HasConversion<string>();

        // Sans valeur dans le journal : un nom de personne pourrait y être tapé par erreur.
        builder.Property(t => t.Title).HasMaxLength(CaseTypeLimits.Title);
        builder.Property(t => t.Body).HasMaxLength(CaseTypeLimits.Body);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(t => t.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(t => new { t.EstablishmentId, t.NormalizedName }).IsUnique();
        builder.HasIndex(t => new { t.EstablishmentId, t.CatalogType }).IsUnique();
    }
}
