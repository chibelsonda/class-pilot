using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotificationOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_notifications_recipient_user_id",
                schema: "app",
                table: "notifications",
                column: "recipient_user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_notification_preferences_users_user_id",
                schema: "app",
                table: "notification_preferences",
                column: "user_id",
                principalSchema: "app",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_schools_school_id",
                schema: "app",
                table: "notifications",
                column: "school_id",
                principalSchema: "app",
                principalTable: "schools",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_users_recipient_user_id",
                schema: "app",
                table: "notifications",
                column: "recipient_user_id",
                principalSchema: "app",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_notification_preferences_users_user_id",
                schema: "app",
                table: "notification_preferences");

            migrationBuilder.DropForeignKey(
                name: "FK_notifications_schools_school_id",
                schema: "app",
                table: "notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_notifications_users_recipient_user_id",
                schema: "app",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "IX_notifications_recipient_user_id",
                schema: "app",
                table: "notifications");

        }
    }
}
