using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchoolInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "school_invitations",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    school_id = table.Column<long>(type: "bigint", nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    role_id = table.Column<long>(type: "bigint", nullable: false),
                    token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "pending"),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    invited_by = table.Column<long>(type: "bigint", nullable: false),
                    accepted_by = table.Column<long>(type: "bigint", nullable: true),
                    accepted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    delivery_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "pending"),
                    delivery_attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    last_delivery_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    delivered_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_delivery_error = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_school_invitations", x => x.id);
                    table.CheckConstraint("ck_school_invitations_delivery_attempts", "delivery_attempts BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "FK_school_invitations_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "app",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_school_invitations_schools_school_id",
                        column: x => x.school_id,
                        principalSchema: "app",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_school_invitations_users_accepted_by",
                        column: x => x.accepted_by,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_school_invitations_users_invited_by",
                        column: x => x.invited_by,
                        principalSchema: "app",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_school_invitations_accepted_by",
                schema: "app",
                table: "school_invitations",
                column: "accepted_by");

            migrationBuilder.CreateIndex(
                name: "IX_school_invitations_invited_by",
                schema: "app",
                table: "school_invitations",
                column: "invited_by");

            migrationBuilder.CreateIndex(
                name: "IX_school_invitations_role_id",
                schema: "app",
                table: "school_invitations",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_school_invitations_school_id_email",
                schema: "app",
                table: "school_invitations",
                columns: new[] { "school_id", "email" },
                unique: true,
                filter: "status = 'pending'");

            migrationBuilder.CreateIndex(
                name: "IX_school_invitations_token_hash",
                schema: "app",
                table: "school_invitations",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_school_invitations_uuid",
                schema: "app",
                table: "school_invitations",
                column: "uuid",
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO app.roles (uuid, code, name, is_platform_role)
                VALUES
                    (gen_random_uuid(), 'school_administrator', 'School Administrator', false),
                    (gen_random_uuid(), 'principal', 'Principal', false),
                    (gen_random_uuid(), 'school_scheduler', 'School Scheduler', false),
                    (gen_random_uuid(), 'department_head', 'Department Head', false),
                    (gen_random_uuid(), 'teacher', 'Teacher', false),
                    (gen_random_uuid(), 'viewer', 'Viewer', false)
                ON CONFLICT (code) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "school_invitations",
                schema: "app");
        }
    }
}
