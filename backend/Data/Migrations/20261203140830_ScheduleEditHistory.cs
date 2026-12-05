using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleEditHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "schedule_change_events",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_version_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_version_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    event_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_change_events", x => x.id);
                    table.UniqueConstraint("AK_schedule_change_events_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_schedule_change_events_schedule_versions_school_id_schedule~",
                        columns: x => new { x.school_id, x.schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "schedule_edit_operations",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_version_id = table.Column<long>(type: "bigint", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    before_state = table.Column<string>(type: "jsonb", nullable: false),
                    after_state = table.Column<string>(type: "jsonb", nullable: false),
                    is_applied = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    undone_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    redone_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    superseded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_edit_operations", x => x.id);
                    table.UniqueConstraint("AK_schedule_edit_operations_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_schedule_edit_operations_schedule_versions_school_id_schedu~",
                        columns: x => new { x.school_id, x.schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_change_events_schedule_version_uuid_id",
                schema: "app",
                table: "schedule_change_events",
                columns: new[] { "schedule_version_uuid", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_change_events_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_change_events",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_change_events_uuid",
                schema: "app",
                table: "schedule_change_events",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_edit_operations_schedule_version_id_id",
                schema: "app",
                table: "schedule_edit_operations",
                columns: new[] { "schedule_version_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_edit_operations_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_edit_operations",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_edit_operations_uuid",
                schema: "app",
                table: "schedule_edit_operations",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "schedule_change_events",
                schema: "app");

            migrationBuilder.DropTable(
                name: "schedule_edit_operations",
                schema: "app");
        }
    }
}
