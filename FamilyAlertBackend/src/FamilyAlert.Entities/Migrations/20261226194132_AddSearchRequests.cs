using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyAlert.Entities.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "match_proposal_id",
                table: "notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "match_proposal_id",
                table: "feedbacks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "matching_cursors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cases_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_matching_cursors", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "matching_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    threshold = table.Column<int>(type: "integer", nullable: false),
                    proposals_per_analysis = table.Column<int>(type: "integer", nullable: false),
                    analysis_days = table.Column<List<int>>(type: "integer[]", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_matching_settings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "search_counters",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    last_number = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_counters", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "search_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    tracking_code = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    requester_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    requester_phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    relationship = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    consented_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    situation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    full_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    nickname = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    sex = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    age = table.Column<int>(type: "integer", nullable: true),
                    origin = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    last_news_date = table.Column<DateOnly>(type: "date", nullable: true),
                    last_city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    last_region = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    descriptive_signs = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    activated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    last_analyzed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    next_analysis_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    needs_analysis = table.Column<bool>(type: "boolean", nullable: false),
                    was_reactivated = table.Column<bool>(type: "boolean", nullable: false),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    disable_reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    disable_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    erased_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_requests", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "match_proposals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    case_id = table.Column<Guid>(type: "uuid", nullable: false),
                    score = table.Column<int>(type: "integer", nullable: false),
                    criteria = table.Column<string>(type: "jsonb", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    establishment_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_match_proposals", x => x.id);
                    table.ForeignKey(
                        name: "fk_match_proposals_cases_case_id",
                        column: x => x.case_id,
                        principalTable: "cases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_match_proposals_establishments_establishment_id",
                        column: x => x.establishment_id,
                        principalTable: "establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_match_proposals_search_request_search_request_id",
                        column: x => x.search_request_id,
                        principalTable: "search_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "search_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_messages", x => x.id);
                    table.ForeignKey(
                        name: "fk_search_messages_search_request_search_request_id",
                        column: x => x.search_request_id,
                        principalTable: "search_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "search_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    establishment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    handled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_reports", x => x.id);
                    table.ForeignKey(
                        name: "fk_search_reports_establishments_establishment_id",
                        column: x => x.establishment_id,
                        principalTable: "establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_search_reports_search_request_search_request_id",
                        column: x => x.search_request_id,
                        principalTable: "search_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "search_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_search_tokens_search_requests_search_request_id",
                        column: x => x.search_request_id,
                        principalTable: "search_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notifications_match_proposal_id",
                table: "notifications",
                column: "match_proposal_id");

            migrationBuilder.CreateIndex(
                name: "ix_feedbacks_match_proposal_id",
                table: "feedbacks",
                column: "match_proposal_id");

            migrationBuilder.CreateIndex(
                name: "ix_match_proposals_case_id",
                table: "match_proposals",
                column: "case_id");

            migrationBuilder.CreateIndex(
                name: "ix_match_proposals_establishment_id_status",
                table: "match_proposals",
                columns: new[] { "establishment_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_match_proposals_search_request_id_case_id",
                table: "match_proposals",
                columns: new[] { "search_request_id", "case_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_search_counters_year",
                table: "search_counters",
                column: "year",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_search_messages_next_attempt_at",
                table: "search_messages",
                column: "next_attempt_at",
                filter: "state = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_search_messages_search_request_id",
                table: "search_messages",
                column: "search_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_search_reports_establishment_id",
                table: "search_reports",
                column: "establishment_id");

            migrationBuilder.CreateIndex(
                name: "ix_search_reports_search_request_id",
                table: "search_reports",
                column: "search_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_search_requests_reference",
                table: "search_requests",
                column: "reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_search_requests_requester_phone",
                table: "search_requests",
                column: "requester_phone");

            migrationBuilder.CreateIndex(
                name: "ix_search_requests_status_next_analysis_at",
                table: "search_requests",
                columns: new[] { "status", "next_analysis_at" });

            migrationBuilder.CreateIndex(
                name: "ix_search_requests_tracking_code",
                table: "search_requests",
                column: "tracking_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_search_tokens_hash",
                table: "search_tokens",
                column: "hash");

            migrationBuilder.CreateIndex(
                name: "ix_search_tokens_search_request_id",
                table: "search_tokens",
                column: "search_request_id");

            migrationBuilder.AddForeignKey(
                name: "fk_feedbacks_match_proposal_match_proposal_id",
                table: "feedbacks",
                column: "match_proposal_id",
                principalTable: "match_proposals",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_notifications_match_proposals_match_proposal_id",
                table: "notifications",
                column: "match_proposal_id",
                principalTable: "match_proposals",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_feedbacks_match_proposal_match_proposal_id",
                table: "feedbacks");

            migrationBuilder.DropForeignKey(
                name: "fk_notifications_match_proposals_match_proposal_id",
                table: "notifications");

            migrationBuilder.DropTable(
                name: "match_proposals");

            migrationBuilder.DropTable(
                name: "matching_cursors");

            migrationBuilder.DropTable(
                name: "matching_settings");

            migrationBuilder.DropTable(
                name: "search_counters");

            migrationBuilder.DropTable(
                name: "search_messages");

            migrationBuilder.DropTable(
                name: "search_reports");

            migrationBuilder.DropTable(
                name: "search_tokens");

            migrationBuilder.DropTable(
                name: "search_requests");

            migrationBuilder.DropIndex(
                name: "ix_notifications_match_proposal_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_feedbacks_match_proposal_id",
                table: "feedbacks");

            migrationBuilder.DropColumn(
                name: "match_proposal_id",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "match_proposal_id",
                table: "feedbacks");
        }
    }
}
