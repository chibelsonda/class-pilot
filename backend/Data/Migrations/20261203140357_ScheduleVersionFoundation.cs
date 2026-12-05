using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleVersionFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_teaching_assignments_school_id_id",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_schedule_time_slots_school_id_id",
                schema: "app",
                table: "schedule_time_slots",
                columns: new[] { "school_id", "id" });

            migrationBuilder.CreateTable(
                name: "schedule_versions",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "draft"),
                    revision = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    seed = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    published_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_versions", x => x.id);
                    table.UniqueConstraint("AK_schedule_versions_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_schedule_versions_academic_terms_school_id_academic_term_id",
                        columns: x => new { x.school_id, x.academic_term_id },
                        principalSchema: "app",
                        principalTable: "academic_terms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_entries",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_version_id = table.Column<long>(type: "bigint", nullable: false),
                    teaching_assignment_id = table.Column<long>(type: "bigint", nullable: false),
                    room_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_time_slot_id = table.Column<long>(type: "bigint", nullable: true),
                    meeting_index = table.Column<short>(type: "smallint", nullable: false),
                    day_of_week = table.Column<short>(type: "smallint", nullable: false),
                    starts_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    ends_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    is_locked = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_entries", x => x.id);
                    table.UniqueConstraint("AK_schedule_entries_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_schedule_entries_rooms_school_id_room_id",
                        columns: x => new { x.school_id, x.room_id },
                        principalSchema: "app",
                        principalTable: "rooms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_entries_schedule_time_slots_school_id_schedule_tim~",
                        columns: x => new { x.school_id, x.schedule_time_slot_id },
                        principalSchema: "app",
                        principalTable: "schedule_time_slots",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_entries_schedule_versions_school_id_schedule_versi~",
                        columns: x => new { x.school_id, x.schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_schedule_entries_teaching_assignments_school_id_teaching_as~",
                        columns: x => new { x.school_id, x.teaching_assignment_id },
                        principalSchema: "app",
                        principalTable: "teaching_assignments",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_reviews",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_version_id = table.Column<long>(type: "bigint", nullable: false),
                    reviewer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_reviews", x => x.id);
                    table.UniqueConstraint("AK_schedule_reviews_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_schedule_reviews_schedule_versions_school_id_schedule_versi~",
                        columns: x => new { x.school_id, x.schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_schedule_version_id_teaching_assignment_id~",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "schedule_version_id", "teaching_assignment_id", "meeting_index" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_school_id_room_id",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "school_id", "room_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_school_id_schedule_time_slot_id",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "school_id", "schedule_time_slot_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_school_id_teaching_assignment_id",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "school_id", "teaching_assignment_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_uuid",
                schema: "app",
                table: "schedule_entries",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_reviews_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_reviews",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_reviews_uuid",
                schema: "app",
                table: "schedule_reviews",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_versions_academic_term_id_version_number",
                schema: "app",
                table: "schedule_versions",
                columns: new[] { "academic_term_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_versions_school_id_academic_term_id",
                schema: "app",
                table: "schedule_versions",
                columns: new[] { "school_id", "academic_term_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_versions_uuid",
                schema: "app",
                table: "schedule_versions",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "schedule_entries",
                schema: "app");

            migrationBuilder.DropTable(
                name: "schedule_reviews",
                schema: "app");

            migrationBuilder.DropTable(
                name: "schedule_versions",
                schema: "app");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_teaching_assignments_school_id_id",
                schema: "app",
                table: "teaching_assignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_schedule_time_slots_school_id_id",
                schema: "app",
                table: "schedule_time_slots");
        }
    }
}
