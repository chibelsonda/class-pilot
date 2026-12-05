using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchoolProfileInvariants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_schools_school_type",
                schema: "app",
                table: "schools",
                sql: "school_type IN ('public_secondary', 'public_integrated', 'science_high_school', 'private', 'laboratory', 'other')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_schools_supported_grade_levels",
                schema: "app",
                table: "schools",
                sql: "cardinality(supported_grade_levels) > 0 AND supported_grade_levels <@ ARRAY[7,8,9,10,11,12]::smallint[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_schools_school_type",
                schema: "app",
                table: "schools");

            migrationBuilder.DropCheckConstraint(
                name: "ck_schools_supported_grade_levels",
                schema: "app",
                table: "schools");
        }
    }
}
