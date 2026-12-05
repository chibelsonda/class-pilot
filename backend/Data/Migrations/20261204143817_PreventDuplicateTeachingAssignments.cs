using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PreventDuplicateTeachingAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ux_teaching_assignments_active_learning_group",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "academic_term_id", "subject_id", "learning_group_id" },
                unique: true,
                filter: "learning_group_id IS NOT NULL AND is_active = true AND archived_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_teaching_assignments_active_section",
                schema: "app",
                table: "teaching_assignments",
                columns: new[] { "school_id", "academic_term_id", "subject_id", "section_id" },
                unique: true,
                filter: "section_id IS NOT NULL AND is_active = true AND archived_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_teaching_assignments_active_learning_group",
                schema: "app",
                table: "teaching_assignments");

            migrationBuilder.DropIndex(
                name: "ux_teaching_assignments_active_section",
                schema: "app",
                table: "teaching_assignments");
        }
    }
}
