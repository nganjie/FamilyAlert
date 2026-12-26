using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

public sealed class EstablishmentConfiguration : IEntityTypeConfiguration<Establishment>
{
    public void Configure(EntityTypeBuilder<Establishment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("establishments");
        builder.Property(e => e.Name).HasMaxLength(150).HasAuditedValue();
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(30).HasAuditedValue();
        builder.Property(e => e.Region).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(e => e.City).HasMaxLength(100).HasAuditedValue();
        builder.Property(e => e.Address).HasMaxLength(250).HasAuditedValue();
        builder.Property(e => e.Phone).HasMaxLength(20).HasAuditedValue();
        builder.Property(e => e.Email).HasMaxLength(254).HasAuditedValue();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(e => e.DecisionReason).HasMaxLength(500);
        builder.Property(e => e.DecidedAt).HasNoAudit();
        builder.Property(e => e.ApplicantName).HasMaxLength(120);
        builder.Property(e => e.ApplicantPhone).HasMaxLength(20);
        builder.Property(e => e.ApplicantEmail).HasMaxLength(254);
        builder.Property(e => e.AllowsSelfApproval).HasAuditedValue();
        builder.Property(e => e.MediaMessage).HasMaxLength(ChannelLimits.MediaMessage).HasAuditedValue();
        builder.Property(e => e.QuietDays).HasDefaultValue(EstablishmentLimits.DefaultQuietDays).HasAuditedValue();
        builder.Property(e => e.RightsRevision).HasNoAudit();
        builder.HasIndex(e => new { e.Status, e.CreatedAt });
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("users");
        builder.Property(u => u.Name).HasMaxLength(120);
        builder.Property(u => u.Phone).HasMaxLength(20);
        builder.HasOne(u => u.Account).WithOne().HasForeignKey<User>(u => u.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(u => u.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(u => new { u.EstablishmentId, u.Name });
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("roles");
        builder.Property(r => r.Name).HasMaxLength(60).HasAuditedValue();
        builder.Property(r => r.NormalizedName).HasMaxLength(60).HasComputedColumnSql("lower(name)", stored: true).HasNoAudit();
        builder.Property(r => r.Permissions).HasAuditedValue();
        builder.PrimitiveCollection(r => r.Permissions).ElementType().HasConversion<string>();
        builder.Property(r => r.IsActive).HasAuditedValue();
        builder.HasOne<Establishment>().WithMany().HasForeignKey(r => r.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.EstablishmentId, r.NormalizedName }).IsUnique();
    }
}

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("user_roles");
        builder.Property(r => r.UserId).HasAuditedValue();
        builder.Property(r => r.RoleId).HasAuditedValue();
        builder.HasOne(r => r.User).WithMany(u => u.Roles).HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.Role).WithMany(r => r.Users).HasForeignKey(r => r.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.UserId, r.RoleId }).IsUnique();
    }
}
