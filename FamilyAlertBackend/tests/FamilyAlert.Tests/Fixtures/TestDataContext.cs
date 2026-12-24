using FamilyAlert.Entities;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>Contexte réel, plus l'entité fictive.</summary>
public sealed class TestDataContext(DbContextOptions options, ICurrentContext current, TimeProvider clock)
    : FamilyAlertDataContext(options, current, clock)
{
    public const string CreateTables = """
        CREATE TABLE test_notes (
            id uuid PRIMARY KEY,
            establishment_id uuid NOT NULL,
            reference text NOT NULL,
            person_name text NULL,
            deleted_at timestamptz NULL,
            created_at timestamptz NOT NULL,
            created_by uuid NULL,
            updated_at timestamptz NOT NULL,
            updated_by uuid NULL);
        CREATE UNIQUE INDEX ix_test_notes_establishment_id_reference ON test_notes (establishment_id, reference);
        """;

    protected override void ConfigureEntities(ModelBuilder modelBuilder)
    {
        base.ConfigureEntities(modelBuilder);
        modelBuilder.Entity<TestNote>(note =>
        {
            note.ToTable("test_notes");
            note.Property(n => n.Reference).HasAuditedValue();
        });
    }
}
