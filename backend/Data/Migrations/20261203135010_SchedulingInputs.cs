using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sections_school_id_school_year_id",
                schema: "app",
                table: "sections");

            migrationBuilder.DropIndex(
                name: "IX_academic_terms_school_id",
                schema: "app",
                table: "academic_terms");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_sections_school_id_school_year_id_id",
                schema: "app",
                table: "sections",
                columns: new[] { "school_id", "school_year_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_rooms_school_id_id",
                schema: "app",
                table: "rooms",
                columns: new[] { "school_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_academic_terms_school_id_id",
                schema: "app",
                table: "academic_terms",
                columns: new[] { "school_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_academic_terms_school_id_school_year_id_id",
                schema: "app",
                table: "academic_terms",
                columns: new[] { "school_id", "school_year_id", "id" });

            migrationBuilder.CreateTable(
                name: "learning_groups",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    school_year_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: true),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    group_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_learning_groups", x => x.id);
                    table.UniqueConstraint("AK_learning_groups_school_id_id", x => new { x.school_id, x.id });
                    table.UniqueConstraint("AK_learning_groups_school_id_school_year_id_id", x => new { x.school_id, x.school_year_id, x.id });
                    table.ForeignKey(
                        name: "FK_learning_groups_academic_terms_school_id_school_year_id_aca~",
                        columns: x => new { x.school_id, x.school_year_id, x.academic_term_id },
                        principalSchema: "app",
                        principalTable: "academic_terms",
                        principalColumns: new[] { "school_id", "school_year_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_learning_groups_school_years_school_id_school_year_id",
                        columns: x => new { x.school_id, x.school_year_id },
                        principalSchema: "app",
                        principalTable: "school_years",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_shifts",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    starts_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    ends_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_shifts", x => x.id);
                    table.UniqueConstraint("AK_schedule_shifts_school_id_academic_term_id_id", x => new { x.school_id, x.academic_term_id, x.id });
                    table.ForeignKey(
                        name: "FK_schedule_shifts_academic_terms_school_id_academic_term_id",
                        columns: x => new { x.school_id, x.academic_term_id },
                        principalSchema: "app",
                        principalTable: "academic_terms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "teacher_availability_windows",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    teacher_id = table.Column<long>(type: "bigint", nullable: false),
                    day_of_week = table.Column<short>(type: "smallint", nullable: false),
                    starts_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    ends_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    availability_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "available"),
                    note = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teacher_availability_windows", x => x.id);
                    table.ForeignKey(
                        name: "FK_teacher_availability_windows_teachers_school_id_teacher_id",
                        columns: x => new { x.school_id, x.teacher_id },
                        principalSchema: "app",
                        principalTable: "teachers",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workload_policy_versions",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OrdinaryDailyMinutes = table.Column<int>(type: "integer", nullable: false),
                    OrdinaryWeeklyMinutes = table.Column<int>(type: "integer", nullable: false),
                    OverloadDailyCeilingMinutes = table.Column<int>(type: "integer", nullable: false),
                    OverloadWeeklyCeilingMinutes = table.Column<int>(type: "integer", nullable: false),
                    WorkdayMinutes = table.Column<int>(type: "integer", nullable: false),
                    ClassAdvisingDailyMinutes = table.Column<int>(type: "integer", nullable: false),
                    source_reference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    source_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    implementation_source_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReviewedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workload_policy_versions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "learning_group_sections",
                schema: "app",
                columns: table => new
                {
                    learning_group_id = table.Column<long>(type: "bigint", nullable: false),
                    section_id = table.Column<long>(type: "bigint", nullable: false),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    school_year_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_learning_group_sections", x => new { x.learning_group_id, x.section_id });
                    table.ForeignKey(
                        name: "FK_learning_group_sections_learning_groups_school_id_school_ye~",
                        columns: x => new { x.school_id, x.school_year_id, x.learning_group_id },
                        principalSchema: "app",
                        principalTable: "learning_groups",
                        principalColumns: new[] { "school_id", "school_year_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_learning_group_sections_sections_school_id_school_year_id_s~",
                        columns: x => new { x.school_id, x.school_year_id, x.section_id },
                        principalSchema: "app",
                        principalTable: "sections",
                        principalColumns: new[] { "school_id", "school_year_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "teaching_assignments",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    SchoolYearId = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    teacher_id = table.Column<long>(type: "bigint", nullable: false),
                    subject_id = table.Column<long>(type: "bigint", nullable: false),
                    section_id = table.Column<long>(type: "bigint", nullable: true),
                    learning_group_id = table.Column<long>(type: "bigint", nullable: true),
                    meetings_per_week = table.Column<short>(type: "smallint", nullable: false),
                    meeting_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    required_instructional_minutes = table.Column<int>(type: "integer", nullable: true),
                    consecutive_periods = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    required_room_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    preferred_room_id = table.Column<long>(type: "bigint", nullable: true),
                    is_locked = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teaching_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_teaching_assignments_learning_groups_school_id_SchoolYearId~",
                        columns: x => new { x.school_id, x.SchoolYearId, x.learning_group_id },
                        principalSchema: "app",
                        principalTable: "learning_groups",
                        principalColumns: new[] { "school_id", "school_year_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teaching_assignments_rooms_school_id_preferred_room_id",
                        columns: x => new { x.school_id, x.preferred_room_id },
                        principalSchema: "app",
                        principalTable: "rooms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teaching_assignments_sections_school_id_SchoolYearId_sectio~",
                        columns: x => new { x.school_id, x.SchoolYearId, x.section_id },
                        principalSchema: "app",
                        principalTable: "sections",
                        principalColumns: new[] { "school_id", "school_year_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teaching_assignments_subjects_school_id_subject_id",
                        columns: x => new { x.school_id, x.subject_id },
                        principalSchema: "app",
                        principalTable: "subjects",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teaching_assignments_teachers_school_id_teacher_id",
                        columns: x => new { x.school_id, x.teacher_id },
                        principalSchema: "app",
                        principalTable: "teachers",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_time_slots",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    shift_id = table.Column<long>(type: "bigint", nullable: false),
                    day_of_week = table.Column<short>(type: "smallint", nullable: false),
                    sequence = table.Column<short>(type: "smallint", nullable: false),
                    label = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    starts_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    ends_at_minute = table.Column<short>(type: "smallint", nullable: false),
                    slot_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "instructional"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_time_slots", x => x.id);
                    table.ForeignKey(
                        name: "FK_schedule_time_slots_schedule_shifts_school_id_academic_term~",
                        columns: x => new { x.school_id, x.academic_term_id, x.shift_id },
                        principalSchema: "app",
                        principalTable: "schedule_shifts",
                        principalColumns: new[] { "school_id", "academic_term_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "section_shift_assignments",
                schema: "app",
                columns: table => new
                {
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    section_id = table.Column<long>(type: "bigint", nullable: false),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    school_year_id = table.Column<long>(type: "bigint", nullable: false),
                    shift_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_section_shift_assignments", x => new { x.academic_term_id, x.section_id });
                    table.ForeignKey(
                        name: "FK_section_shift_assignments_schedule_shifts_school_id_academi~",
                        columns: x => new { x.school_id, x.academic_term_id, x.shift_id },
                        principalSchema: "app",
                        principalTable: "schedule_shifts",
                        principalColumns: new[] { "school_id", "academic_term_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_section_shift_assignments_sections_school_id_school_year_id~",
                        columns: x => new { x.school_id, x.school_year_id, x.section_id },
                        principalSchema: "app",
                        principalTable: "sections",
                        principalColumns: new[] { "school_id", "school_year_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_learning_group_sections_school_id_school_year_id_learning_g~",
                schema: "app",
                table: "learning_group_sections",
                columns: new[] { "school_id", "school_year_id", "learning_group_id" });

            migrationBuilder.CreateIndex(
                name: "IX_learning_group_sections_school_id_school_year_id_section_id",
                schema: "app",
                table: "learning_group_sections",
                columns: new[] { "school_id", "school_year_id", "section_id" });

            migrationBuilder.CreateIndex(
                name: "IX_learning_groups_school_id_school_year_id_academic_term_id",
                schema: "app",
                table: "learning_groups",
                columns: new[] { "school_id", "school_year_id", "academic_term_id" });

            migrationBuilder.CreateIndex(
                name: "IX_learning_groups_school_year_id_code",
                schema: "app",
                table: "learning_groups",
                columns: new[] { "school_year_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_learning_groups_uuid",
                schema: "app",
                table: "learning_groups",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_shifts_academic_term_id_code",
                schema: "app",
                table: "schedule_shifts",
                columns: new[] { "academic_term_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_shifts_uuid",
                schema: "app",
                table: "schedule_shifts",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_time_slots_school_id_academic_term_id_shift_id",
                schema: "app",
                table: "schedule_time_slots",
                columns: new[] { "school_id", "academic_term_id", "shift_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_time_slots_shift_id_day_of_week_sequence",
                schema: "app",
                table: "schedule_time_slots",
                columns: new[] { "shift_id", "day_of_week", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_time_slots_uuid",
                schema: "app",
                table: "schedule_time_slots",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_section_shift_assignments_school_id_academic_term_id_shift_~",
                schema: "app",
                table: "section_shift_assignments",
                columns: new[] { "school_id", "academic_term_id", "shift_id" });

            migrationBuilder.CreateIndex(
                name: "IX_section_shift_assignments_school_id_school_year_id_section_~",
                schema: "app",
                table: "section_shift_assignments",
                columns: new[] { "school_id", "school_year_id", "section_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teacher_availability_windows_school_id_teacher_id",
                schema: "app",
                table: "teacher_availability_windows",
                columns: new[] { "school_id", "teacher_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teacher_availability_windows_uuid",
                schema: "app",
                table: "teacher_availability_windows",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teaching_assignments_school_id_preferred_room_id",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "preferred_room_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teaching_assignments_school_id_SchoolYearId_learning_group_~",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "SchoolYearId", "learning_group_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teaching_assignments_school_id_SchoolYearId_section_id",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "SchoolYearId", "section_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teaching_assignments_school_id_subject_id",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "subject_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teaching_assignments_school_id_teacher_id",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "teacher_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teaching_assignments_uuid",
                schema: "app",
                table: "teaching_assignments",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workload_policy_versions_code",
                schema: "app",
                table: "workload_policy_versions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workload_policy_versions_uuid",
                schema: "app",
                table: "workload_policy_versions",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "learning_group_sections",
                schema: "app");

            migrationBuilder.DropTable(
                name: "schedule_time_slots",
                schema: "app");

            migrationBuilder.DropTable(
                name: "section_shift_assignments",
                schema: "app");

            migrationBuilder.DropTable(
                name: "teacher_availability_windows",
                schema: "app");

            migrationBuilder.DropTable(
                name: "teaching_assignments",
                schema: "app");

            migrationBuilder.DropTable(
                name: "workload_policy_versions",
                schema: "app");

            migrationBuilder.DropTable(
                name: "schedule_shifts",
                schema: "app");

            migrationBuilder.DropTable(
                name: "learning_groups",
                schema: "app");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_sections_school_id_school_year_id_id",
                schema: "app",
                table: "sections");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_rooms_school_id_id",
                schema: "app",
                table: "rooms");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_academic_terms_school_id_id",
                schema: "app",
                table: "academic_terms");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_academic_terms_school_id_school_year_id_id",
                schema: "app",
                table: "academic_terms");

            migrationBuilder.CreateIndex(
                name: "IX_sections_school_id_school_year_id",
                schema: "app",
                table: "sections",
                columns: new[] { "school_id", "school_year_id" });

            migrationBuilder.CreateIndex(
                name: "IX_academic_terms_school_id",
                schema: "app",
                table: "academic_terms",
                column: "school_id");
        }
    }
}
