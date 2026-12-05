using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AcademicTermSchoolOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_academic_terms_school_id",
                schema: "app",
                table: "academic_terms",
                column: "school_id");

            migrationBuilder.AddForeignKey(
                name: "FK_academic_terms_schools_school_id",
                schema: "app",
                table: "academic_terms",
                column: "school_id",
                principalSchema: "app",
                principalTable: "schools",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_academic_terms_schools_school_id",
                schema: "app",
                table: "academic_terms");

            migrationBuilder.DropIndex(
                name: "IX_academic_terms_school_id",
                schema: "app",
                table: "academic_terms");
        }
    }
}
