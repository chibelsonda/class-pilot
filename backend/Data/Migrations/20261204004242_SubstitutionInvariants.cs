using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SubstitutionInvariants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_schedule_exceptions_requirements",
                schema: "app",
                table: "schedule_exceptions",
                sql: "(exception_type = 'substitution' and teacher_absence_id is not null) or (exception_type = 'room_change' and replacement_room_id is not null and teacher_absence_id is null) or (exception_type = 'cancellation' and replacement_room_id is null)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_schedule_exceptions_requirements",
                schema: "app",
                table: "schedule_exceptions");
        }
    }
}
