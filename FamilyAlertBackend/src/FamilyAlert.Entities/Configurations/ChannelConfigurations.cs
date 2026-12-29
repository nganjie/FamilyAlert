using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

public sealed class MediaContactConfiguration : IEntityTypeConfiguration<MediaContact>
{
    public void Configure(EntityTypeBuilder<MediaContact> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("media_contacts");
        builder.Property(m => m.Name).HasMaxLength(ChannelLimits.MediaName).HasAuditedValue();
        builder.Property(m => m.Email).HasMaxLength(ChannelLimits.Email);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(m => m.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(m => new { m.EstablishmentId, m.Email }).IsUnique();
    }
}

public sealed class PublicationConfiguration : IEntityTypeConfiguration<Publication>
{
    public void Configure(EntityTypeBuilder<Publication> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("publications");
        builder.Property(p => p.CaseId).HasAuditedValue();
        builder.Property(p => p.ReleaseId).HasAuditedValue();
        builder.Property(p => p.Channel).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(p => p.MediaName).HasMaxLength(ChannelLimits.MediaName).HasAuditedValue();
        builder.Property(p => p.MediaEmail).HasMaxLength(ChannelLimits.Email);
        builder.Property(p => p.State).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(p => p.DoneAt).HasNoAudit();
        builder.Property(p => p.RemovalState).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(p => p.RemovedAt).HasNoAudit();
        builder.Property(p => p.Attempts).HasAuditedValue();
        builder.Property(p => p.NextAttemptAt).HasNoAudit();
        builder.HasOne(p => p.Establishment).WithMany().HasForeignKey(p => p.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Case).WithMany(c => c.Publications).HasForeignKey(p => p.CaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Release).WithMany().HasForeignKey(p => p.ReleaseId).OnDelete(DeleteBehavior.Restrict);

        // Une diffusion retirée ou annulée laisse la place à une nouvelle, par exemple après une reprise du dossier.
        builder.HasIndex(p => new { p.ReleaseId, p.Channel, p.MediaEmail })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasFilter("state <> 'Cancelled' and (removal_state is null or removal_state <> 'Done')");
        builder.HasIndex(p => p.NextAttemptAt).HasFilter("next_attempt_at is not null");
    }
}
