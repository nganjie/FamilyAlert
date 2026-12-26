using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

public sealed class PageCounterConfiguration : IEntityTypeConfiguration<PageCounter>
{
    public void Configure(EntityTypeBuilder<PageCounter> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("page_counters");
        builder.HasNoAudit();
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(c => c.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Case).WithMany().HasForeignKey(c => c.CaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.CaseId, c.Day, c.Kind }).IsUnique();
        builder.HasIndex(c => new { c.EstablishmentId, c.Day });
    }
}
