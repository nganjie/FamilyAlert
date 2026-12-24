using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("accounts", t => t.HasCheckConstraint(
            "ck_accounts_kind_establishment", "(kind = 'User') = (establishment_id IS NOT NULL)"));
        builder.Property(a => a.Kind).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(a => a.Email).HasMaxLength(254);
        builder.Property(a => a.PasswordHash).HasMaxLength(200).HasNoAudit();
        builder.Property(a => a.ActivatedAt).HasAuditedValue();
        builder.Property(a => a.DisabledAt).HasAuditedValue();
        builder.Property(a => a.FailedSignIns).HasNoAudit();
        builder.Property(a => a.LockedUntil).HasNoAudit();
        builder.Property(a => a.LastSignInAt).HasNoAudit();
        builder.HasIndex(a => a.Email).IsUnique();
        builder.HasOne(a => a.Establishment).WithMany().HasForeignKey(a => a.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AccountSessionConfiguration : IEntityTypeConfiguration<AccountSession>
{
    public void Configure(EntityTypeBuilder<AccountSession> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("account_sessions");
        builder.HasOne(s => s.Account).WithMany().HasForeignKey(s => s.AccountId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AccountTokenConfiguration : IEntityTypeConfiguration<AccountToken>
{
    public void Configure(EntityTypeBuilder<AccountToken> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("account_tokens");
        builder.Property(t => t.Purpose).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Hash).HasMaxLength(64);
        builder.HasIndex(t => t.Hash);
        builder.HasOne(t => t.Account).WithMany().HasForeignKey(t => t.AccountId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TrustedDeviceConfiguration : IEntityTypeConfiguration<TrustedDevice>
{
    public void Configure(EntityTypeBuilder<TrustedDevice> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("trusted_devices");
        builder.Property(d => d.Hash).HasMaxLength(64);
        builder.HasIndex(d => d.Hash).IsUnique();
        builder.HasOne<Account>().WithMany().HasForeignKey(d => d.AccountId).OnDelete(DeleteBehavior.Cascade);
    }
}
