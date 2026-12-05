using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations;

public partial class Notifications : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "notification_preferences",
            schema: "app",
            columns: table => new
            {
                school_id = table.Column<long>(type: "bigint", nullable: false),
                user_id = table.Column<long>(type: "bigint", nullable: false),
                schedule_submitted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                schedule_approved = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                schedule_changes_requested = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                schedule_published = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                email_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_notification_preferences", x => new { x.school_id, x.user_id });
                table.ForeignKey(
                    name: "FK_notification_preferences_schools_school_id",
                    column: x => x.school_id,
                    principalSchema: "app",
                    principalTable: "schools",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "notifications",
            schema: "app",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                school_id = table.Column<long>(type: "bigint", nullable: false),
                recipient_user_id = table.Column<long>(type: "bigint", nullable: false),
                event_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                body = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                schedule_version_id = table.Column<long>(type: "bigint", nullable: false),
                source_review_id = table.Column<long>(type: "bigint", nullable: true),
                source_exception_id = table.Column<long>(type: "bigint", nullable: true),
                read_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_notifications", x => x.id);
                table.CheckConstraint("ck_notifications_body_length", "length(body) BETWEEN 1 AND 500");
                table.CheckConstraint("ck_notifications_event_type", "event_type IN ('schedule_submitted', 'schedule_approved', 'schedule_changes_requested', 'schedule_published', 'substitution_assigned', 'substitution_cancelled')");
                table.CheckConstraint("ck_notifications_one_source", "num_nonnulls(source_review_id, source_exception_id) = 1");
                table.CheckConstraint("ck_notifications_title_length", "length(title) BETWEEN 1 AND 160");
                table.ForeignKey(
                    name: "FK_notifications_schedule_versions_school_id_schedule_version_id",
                    columns: x => new { x.school_id, x.schedule_version_id },
                    principalSchema: "app",
                    principalTable: "schedule_versions",
                    principalColumns: new[] { "school_id", "id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_notifications_schedule_reviews_school_id_source_review_id",
                    columns: x => new { x.school_id, x.source_review_id },
                    principalSchema: "app",
                    principalTable: "schedule_reviews",
                    principalColumns: new[] { "school_id", "id" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_notification_preferences_user_id",
            schema: "app",
            table: "notification_preferences",
            column: "user_id");
        migrationBuilder.CreateIndex(
            name: "IX_notifications_uuid",
            schema: "app",
            table: "notifications",
            column: "uuid",
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_notifications_school_id_recipient_user_id_created_at",
            schema: "app",
            table: "notifications",
            columns: new[] { "school_id", "recipient_user_id", "created_at" });
        migrationBuilder.CreateIndex(
            name: "IX_notifications_school_id_recipient_user_id_created_at_unread",
            schema: "app",
            table: "notifications",
            columns: new[] { "school_id", "recipient_user_id", "created_at" },
            filter: "read_at IS NULL");
        migrationBuilder.CreateIndex(
            name: "IX_notifications_source_review_id_recipient_user_id",
            schema: "app",
            table: "notifications",
            columns: new[] { "source_review_id", "recipient_user_id" },
            unique: true,
            filter: "source_review_id IS NOT NULL");
        migrationBuilder.CreateIndex(
            name: "IX_notifications_source_exception_id_recipient_user_id",
            schema: "app",
            table: "notifications",
            columns: new[] { "source_exception_id", "recipient_user_id" },
            unique: true,
            filter: "source_exception_id IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "notification_preferences", schema: "app");
        migrationBuilder.DropTable(name: "notifications", schema: "app");
    }
}
