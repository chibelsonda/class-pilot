using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Subscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "subscription_plans",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "PHP"),
                    monthly_price_minor = table.Column<long>(type: "bigint", nullable: true),
                    annual_price_minor = table.Column<long>(type: "bigint", nullable: true),
                    trial_days = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    is_default_trial = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    sort_order = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_plans", x => x.id);
                    table.CheckConstraint("ck_subscription_plans_annual_price", "annual_price_minor IS NULL OR annual_price_minor >= 0");
                    table.CheckConstraint("ck_subscription_plans_code", "code ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_subscription_plans_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_subscription_plans_monthly_price", "monthly_price_minor IS NULL OR monthly_price_minor >= 0");
                    table.CheckConstraint("ck_subscription_plans_name", "length(trim(name)) BETWEEN 2 AND 80");
                    table.CheckConstraint("ck_subscription_plans_trial_days", "trial_days BETWEEN 0 AND 90");
                });

            migrationBuilder.CreateTable(
                name: "billing_requests",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_plan_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_interval = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "pending"),
                    notes = table.Column<string>(type: "text", nullable: true),
                    requested_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    reviewed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    review_notes = table.Column<string>(type: "text", nullable: true),
                    external_reference = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_billing_requests", x => x.id);
                    table.CheckConstraint("ck_billing_requests_notes", "notes IS NULL OR length(notes) <= 1000");
                    table.CheckConstraint("ck_billing_requests_review_notes", "review_notes IS NULL OR length(review_notes) <= 1000");
                    table.ForeignKey(
                        name: "FK_billing_requests_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_billing_requests_subscription_plans_requested_plan_id",
                        column: x => x.requested_plan_id,
                        principalSchema: "app",
                        principalTable: "subscription_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_billing_requests_users_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_billing_requests_users_reviewed_by_user_id",
                        column: x => x.reviewed_by_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "subscription_plan_entitlements",
                schema: "app",
                columns: table => new
                {
                    plan_id = table.Column<long>(type: "bigint", nullable: false),
                    entitlement_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    limit_value = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_plan_entitlements", x => new { x.plan_id, x.entitlement_key });
                    table.CheckConstraint("ck_subscription_plan_entitlements_key", "entitlement_key ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_subscription_plan_entitlements_limit", "limit_value IS NULL OR limit_value >= 0");
                    table.ForeignKey(
                        name: "FK_subscription_plan_entitlements_subscription_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "app",
                        principalTable: "subscription_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "subscriptions",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    plan_id = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    billing_interval = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "monthly"),
                    starts_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    trial_ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    current_period_ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    grace_ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    provider_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "manual"),
                    external_reference = table.Column<string>(type: "text", nullable: true),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    canceled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscriptions", x => x.id);
                    table.CheckConstraint("ck_subscriptions_grace_ends", "grace_ends_at IS NULL OR current_period_ends_at IS NOT NULL");
                    table.CheckConstraint("ck_subscriptions_period_ends", "current_period_ends_at IS NULL OR current_period_ends_at > starts_at");
                    table.CheckConstraint("ck_subscriptions_provider_code", "provider_code ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_subscriptions_trial_ends", "trial_ends_at IS NULL OR trial_ends_at > starts_at");
                    table.ForeignKey(
                        name: "FK_subscriptions_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_subscriptions_subscription_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "app",
                        principalTable: "subscription_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_subscriptions_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "subscription_entitlements",
                schema: "app",
                columns: table => new
                {
                    subscription_id = table.Column<long>(type: "bigint", nullable: false),
                    entitlement_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    enabled = table.Column<bool>(type: "boolean", nullable: true),
                    limit_value = table.Column<int>(type: "integer", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_entitlements", x => new { x.subscription_id, x.entitlement_key });
                    table.CheckConstraint("ck_subscription_entitlements_limit", "limit_value IS NULL OR limit_value >= 0");
                    table.CheckConstraint("ck_subscription_entitlements_value", "enabled IS NOT NULL OR limit_value IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_subscription_entitlements_subscriptions_subscription_id",
                        column: x => x.subscription_id,
                        principalSchema: "app",
                        principalTable: "subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_billing_requests_requested_by_user_id",
                schema: "app",
                table: "billing_requests",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_billing_requests_requested_plan_id",
                schema: "app",
                table: "billing_requests",
                column: "requested_plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_billing_requests_reviewed_by_user_id",
                schema: "app",
                table: "billing_requests",
                column: "reviewed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_billing_requests_school_id",
                schema: "app",
                table: "billing_requests",
                column: "school_id",
                unique: true,
                filter: "status = 'pending'");

            migrationBuilder.CreateIndex(
                name: "IX_billing_requests_school_id_created_at",
                schema: "app",
                table: "billing_requests",
                columns: new[] { "school_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_billing_requests_uuid",
                schema: "app",
                table: "billing_requests",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subscription_plans_code",
                schema: "app",
                table: "subscription_plans",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subscription_plans_is_default_trial",
                schema: "app",
                table: "subscription_plans",
                column: "is_default_trial",
                unique: true,
                filter: "is_default_trial AND is_active");

            migrationBuilder.CreateIndex(
                name: "IX_subscription_plans_uuid",
                schema: "app",
                table: "subscription_plans",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_created_by_user_id",
                schema: "app",
                table: "subscriptions",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_plan_id",
                schema: "app",
                table: "subscriptions",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_school_id",
                schema: "app",
                table: "subscriptions",
                column: "school_id",
                unique: true,
                filter: "status IN ('trialing', 'active', 'grace_period')");

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_school_id_created_at",
                schema: "app",
                table: "subscriptions",
                columns: new[] { "school_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_uuid",
                schema: "app",
                table: "subscriptions",
                column: "uuid",
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO app.subscription_plans
                    (code, name, description, trial_days, is_default_trial, sort_order)
                VALUES
                    ('starter', 'Starter', 'Core scheduling for smaller school teams.', 0, false, 10),
                    ('professional', 'Professional', 'Full scheduling operations, imports, and reporting.', 30, true, 20),
                    ('enterprise', 'Enterprise', 'Expanded limits and advanced platform support.', 30, false, 30)
                ON CONFLICT (code) DO NOTHING;

                INSERT INTO app.subscription_plan_entitlements
                    (plan_id, entitlement_key, enabled, limit_value)
                SELECT plan.id, entitlement.entitlement_key, entitlement.enabled, entitlement.limit_value
                FROM app.subscription_plans plan
                CROSS JOIN LATERAL (
                    VALUES
                        ('max_teachers', true, CASE plan.code WHEN 'starter' THEN 40 WHEN 'professional' THEN 150 ELSE 1000 END),
                        ('max_sections', true, CASE plan.code WHEN 'starter' THEN 20 WHEN 'professional' THEN 80 ELSE 500 END),
                        ('max_users', true, CASE plan.code WHEN 'starter' THEN 10 WHEN 'professional' THEN 50 ELSE 500 END),
                        ('max_schedule_versions', true, CASE plan.code WHEN 'starter' THEN 20 WHEN 'professional' THEN 100 ELSE 1000 END),
                        ('imports', plan.code <> 'starter', NULL::integer),
                        ('reports', true, NULL::integer),
                        ('advanced_solver', plan.code = 'enterprise', NULL::integer)
                ) AS entitlement(entitlement_key, enabled, limit_value)
                ON CONFLICT (plan_id, entitlement_key) DO NOTHING;

                INSERT INTO app.subscriptions
                    (school_id, plan_id, status, starts_at, trial_ends_at)
                SELECT school.id, plan.id, 'trialing', now(), now() + make_interval(days => plan.trial_days)
                FROM app.schools school
                CROSS JOIN app.subscription_plans plan
                WHERE plan.is_default_trial
                  AND plan.is_active
                  AND NOT EXISTS (
                      SELECT 1 FROM app.subscriptions subscription
                      WHERE subscription.school_id = school.id
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "billing_requests",
                schema: "app");

            migrationBuilder.DropTable(
                name: "subscription_entitlements",
                schema: "app");

            migrationBuilder.DropTable(
                name: "subscription_plan_entitlements",
                schema: "app");

            migrationBuilder.DropTable(
                name: "subscriptions",
                schema: "app");

            migrationBuilder.DropTable(
                name: "subscription_plans",
                schema: "app");
        }
    }
}
