using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeWorkloadPolicyColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "WorkdayMinutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "workday_minutes");

            migrationBuilder.RenameColumn(
                name: "ReviewedOn",
                schema: "app",
                table: "workload_policy_versions",
                newName: "reviewed_on");

            migrationBuilder.RenameColumn(
                name: "OverloadWeeklyCeilingMinutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "overload_weekly_ceiling_minutes");

            migrationBuilder.RenameColumn(
                name: "OverloadDailyCeilingMinutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "overload_daily_ceiling_minutes");

            migrationBuilder.RenameColumn(
                name: "OrdinaryWeeklyMinutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "ordinary_weekly_minutes");

            migrationBuilder.RenameColumn(
                name: "OrdinaryDailyMinutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "ordinary_daily_minutes");

            migrationBuilder.RenameColumn(
                name: "EffectiveFrom",
                schema: "app",
                table: "workload_policy_versions",
                newName: "effective_from");

            migrationBuilder.RenameColumn(
                name: "ClassAdvisingDailyMinutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "class_advising_daily_minutes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "workday_minutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "WorkdayMinutes");

            migrationBuilder.RenameColumn(
                name: "reviewed_on",
                schema: "app",
                table: "workload_policy_versions",
                newName: "ReviewedOn");

            migrationBuilder.RenameColumn(
                name: "overload_weekly_ceiling_minutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "OverloadWeeklyCeilingMinutes");

            migrationBuilder.RenameColumn(
                name: "overload_daily_ceiling_minutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "OverloadDailyCeilingMinutes");

            migrationBuilder.RenameColumn(
                name: "ordinary_weekly_minutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "OrdinaryWeeklyMinutes");

            migrationBuilder.RenameColumn(
                name: "ordinary_daily_minutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "OrdinaryDailyMinutes");

            migrationBuilder.RenameColumn(
                name: "effective_from",
                schema: "app",
                table: "workload_policy_versions",
                newName: "EffectiveFrom");

            migrationBuilder.RenameColumn(
                name: "class_advising_daily_minutes",
                schema: "app",
                table: "workload_policy_versions",
                newName: "ClassAdvisingDailyMinutes");
        }
    }
}
