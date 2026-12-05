using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Substitutions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "teacher_absences",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    teacher_id = table.Column<long>(type: "bigint", nullable: false),
                    absence_date = table.Column<DateOnly>(type: "date", nullable: false),
                    category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "pending"),
                    submitted_by = table.Column<Guid>(type: "uuid", nullable: false),
                    reviewed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    review_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teacher_absences", x => x.id);
                    table.UniqueConstraint("AK_teacher_absences_school_id_id", x => new { x.school_id, x.id });
                    table.CheckConstraint("ck_teacher_absences_category", "category in ('sick', 'personal', 'official_business', 'emergency', 'other')");
                    table.CheckConstraint("ck_teacher_absences_reason", "length(trim(reason)) between 3 and 500");
                    table.CheckConstraint("ck_teacher_absences_status", "status in ('pending', 'approved', 'rejected', 'cancelled')");
                    table.ForeignKey(
                        name: "FK_teacher_absences_academic_terms_school_id_academic_term_id",
                        columns: x => new { x.school_id, x.academic_term_id },
                        principalSchema: "app",
                        principalTable: "academic_terms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teacher_absences_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teacher_absences_teachers_school_id_teacher_id",
                        columns: x => new { x.school_id, x.teacher_id },
                        principalSchema: "app",
                        principalTable: "teachers",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_exceptions",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_entry_id = table.Column<long>(type: "bigint", nullable: false),
                    teacher_absence_id = table.Column<long>(type: "bigint", nullable: true),
                    occurrence_date = table.Column<DateOnly>(type: "date", nullable: false),
                    exception_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    replacement_room_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "pending"),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    reviewed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    review_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_exceptions", x => x.id);
                    table.UniqueConstraint("AK_schedule_exceptions_school_id_id", x => new { x.school_id, x.id });
                    table.CheckConstraint("ck_schedule_exceptions_reason", "length(trim(reason)) between 3 and 500");
                    table.CheckConstraint("ck_schedule_exceptions_status", "status in ('pending', 'approved', 'rejected', 'cancelled')");
                    table.CheckConstraint("ck_schedule_exceptions_type", "exception_type in ('substitution', 'room_change', 'cancellation')");
                    table.ForeignKey(
                        name: "FK_schedule_exceptions_rooms_school_id_replacement_room_id",
                        columns: x => new { x.school_id, x.replacement_room_id },
                        principalSchema: "app",
                        principalTable: "rooms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_exceptions_schedule_entries_school_id_schedule_ent~",
                        columns: x => new { x.school_id, x.schedule_entry_id },
                        principalSchema: "app",
                        principalTable: "schedule_entries",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_exceptions_teacher_absences_school_id_teacher_abse~",
                        columns: x => new { x.school_id, x.teacher_absence_id },
                        principalSchema: "app",
                        principalTable: "teacher_absences",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "substitution_assignments",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    schedule_exception_id = table.Column<long>(type: "bigint", nullable: false),
                    absent_teacher_id = table.Column<long>(type: "bigint", nullable: false),
                    substitute_teacher_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_substitution_assignments", x => x.id);
                    table.CheckConstraint("ck_substitution_assignments_different_teachers", "absent_teacher_id <> substitute_teacher_id");
                    table.ForeignKey(
                        name: "FK_substitution_assignments_schedule_exceptions_school_id_sche~",
                        columns: x => new { x.school_id, x.schedule_exception_id },
                        principalSchema: "app",
                        principalTable: "schedule_exceptions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_substitution_assignments_teachers_school_id_absent_teacher_~",
                        columns: x => new { x.school_id, x.absent_teacher_id },
                        principalSchema: "app",
                        principalTable: "teachers",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_substitution_assignments_teachers_school_id_substitute_teac~",
                        columns: x => new { x.school_id, x.substitute_teacher_id },
                        principalSchema: "app",
                        principalTable: "teachers",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_notifications_school_id_source_exception_id",
                schema: "app",
                table: "notifications",
                columns: new[] { "school_id", "source_exception_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exceptions_schedule_entry_id_occurrence_date",
                schema: "app",
                table: "schedule_exceptions",
                columns: new[] { "schedule_entry_id", "occurrence_date" },
                unique: true,
                filter: "status in ('pending', 'approved')");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exceptions_school_id_occurrence_date_status",
                schema: "app",
                table: "schedule_exceptions",
                columns: new[] { "school_id", "occurrence_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exceptions_school_id_replacement_room_id",
                schema: "app",
                table: "schedule_exceptions",
                columns: new[] { "school_id", "replacement_room_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exceptions_school_id_schedule_entry_id",
                schema: "app",
                table: "schedule_exceptions",
                columns: new[] { "school_id", "schedule_entry_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exceptions_school_id_teacher_absence_id",
                schema: "app",
                table: "schedule_exceptions",
                columns: new[] { "school_id", "teacher_absence_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exceptions_uuid",
                schema: "app",
                table: "schedule_exceptions",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_substitution_assignments_school_id_absent_teacher_id",
                schema: "app",
                table: "substitution_assignments",
                columns: new[] { "school_id", "absent_teacher_id" });

            migrationBuilder.CreateIndex(
                name: "IX_substitution_assignments_school_id_schedule_exception_id",
                schema: "app",
                table: "substitution_assignments",
                columns: new[] { "school_id", "schedule_exception_id" });

            migrationBuilder.CreateIndex(
                name: "IX_substitution_assignments_school_id_substitute_teacher_id_sc~",
                schema: "app",
                table: "substitution_assignments",
                columns: new[] { "school_id", "substitute_teacher_id", "schedule_exception_id" });

            migrationBuilder.CreateIndex(
                name: "IX_substitution_assignments_uuid",
                schema: "app",
                table: "substitution_assignments",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teacher_absences_school_id_absence_date_status",
                schema: "app",
                table: "teacher_absences",
                columns: new[] { "school_id", "absence_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_teacher_absences_school_id_academic_term_id",
                schema: "app",
                table: "teacher_absences",
                columns: new[] { "school_id", "academic_term_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teacher_absences_school_id_teacher_id",
                schema: "app",
                table: "teacher_absences",
                columns: new[] { "school_id", "teacher_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teacher_absences_teacher_id_absence_date",
                schema: "app",
                table: "teacher_absences",
                columns: new[] { "teacher_id", "absence_date" },
                unique: true,
                filter: "status in ('pending', 'approved')");

            migrationBuilder.CreateIndex(
                name: "IX_teacher_absences_uuid",
                schema: "app",
                table: "teacher_absences",
                column: "uuid",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_schedule_exceptions_school_id_source_exceptio~",
                schema: "app",
                table: "notifications",
                columns: new[] { "school_id", "source_exception_id" },
                principalSchema: "app",
                principalTable: "schedule_exceptions",
                principalColumns: new[] { "school_id", "id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_notifications_schedule_exceptions_school_id_source_exceptio~",
                schema: "app",
                table: "notifications");

            migrationBuilder.DropTable(
                name: "substitution_assignments",
                schema: "app");

            migrationBuilder.DropTable(
                name: "schedule_exceptions",
                schema: "app");

            migrationBuilder.DropTable(
                name: "teacher_absences",
                schema: "app");

            migrationBuilder.DropIndex(
                name: "IX_notifications_school_id_source_exception_id",
                schema: "app",
                table: "notifications");
        }
    }
}
