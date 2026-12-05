using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AcademicResources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_school_years_school_id_id",
                schema: "app",
                table: "school_years",
                columns: new[] { "school_id", "id" });

            migrationBuilder.CreateTable(
                name: "departments",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.id);
                    table.UniqueConstraint("AK_departments_school_id_id", x => new { x.school_id, x.id });
                });

            migrationBuilder.CreateTable(
                name: "rooms",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    room_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    capacity = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rooms", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sections",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    school_year_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    grade_level = table.Column<short>(type: "smallint", nullable: false),
                    student_count = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sections", x => x.id);
                    table.ForeignKey(
                        name: "FK_sections_school_years_school_id_school_year_id",
                        columns: x => new { x.school_id, x.school_year_id },
                        principalSchema: "app",
                        principalTable: "school_years",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "subjects",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: true),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    required_room_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false, defaultValue: "#047857"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subjects", x => x.id);
                    table.UniqueConstraint("AK_subjects_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_subjects_departments_school_id_department_id",
                        columns: x => new { x.school_id, x.department_id },
                        principalSchema: "app",
                        principalTable: "departments",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "teachers",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: true),
                    employee_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    middle_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    photo_path = table.Column<string>(type: "text", nullable: true),
                    max_daily_minutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 360),
                    max_weekly_minutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 1800),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teachers", x => x.id);
                    table.UniqueConstraint("AK_teachers_school_id_id", x => new { x.school_id, x.id });
                    table.ForeignKey(
                        name: "FK_teachers_departments_school_id_department_id",
                        columns: x => new { x.school_id, x.department_id },
                        principalSchema: "app",
                        principalTable: "departments",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "teacher_specializations",
                schema: "app",
                columns: table => new
                {
                    teacher_id = table.Column<long>(type: "bigint", nullable: false),
                    subject_id = table.Column<long>(type: "bigint", nullable: false),
                    school_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teacher_specializations", x => new { x.teacher_id, x.subject_id });
                    table.ForeignKey(
                        name: "FK_teacher_specializations_subjects_school_id_subject_id",
                        columns: x => new { x.school_id, x.subject_id },
                        principalSchema: "app",
                        principalTable: "subjects",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_teacher_specializations_teachers_school_id_teacher_id",
                        columns: x => new { x.school_id, x.teacher_id },
                        principalSchema: "app",
                        principalTable: "teachers",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_departments_school_id_name",
                schema: "app",
                table: "departments",
                columns: new[] { "school_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_departments_uuid",
                schema: "app",
                table: "departments",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rooms_school_id_code",
                schema: "app",
                table: "rooms",
                columns: new[] { "school_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rooms_uuid",
                schema: "app",
                table: "rooms",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sections_school_id_school_year_id",
                schema: "app",
                table: "sections",
                columns: new[] { "school_id", "school_year_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sections_school_year_id_grade_level_name",
                schema: "app",
                table: "sections",
                columns: new[] { "school_year_id", "grade_level", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sections_uuid",
                schema: "app",
                table: "sections",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subjects_school_id_code",
                schema: "app",
                table: "subjects",
                columns: new[] { "school_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subjects_school_id_department_id",
                schema: "app",
                table: "subjects",
                columns: new[] { "school_id", "department_id" });

            migrationBuilder.CreateIndex(
                name: "IX_subjects_uuid",
                schema: "app",
                table: "subjects",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teacher_specializations_school_id_subject_id",
                schema: "app",
                table: "teacher_specializations",
                columns: new[] { "school_id", "subject_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teacher_specializations_school_id_teacher_id",
                schema: "app",
                table: "teacher_specializations",
                columns: new[] { "school_id", "teacher_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teachers_school_id_department_id",
                schema: "app",
                table: "teachers",
                columns: new[] { "school_id", "department_id" });

            migrationBuilder.CreateIndex(
                name: "IX_teachers_school_id_employee_number",
                schema: "app",
                table: "teachers",
                columns: new[] { "school_id", "employee_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teachers_uuid",
                schema: "app",
                table: "teachers",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rooms",
                schema: "app");

            migrationBuilder.DropTable(
                name: "sections",
                schema: "app");

            migrationBuilder.DropTable(
                name: "teacher_specializations",
                schema: "app");

            migrationBuilder.DropTable(
                name: "subjects",
                schema: "app");

            migrationBuilder.DropTable(
                name: "teachers",
                schema: "app");

            migrationBuilder.DropTable(
                name: "departments",
                schema: "app");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_school_years_school_id_id",
                schema: "app",
                table: "school_years");
        }
    }
}
