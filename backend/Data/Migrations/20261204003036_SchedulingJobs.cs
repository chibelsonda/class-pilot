using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "generation_metadata",
                schema: "app",
                table: "schedule_versions",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.CreateTable(
                name: "schedule_generation_jobs",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    idempotency_key = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "queued"),
                    solver_kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "ortools_cp_sat"),
                    seed = table.Column<int>(type: "integer", nullable: false),
                    time_limit_ms = table.Column<int>(type: "integer", nullable: false),
                    expected_meeting_count = table.Column<int>(type: "integer", nullable: false),
                    problem_snapshot = table.Column<string>(type: "jsonb", nullable: false),
                    baseline_schedule_version_id = table.Column<long>(type: "bigint", nullable: true),
                    regeneration_scope = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "full"),
                    scope_teacher_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_section_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_learning_group_id = table.Column<long>(type: "bigint", nullable: true),
                    available_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    leased_by_worker_id = table.Column<long>(type: "bigint", nullable: true),
                    lease_token = table.Column<Guid>(type: "uuid", nullable: true),
                    leased_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    heartbeat_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    attempt_count = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    max_attempts = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)3),
                    cancel_requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    result_entries = table.Column<string>(type: "jsonb", nullable: true),
                    result_metrics = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'::jsonb"),
                    failure_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    schedule_version_id = table.Column<long>(type: "bigint", nullable: true),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_generation_jobs", x => x.id);
                    table.CheckConstraint("ck_generation_jobs_inputs", "time_limit_ms BETWEEN 1000 AND 300000 AND expected_meeting_count BETWEEN 1 AND 10000 AND attempt_count BETWEEN 0 AND 10 AND max_attempts BETWEEN 1 AND 10");
                    table.CheckConstraint("ck_generation_jobs_scope", "regeneration_scope IN ('full', 'teacher', 'section')");
                    table.CheckConstraint("ck_generation_jobs_status", "status IN ('queued', 'leased', 'result_ready', 'completed', 'infeasible', 'timed_out', 'cancelled', 'failed')");
                    table.ForeignKey(
                        name: "FK_schedule_generation_jobs_academic_terms_school_id_academic_~",
                        columns: x => new { x.school_id, x.academic_term_id },
                        principalSchema: "app",
                        principalTable: "academic_terms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_generation_jobs_schedule_versions_school_id_baseli~",
                        columns: x => new { x.school_id, x.baseline_schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_generation_jobs_schedule_versions_school_id_schedu~",
                        columns: x => new { x.school_id, x.schedule_version_id },
                        principalSchema: "app",
                        principalTable: "schedule_versions",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_generation_jobs_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_generation_jobs_users_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_requested_by_user_id",
                schema: "app",
                table: "schedule_generation_jobs",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_academic_term_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "academic_term_id" },
                unique: true,
                filter: "status IN ('queued', 'leased', 'result_ready')");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_academic_term_id_created~",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "academic_term_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_baseline_schedule_versio~",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "baseline_schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_requested_by_user_id_ide~",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "requested_by_user_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_uuid",
                schema: "app",
                table: "schedule_generation_jobs",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "schedule_generation_jobs",
                schema: "app");

            migrationBuilder.DropColumn(
                name: "generation_metadata",
                schema: "app",
                table: "schedule_versions");
        }
    }
}
