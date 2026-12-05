using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AcademicPeriodPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "school_type",
                schema: "app",
                table: "schools",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "public_secondary");

            migrationBuilder.CreateTable(
                name: "school_calendar_policy_versions",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    school_year_starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                    school_year_ends_on = table.Column<DateOnly>(type: "date", nullable: false),
                    required_term_count = table.Column<short>(type: "smallint", nullable: false),
                    required_class_days = table.Column<short>(type: "smallint", nullable: false),
                    source_reference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    source_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    reviewed_on = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_school_calendar_policy_versions", x => x.id);
                });

            migrationBuilder.Sql("""
                INSERT INTO app.school_calendar_policy_versions
                    (code, title, school_year_starts_on, school_year_ends_on,
                     required_term_count, required_class_days, source_reference,
                     source_url, reviewed_on, effective_from)
                VALUES
                    ('deped_do_009_2026_sy_2026_2027',
                     'DepEd three-term school calendar for SY 2026-2027',
                     DATE '2026-06-08', DATE '2027-04-08', 3, 201,
                     'DepEd Order No. 009, s. 2026',
                     'https://ozamiz.deped.gov.ph/wp-content/uploads/2026/04/DM-208-S.-2026.pdf',
                     DATE '2026-12-03', DATE '2026-04-16');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_school_years_school_id",
                schema: "app",
                table: "school_years",
                column: "school_id",
                unique: true,
                filter: "is_active = true");

            migrationBuilder.CreateIndex(
                name: "IX_school_calendar_policy_versions_code",
                schema: "app",
                table: "school_calendar_policy_versions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_school_calendar_policy_versions_uuid",
                schema: "app",
                table: "school_calendar_policy_versions",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "school_calendar_policy_versions",
                schema: "app");

            migrationBuilder.DropIndex(
                name: "IX_school_years_school_id",
                schema: "app",
                table: "school_years");

            migrationBuilder.DropColumn(
                name: "school_type",
                schema: "app",
                table: "schools");
        }
    }
}
