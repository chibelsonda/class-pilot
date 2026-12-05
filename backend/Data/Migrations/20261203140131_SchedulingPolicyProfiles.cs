using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingPolicyProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "scheduling_policy_profiles",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    optimization_preset = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "balanced"),
                    max_consecutive_periods = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)4),
                    minimize_teacher_gaps_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)70),
                    minimize_section_gaps_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)70),
                    distribute_subjects_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)80),
                    minimize_room_transfers_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)40),
                    preferred_periods_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)60),
                    reduce_consecutive_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)60),
                    designated_rooms_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)50),
                    balance_early_late_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)35),
                    preserve_existing_weight = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)90),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scheduling_policy_profiles", x => x.id);
                    table.UniqueConstraint("AK_scheduling_policy_profiles_school_id_id", x => new { x.school_id, x.id });
                });

            migrationBuilder.CreateTable(
                name: "academic_term_policy_profiles",
                schema: "app",
                columns: table => new
                {
                    academic_term_id = table.Column<long>(type: "bigint", nullable: false),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    policy_profile_id = table.Column<long>(type: "bigint", nullable: false),
                    assigned_by = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_academic_term_policy_profiles", x => x.academic_term_id);
                    table.ForeignKey(
                        name: "FK_academic_term_policy_profiles_academic_terms_school_id_acad~",
                        columns: x => new { x.school_id, x.academic_term_id },
                        principalSchema: "app",
                        principalTable: "academic_terms",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_academic_term_policy_profiles_scheduling_policy_profiles_sc~",
                        columns: x => new { x.school_id, x.policy_profile_id },
                        principalSchema: "app",
                        principalTable: "scheduling_policy_profiles",
                        principalColumns: new[] { "school_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_academic_term_policy_profiles_school_id_academic_term_id",
                schema: "app",
                table: "academic_term_policy_profiles",
                columns: new[] { "school_id", "academic_term_id" });

            migrationBuilder.CreateIndex(
                name: "IX_academic_term_policy_profiles_school_id_policy_profile_id",
                schema: "app",
                table: "academic_term_policy_profiles",
                columns: new[] { "school_id", "policy_profile_id" });

            migrationBuilder.CreateIndex(
                name: "IX_scheduling_policy_profiles_school_id_name",
                schema: "app",
                table: "scheduling_policy_profiles",
                columns: new[] { "school_id", "name" },
                unique: true,
                filter: "archived_at is null");

            migrationBuilder.CreateIndex(
                name: "IX_scheduling_policy_profiles_uuid",
                schema: "app",
                table: "scheduling_policy_profiles",
                column: "uuid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "academic_term_policy_profiles",
                schema: "app");

            migrationBuilder.DropTable(
                name: "scheduling_policy_profiles",
                schema: "app");
        }
    }
}
