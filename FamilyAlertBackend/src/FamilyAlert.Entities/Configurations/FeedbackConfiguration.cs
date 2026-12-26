using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyAlert.Entities.Configurations;

/// <summary>Le message et les coordonnées n'ont pas leur valeur dans le journal.</summary>
public sealed class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
{
    public void Configure(EntityTypeBuilder<Feedback> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("feedbacks");
        builder.Property(f => f.CaseId).HasAuditedValue();
        builder.Property(f => f.Channel).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(f => f.Summary).HasMaxLength(FeedbackLimits.Summary);
        builder.Property(f => f.FollowUp).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(f => f.Note).HasMaxLength(FeedbackLimits.Summary);
        builder.Property(f => f.CallerName).HasMaxLength(FeedbackLimits.Name);
        builder.Property(f => f.CallerPhone).HasMaxLength(FeedbackLimits.Phone);
        builder.Property(f => f.Relationship).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(f => f.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(f => f.Case).WithMany(c => c.Feedbacks).HasForeignKey(f => f.CaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MatchProposal>().WithMany().HasForeignKey(f => f.MatchProposalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(f => new { f.EstablishmentId, f.CreatedAt });
    }
}

public sealed class CaseEventConfiguration : IEntityTypeConfiguration<CaseEvent>
{
    public void Configure(EntityTypeBuilder<CaseEvent> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("case_events");
        builder.Property(e => e.CaseId).HasAuditedValue();
        builder.Property(e => e.Kind).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(e => e.ClosureReason).HasConversion<string>().HasMaxLength(20).HasAuditedValue();
        builder.Property(e => e.Comment).HasMaxLength(CaseLimits.Comment);
        builder.HasOne<Establishment>().WithMany().HasForeignKey(e => e.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Case>().WithMany().HasForeignKey(e => e.CaseId).OnDelete(DeleteBehavior.Restrict);
    }
}
