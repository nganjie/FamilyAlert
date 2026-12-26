using System.Text.Json;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

/// <summary>Ni la description ni le demandeur n'ont leur valeur dans le journal.</summary>
public sealed class SearchRequestConfiguration : IEntityTypeConfiguration<SearchRequest>
{
    public void Configure(EntityTypeBuilder<SearchRequest> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("search_requests");
        builder.Property(s => s.Reference).HasMaxLength(CaseLimits.Reference).HasAuditedValue();
        builder.Property(s => s.TrackingCode).HasMaxLength(SearchLimits.TrackingCode).HasNoAudit();
        builder.Property(s => s.RequesterName).HasMaxLength(FeedbackLimits.Name);
        builder.Property(s => s.RequesterPhone).HasMaxLength(FeedbackLimits.Phone);
        builder.Property(s => s.Relationship).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Situation).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.FullName).HasMaxLength(CaseLimits.Name);
        builder.Property(s => s.Nickname).HasMaxLength(CaseLimits.Nickname);
        builder.Property(s => s.Sex).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Origin).HasMaxLength(CaseLimits.Name);
        builder.Property(s => s.LastCity).HasMaxLength(SearchLimits.City);
        builder.Property(s => s.LastRegion).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.DescriptiveSigns).HasMaxLength(CaseLimits.Signs);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(s => s.Attempts).HasNoAudit();
        builder.Property(s => s.LastAnalyzedAt).HasNoAudit();
        builder.Property(s => s.NextAnalysisAt).HasNoAudit();
        builder.Property(s => s.NeedsAnalysis).HasNoAudit();
        builder.Property(s => s.DisableReason).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(s => s.DisableComment).HasMaxLength(SearchLimits.Comment);
        builder.HasIndex(s => s.Reference).IsUnique();
        builder.HasIndex(s => s.TrackingCode).IsUnique();
        builder.HasIndex(s => s.RequesterPhone);
        builder.HasIndex(s => new { s.Status, s.NextAnalysisAt });
    }
}

public sealed class SearchTokenConfiguration : IEntityTypeConfiguration<SearchToken>
{
    public void Configure(EntityTypeBuilder<SearchToken> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("search_tokens");
        builder.Property(t => t.Purpose).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Hash).HasMaxLength(64);
        builder.HasOne(t => t.SearchRequest).WithMany().HasForeignKey(t => t.SearchRequestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => t.Hash);
    }
}

public sealed class SearchMessageConfiguration : IEntityTypeConfiguration<SearchMessage>
{
    public void Configure(EntityTypeBuilder<SearchMessage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("search_messages");
        builder.Property(m => m.Subject).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.State).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(m => m.SearchRequest).WithMany().HasForeignKey(m => m.SearchRequestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(m => m.NextAttemptAt).HasFilter("state = 'Pending'");
    }
}

public sealed class SearchReportConfiguration : IEntityTypeConfiguration<SearchReport>
{
    public void Configure(EntityTypeBuilder<SearchReport> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("search_reports");
        builder.Property(r => r.Kind).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(r => r.Comment).HasMaxLength(SearchLimits.Comment);
        builder.HasOne(r => r.SearchRequest).WithMany(s => s.Reports).HasForeignKey(r => r.SearchRequestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.Establishment).WithMany().HasForeignKey(r => r.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SearchCounterConfiguration : IEntityTypeConfiguration<SearchCounter>
{
    public void Configure(EntityTypeBuilder<SearchCounter> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("search_counters");
        builder.HasIndex(c => c.Year).IsUnique();
    }
}

public sealed class MatchProposalConfiguration : IEntityTypeConfiguration<MatchProposal>
{
    public void Configure(EntityTypeBuilder<MatchProposal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("match_proposals");
        builder.Property(p => p.CaseId).HasAuditedValue();
        builder.Property(p => p.Score).HasAuditedValue();
        builder.Property(p => p.Criteria)
            .HasNoAudit()
            .HasColumnType("jsonb")
            .HasConversion(
                criteria => JsonSerializer.Serialize(criteria, JsonDefaults.Options),
                json => JsonSerializer.Deserialize<List<MatchCriterion>>(json, JsonDefaults.Options)!,
                new ValueComparer<IReadOnlyList<MatchCriterion>>(
                    (a, b) => ReferenceEquals(a, b) || (a != null && b != null && a.SequenceEqual(b)),
                    criteria => criteria.Count,
                    criteria => criteria));
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(p => p.Comment).HasMaxLength(SearchLimits.Comment);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(p => p.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Case).WithMany().HasForeignKey(p => p.CaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.SearchRequest).WithMany().HasForeignKey(p => p.SearchRequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => new { p.SearchRequestId, p.CaseId }).IsUnique();
        builder.HasIndex(p => new { p.EstablishmentId, p.Status });
    }
}

public sealed class MatchingSettingsConfiguration : IEntityTypeConfiguration<MatchingSettings>
{
    public void Configure(EntityTypeBuilder<MatchingSettings> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("matching_settings");
        builder.Property(s => s.Threshold).HasAuditedValue();
        builder.Property(s => s.ProposalsPerAnalysis).HasAuditedValue();
        builder.Property(s => s.AnalysisDays).HasAuditedValue();
    }
}

public sealed class MatchingCursorConfiguration : IEntityTypeConfiguration<MatchingCursor>
{
    public void Configure(EntityTypeBuilder<MatchingCursor> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("matching_cursors");
    }
}
