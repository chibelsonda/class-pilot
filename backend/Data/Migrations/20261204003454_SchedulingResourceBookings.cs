using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingResourceBookings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.CreateTable(
                name: "schedule_resource_bookings",
                schema: "app",
                columns: table => new
                {
                    schedule_entry_id = table.Column<long>(type: "bigint", nullable: false),
                    resource_kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    schedule_version_id = table.Column<long>(type: "bigint", nullable: false),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    resource_id = table.Column<long>(type: "bigint", nullable: false),
                    day_of_week = table.Column<short>(type: "smallint", nullable: false),
                    minute_range = table.Column<NpgsqlRange<int>>(type: "int4range", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_resource_bookings", x => new { x.schedule_entry_id, x.resource_kind });
                    table.CheckConstraint("ck_schedule_resource_bookings_day_of_week", "day_of_week between 1 and 6");
                    table.CheckConstraint("ck_schedule_resource_bookings_resource_kind", "resource_kind in ('teacher', 'section', 'learning_group', 'room')");
                    table.ForeignKey(
                        name: "FK_schedule_resource_bookings_schedule_entries_schedule_entry_~",
                        column: x => x.schedule_entry_id,
                        principalSchema: "app",
                        principalTable: "schedule_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_schedule_resource_bookings_schedule_versions_school_id_sche~",
                        columns: x => new { x.school_id, x.schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_resource_bookings_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_resource_bookings",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.Sql("""
                ALTER TABLE app.schedule_resource_bookings
                ADD CONSTRAINT ex_schedule_resource_bookings_no_overlap
                EXCLUDE USING gist (
                    schedule_version_id WITH =,
                    resource_kind WITH =,
                    resource_id WITH =,
                    day_of_week WITH =,
                    minute_range WITH &&
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE app.schedule_resource_bookings DROP CONSTRAINT IF EXISTS ex_schedule_resource_bookings_no_overlap;");
            migrationBuilder.DropTable(
                name: "schedule_resource_bookings",
                schema: "app");
        }
    }
}
