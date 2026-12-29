using System.Text.Json;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

/// <summary>Aucune information de la fiche n'a sa valeur dans le journal : seul le nom du champ y est écrit.</summary>
public sealed class CaseConfiguration : IEntityTypeConfiguration<Case>
{
    public void Configure(EntityTypeBuilder<Case> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("cases");
        builder.Property(c => c.Reference).HasMaxLength(CaseLimits.Reference).HasAuditedValue();
        builder.Property(c => c.CaseTypeId).HasAuditedValue();
        builder.Property(c => c.FullName).HasMaxLength(CaseLimits.Name);
        builder.Property(c => c.Nickname).HasMaxLength(CaseLimits.Nickname);
        builder.Property(c => c.Sex).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Origin).HasMaxLength(CaseLimits.Name);
        builder.Property(c => c.Circumstance).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.DescriptiveSigns).HasMaxLength(CaseLimits.Signs);
        builder.Property(c => c.DepositingAuthority).HasMaxLength(CaseLimits.Name);
        builder.Property(c => c.OriginService).HasMaxLength(CaseLimits.Name);
        builder.Property(c => c.InformationSource).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.InternalNotes).HasMaxLength(CaseLimits.Notes);
        builder.Property(c => c.AdjustedTitle).HasMaxLength(CaseTypeLimits.Title);
        builder.Property(c => c.AdjustedBody).HasMaxLength(CaseTypeLimits.Body);
        builder.Property(c => c.AdjustedFrom).HasMaxLength(64).HasNoAudit();
        builder.Property(c => c.VersionCount).HasAuditedValue();
        builder.Property(c => c.PublicCode).HasMaxLength(CaseLimits.PublicCode).HasAuditedValue();
        builder.HasIndex(c => c.PublicCode).IsUnique();
        builder.Property(c => c.Stage).HasConversion<string>().HasMaxLength(20).HasDefaultValue(CaseStage.Active).HasAuditedValue();
        builder.Property(c => c.StageChangedAt).HasNoAudit();
        builder.HasOne<Establishment>().WithMany().HasForeignKey(c => c.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.CaseType).WithMany().HasForeignKey(c => c.CaseTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.EstablishmentId, c.Reference }).IsUnique();
        builder.HasIndex(c => new { c.EstablishmentId, c.UpdatedAt });
    }
}

public sealed class CaseCounterConfiguration : IEntityTypeConfiguration<CaseCounter>
{
    public void Configure(EntityTypeBuilder<CaseCounter> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("case_counters");
        builder.Property(c => c.Year).HasAuditedValue();
        builder.Property(c => c.LastNumber).HasNoAudit();
        builder.HasOne<Establishment>().WithMany().HasForeignKey(c => c.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.EstablishmentId, c.Year }).IsUnique();
    }
}

public sealed class ReleaseVersionConfiguration : IEntityTypeConfiguration<ReleaseVersion>
{
    public void Configure(EntityTypeBuilder<ReleaseVersion> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("release_versions");
        builder.Property(v => v.CaseId).HasAuditedValue();
        builder.Property(v => v.Number).HasAuditedValue();
        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(v => v.Content).HasColumnType("jsonb").HasConversion(
            content => JsonSerializer.Serialize(content, JsonDefaults.Options),
            json => JsonSerializer.Deserialize<ReleaseContent>(json, JsonDefaults.Options)!);
        builder.Property(v => v.Fingerprint).HasMaxLength(64).HasAuditedValue();
        builder.Property(v => v.IsTextAdjusted).HasAuditedValue();
        builder.Property(v => v.DecidedAt).HasNoAudit();
        builder.Property(v => v.DecidedBy).HasNoAudit();
        builder.Property(v => v.CorrectionReason).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(v => v.CorrectionComment).HasMaxLength(CaseLimits.Comment);
        builder.Property(v => v.IsSelfApproved).HasAuditedValue();
        builder.Property(v => v.PublishedAt).HasNoAudit();
        builder.Property(v => v.PublishedBy).HasNoAudit();
        builder.Property(v => v.SearchText).HasNoAudit();
        builder.Property(v => v.WithdrawnAt).HasNoAudit();
        builder.Property(v => v.WithdrawnBy).HasNoAudit();
        builder.Property(v => v.WithdrawalReason).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(v => v.WithdrawalComment).HasMaxLength(CaseLimits.Comment);
        builder.HasOne(v => v.Establishment).WithMany().HasForeignKey(v => v.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(v => v.Case).WithMany(c => c.Releases).HasForeignKey(v => v.CaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(v => new { v.CaseId, v.Number }).IsUnique();
        builder.HasIndex(v => v.PublishedAt).HasFilter("status = 'Published'");
    }
}
