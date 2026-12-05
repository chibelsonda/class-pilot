using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchoolProfileFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "address",
                schema: "app",
                table: "schools",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_email",
                schema: "app",
                table: "schools",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_phone",
                schema: "app",
                table: "schools",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "district",
                schema: "app",
                table: "schools",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "logo_path",
                schema: "app",
                table: "schools",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "region",
                schema: "app",
                table: "schools",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "school_head_name",
                schema: "app",
                table: "schools",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "schools_division",
                schema: "app",
                table: "schools",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<short[]>(
                name: "supported_grade_levels",
                schema: "app",
                table: "schools",
                type: "smallint[]",
                nullable: false,
                defaultValueSql: "ARRAY[7,8,9,10,11,12]::smallint[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "address",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "contact_email",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "contact_phone",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "district",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "logo_path",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "region",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "school_head_name",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "schools_division",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "supported_grade_levels",
                schema: "app",
                table: "schools");
        }
    }
}
