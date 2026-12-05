using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TeacherPortal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "auth_user_id",
                schema: "app",
                table: "teachers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_teachers_school_id_auth_user_id",
                schema: "app",
                table: "teachers",
                columns: new[] { "school_id", "auth_user_id" },
                unique: true,
                filter: "auth_user_id is not null and archived_at is null");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_teachers_school_id_auth_user_id",
                schema: "app",
                table: "teachers");

            migrationBuilder.DropColumn(
                name: "auth_user_id",
                schema: "app",
                table: "teachers");
        }
    }
}
