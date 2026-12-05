using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AcademicConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "curricula",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curricula", x => x.id);
                    table.UniqueConstraint("AK_curricula_school_id_id", x => new { x.school_id, x.id });
                });

            migrationBuilder.CreateTable(
                name: "grade_levels",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    grade_number = table.Column<short>(type: "smallint", nullable: false),
                    label = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    stage = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grade_levels", x => x.id);
                    table.UniqueConstraint("AK_grade_levels_school_id_id", x => new { x.school_id, x.id });
                });

            migrationBuilder.CreateTable(
                name: "curriculum_versions",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    curriculum_id = table.Column<long>(type: "bigint", nullable: false),
                    version_label = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: true),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    verification_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    policy_reference = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curriculum_versions", x => x.id);
                    table.UniqueConstraint("AK_curriculum_versions_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_curriculum_versions_curricula_school_id_curriculum_id",
                        columns: x => new { x.school_id, x.curriculum_id },
                        principalSchema: "app",
                        principalTable: "curricula",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "curriculum_requirements",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    curriculum_version_id = table.Column<long>(type: "bigint", nullable: false),
                    subject_id = table.Column<long>(type: "bigint", nullable: false),
                    grade_level_id = table.Column<long>(type: "bigint", nullable: false),
                    required_instructional_minutes = table.Column<int>(type: "integer", nullable: false),
                    meetings_per_week = table.Column<short>(type: "smallint", nullable: false),
                    meeting_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    consecutive_periods = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    required_room_type = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curriculum_requirements", x => x.id);
                    table.UniqueConstraint("AK_curriculum_requirements_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_curriculum_requirements_curriculum_versions_school_id_curri~",
                        columns: x => new { x.school_id, x.curriculum_version_id },
                        principalSchema: "app",
                        principalTable: "curriculum_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_curriculum_requirements_grade_levels_school_id_grade_level_~",
                        columns: x => new { x.school_id, x.grade_level_id },
                        principalSchema: "app",
                        principalTable: "grade_levels",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_curriculum_requirements_subjects_school_id_subject_id",
                        columns: x => new { x.school_id, x.subject_id },
                        principalSchema: "app",
                        principalTable: "subjects",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_curricula_school_id_name",
                schema: "app",
                table: "curricula",
                columns: new[] { "school_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curricula_uuid",
                schema: "app",
                table: "curricula",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_requirements_curriculum_version_id_subject_id_gr~",
                schema: "app",
                table: "curriculum_requirements",
                columns: new[] { "curriculum_version_id", "subject_id", "grade_level_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_requirements_school_id_curriculum_version_id",
                schema: "app",
                table: "curriculum_requirements",
                columns: new[] { "school_id", "curriculum_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_requirements_school_id_grade_level_id",
                schema: "app",
                table: "curriculum_requirements",
                columns: new[] { "school_id", "grade_level_id" });

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_requirements_school_id_subject_id",
                schema: "app",
                table: "curriculum_requirements",
                columns: new[] { "school_id", "subject_id" });

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_requirements_uuid",
                schema: "app",
                table: "curriculum_requirements",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_versions_curriculum_id",
                schema: "app",
                table: "curriculum_versions",
                column: "curriculum_id",
                unique: true,
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_versions_curriculum_id_version_label",
                schema: "app",
                table: "curriculum_versions",
                columns: new[] { "curriculum_id", "version_label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_versions_school_id_curriculum_id",
                schema: "app",
                table: "curriculum_versions",
                columns: new[] { "school_id", "curriculum_id" });

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_versions_uuid",
                schema: "app",
                table: "curriculum_versions",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_grade_levels_school_id_grade_number",
                schema: "app",
                table: "grade_levels",
                columns: new[] { "school_id", "grade_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_grade_levels_uuid",
                schema: "app",
                table: "grade_levels",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "curriculum_requirements",
                schema: "app");

            migrationBuilder.DropTable(
                name: "curriculum_versions",
                schema: "app");

            migrationBuilder.DropTable(
                name: "grade_levels",
                schema: "app");

            migrationBuilder.DropTable(
                name: "curricula",
                schema: "app");
        }
    }
}
