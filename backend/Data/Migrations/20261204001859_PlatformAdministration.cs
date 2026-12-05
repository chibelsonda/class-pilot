using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlatformAdministration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "review_decision",
                schema: "app",
                table: "curriculum_versions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "review_notes",
                schema: "app",
                table: "curriculum_versions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "reviewed_at",
                schema: "app",
                table: "curriculum_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "reviewed_by_user_id",
                schema: "app",
                table: "curriculum_versions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "platform_administrators",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "active"),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_administrators", x => x.id);
                    table.CheckConstraint("ck_platform_administrators_status", "status IN ('active', 'suspended')");
                    table.ForeignKey(
                        name: "FK_platform_administrators_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_platform_administrators_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "platform_audit_logs",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    actor_user_id = table.Column<long>(type: "bigint", nullable: true),
                    school_id = table.Column<long>(type: "bigint", nullable: true),
                    action = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    resource_type = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    resource_uuid = table.Column<Guid>(type: "uuid", nullable: true),
                    change_summary = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'::jsonb"),
                    correlation_uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_platform_audit_logs_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_platform_audit_logs_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_versions_reviewed_by_user_id",
                schema: "app",
                table: "curriculum_versions",
                column: "reviewed_by_user_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_curriculum_versions_review_decision",
                schema: "app",
                table: "curriculum_versions",
                sql: "review_decision IS NULL OR review_decision IN ('approved', 'rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_curriculum_versions_review_metadata",
                schema: "app",
                table: "curriculum_versions",
                sql: "(review_decision IS NULL AND reviewed_by_user_id IS NULL AND reviewed_at IS NULL AND review_notes IS NULL) OR (review_decision IS NOT NULL AND reviewed_by_user_id IS NOT NULL AND reviewed_at IS NOT NULL AND review_notes IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_curriculum_versions_review_notes",
                schema: "app",
                table: "curriculum_versions",
                sql: "review_notes IS NULL OR length(trim(review_notes)) BETWEEN 10 AND 1000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_curriculum_versions_verified_review",
                schema: "app",
                table: "curriculum_versions",
                sql: "verification_status <> 'verified' OR review_decision = 'approved'");

            migrationBuilder.CreateIndex(
                name: "IX_platform_administrators_created_by_user_id",
                schema: "app",
                table: "platform_administrators",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_platform_administrators_user_id",
                schema: "app",
                table: "platform_administrators",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_platform_administrators_uuid",
                schema: "app",
                table: "platform_administrators",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_platform_audit_logs_actor_user_id",
                schema: "app",
                table: "platform_audit_logs",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_platform_audit_logs_created_at_uuid",
                schema: "app",
                table: "platform_audit_logs",
                columns: new[] { "created_at", "uuid" });

            migrationBuilder.CreateIndex(
                name: "IX_platform_audit_logs_school_id_created_at",
                schema: "app",
                table: "platform_audit_logs",
                columns: new[] { "school_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_platform_audit_logs_uuid",
                schema: "app",
                table: "platform_audit_logs",
                column: "uuid",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_curriculum_versions_users_reviewed_by_user_id",
                schema: "app",
                table: "curriculum_versions",
                column: "reviewed_by_user_id",
                principalSchema: "app",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_curriculum_versions_users_reviewed_by_user_id",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropTable(
                name: "platform_administrators",
                schema: "app");

            migrationBuilder.DropTable(
                name: "platform_audit_logs",
                schema: "app");

            migrationBuilder.DropIndex(
                name: "IX_curriculum_versions_reviewed_by_user_id",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_curriculum_versions_review_decision",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_curriculum_versions_review_metadata",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_curriculum_versions_review_notes",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_curriculum_versions_verified_review",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropColumn(
                name: "review_decision",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropColumn(
                name: "review_notes",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                schema: "app",
                table: "curriculum_versions");

            migrationBuilder.DropColumn(
                name: "reviewed_by_user_id",
                schema: "app",
                table: "curriculum_versions");
        }
    }
}
