using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyAlert.Entities.Migrations
{
    /// <inheritdoc />
    public partial class AddPublication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "published_at",
                table: "release_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "published_by",
                table: "release_versions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "search_text",
                table: "release_versions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "withdrawal_comment",
                table: "release_versions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "withdrawal_reason",
                table: "release_versions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "withdrawn_at",
                table: "release_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "withdrawn_by",
                table: "release_versions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "public_code",
                table: "cases",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_release_versions_published_at",
                table: "release_versions",
                column: "published_at",
                filter: "status = 'Published'");

            migrationBuilder.CreateIndex(
                name: "ix_cases_public_code",
                table: "cases",
                column: "public_code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_release_versions_published_at",
                table: "release_versions");

            migrationBuilder.DropIndex(
                name: "ix_cases_public_code",
                table: "cases");

            migrationBuilder.DropColumn(
                name: "published_at",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "published_by",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "search_text",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "withdrawal_comment",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "withdrawal_reason",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "withdrawn_at",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "withdrawn_by",
                table: "release_versions");

            migrationBuilder.DropColumn(
                name: "public_code",
                table: "cases");
        }
    }
}
