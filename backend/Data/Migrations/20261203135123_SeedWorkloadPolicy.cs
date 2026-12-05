using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedWorkloadPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "app",
                table: "workload_policy_versions",
                columns: new[] { "id", "class_advising_daily_minutes", "code", "created_at", "effective_from", "implementation_source_url", "ordinary_daily_minutes", "ordinary_weekly_minutes", "overload_daily_ceiling_minutes", "overload_weekly_ceiling_minutes", "reviewed_on", "source_reference", "source_url", "title", "uuid", "workday_minutes" },
                values: new object[] { 1L, 60, "deped_do_005_2024", new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), new DateOnly(2024, 4, 29), "https://www.deped.gov.ph/wp-content/uploads/DM_s2024_053.pdf", 360, 1800, 480, 2400, new DateOnly(2026, 12, 2), "DepEd Order No. 005, s. 2024 and DepEd Memorandum No. 053, s. 2024", "https://www.deped.gov.ph/wp-content/uploads/DO_s2024_005.pdf", "DepEd public-school teacher workload under DO 005, s. 2024", new Guid("f6dc8c9c-5f9d-4eb8-9f5f-6cf6a8b6c7e2"), 480 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "app",
                table: "workload_policy_versions",
                keyColumn: "id",
                keyValue: 1L);
        }
    }
}
