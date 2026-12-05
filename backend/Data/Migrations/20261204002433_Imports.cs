using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Imports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "import_jobs",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    school_year_id = table.Column<long>(type: "bigint", nullable: true),
                    resource_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    file_name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    row_count = table.Column<int>(type: "integer", nullable: false),
                    imported_count = table.Column<int>(type: "integer", nullable: false),
                    error_count = table.Column<int>(type: "integer", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_jobs", x => x.id);
                    table.UniqueConstraint("AK_import_jobs_school_id_id", x => new { x.school_id, x.id });
                    table.CheckConstraint("ck_import_jobs_counts", "row_count >= 0 AND imported_count >= 0 AND error_count >= 0");
                    table.CheckConstraint("ck_import_jobs_resource_type", "resource_type IN ('departments', 'subjects', 'sections', 'rooms', 'teachers')");
                    table.CheckConstraint("ck_import_jobs_status", "status IN ('processing', 'completed', 'failed')");
                    table.ForeignKey(
                        name: "FK_import_jobs_school_years_school_id_school_year_id",
                        columns: x => new { x.school_id, x.school_year_id },
                        principalSchema: "app",
                        principalTable: "school_years",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_import_jobs_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_import_jobs_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_errors",
                schema: "app",
                columns: table => new
                {
                    import_job_id = table.Column<long>(type: "bigint", nullable: false),
                    row_number = table.Column<int>(type: "integer", nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    field_name = table.Column<string>(type: "text", nullable: true),
                    row_data = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'::jsonb"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_errors", x => new { x.import_job_id, x.row_number, x.message });
                    table.CheckConstraint("ck_import_errors_row_number", "row_number > 1");
                    table.ForeignKey(
                        name: "FK_import_errors_import_jobs_import_job_id",
                        column: x => x.import_job_id,
                        principalSchema: "app",
                        principalTable: "import_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_import_errors_import_jobs_school_id_import_job_id",
                        columns: x => new { x.school_id, x.import_job_id },
                        principalSchema: "app",
                        principalTable: "import_jobs",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_import_errors_school_id_import_job_id",
                schema: "app",
                table: "import_errors",
                columns: new[] { "school_id", "import_job_id" });

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_created_by_user_id",
                schema: "app",
                table: "import_jobs",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_school_id_created_at",
                schema: "app",
                table: "import_jobs",
                columns: new[] { "school_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_school_id_school_year_id",
                schema: "app",
                table: "import_jobs",
                columns: new[] { "school_id", "school_year_id" });

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_uuid",
                schema: "app",
                table: "import_jobs",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "import_errors",
                schema: "app");

            migrationBuilder.DropTable(
                name: "import_jobs",
                schema: "app");
        }
    }
}
