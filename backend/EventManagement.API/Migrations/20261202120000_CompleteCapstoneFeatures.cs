using System;
using EventManagement.API.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventManagement.API.Migrations
{
    /// <summary>
    /// Phase 2-4: event lifecycle + category, booking relations / waitlist / attendance,
    /// unique active registration per user, password reset, notifications.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261202120000_CompleteCapstoneFeatures")]
    public partial class CompleteCapstoneFeatures : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------------------------------------------------------------- Users
            migrationBuilder.Sql("UPDATE [Users] SET [Email] = LOWER(LTRIM(RTRIM([Email])))");

            migrationBuilder.AlterColumn<string>(
                name: "Email", table: "Users", type: "nvarchar(256)", maxLength: 256,
                nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "FullName", table: "Users", type: "nvarchar(150)", maxLength: 150,
                nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "ResetTokenHash", table: "Users", type: "nvarchar(max)", nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResetTokenExpiry", table: "Users", type: "datetime2", nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email", table: "Users", column: "Email", unique: true);

            // ---------------------------------------------------------------- Events
            migrationBuilder.AddColumn<string>(
                name: "Category", table: "Events", type: "nvarchar(100)", maxLength: 100,
                nullable: false, defaultValue: "General");

            migrationBuilder.AddColumn<string>(
                name: "Status", table: "Events", type: "nvarchar(20)", maxLength: 20,
                nullable: false, defaultValue: "Draft");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt", table: "Events", type: "datetime2",
                nullable: false, defaultValueSql: "GETUTCDATE()");

            // Old IsActive flag -> new lifecycle status
            migrationBuilder.Sql(
                "UPDATE [Events] SET [Status] = CASE WHEN [IsActive] = 1 THEN 'Published' ELSE 'Cancelled' END");

            migrationBuilder.DropColumn(name: "IsActive", table: "Events");

            // ---------------------------------------------------------------- Bookings
            // clean legacy data so the new constraints can be created
            migrationBuilder.Sql(
                "DELETE FROM [Bookings] WHERE [EventId] NOT IN (SELECT [Id] FROM [Events]) " +
                "OR [UserId] NOT IN (SELECT [Id] FROM [Users])");

            migrationBuilder.Sql(
                "UPDATE [Bookings] SET [Status] = 'Cancelled' " +
                "WHERE [Status] <> 'Cancelled' AND [Id] NOT IN " +
                "(SELECT MIN([Id]) FROM [Bookings] WHERE [Status] <> 'Cancelled' GROUP BY [EventId], [UserId])");

            migrationBuilder.AlterColumn<string>(
                name: "Status", table: "Bookings", type: "nvarchar(20)", maxLength: 20,
                nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt", table: "Bookings", type: "datetime2", nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Attended", table: "Bookings", type: "bit", nullable: false, defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckInTime", table: "Bookings", type: "datetime2", nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReminderSent", table: "Bookings", type: "bit", nullable: false, defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_UserId", table: "Bookings", column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_EventId_UserId", table: "Bookings",
                columns: new[] { "EventId", "UserId" }, unique: true,
                filter: "[Status] <> 'Cancelled'");

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_Events_EventId", table: "Bookings", column: "EventId",
                principalTable: "Events", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_Users_UserId", table: "Bookings", column: "UserId",
                principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            // ---------------------------------------------------------------- Notifications
            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId", column: x => x.UserId,
                        principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead", table: "Notifications", columns: new[] { "UserId", "IsRead" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Notifications");

            migrationBuilder.DropForeignKey(name: "FK_Bookings_Events_EventId", table: "Bookings");
            migrationBuilder.DropForeignKey(name: "FK_Bookings_Users_UserId", table: "Bookings");
            migrationBuilder.DropIndex(name: "IX_Bookings_EventId_UserId", table: "Bookings");
            migrationBuilder.DropIndex(name: "IX_Bookings_UserId", table: "Bookings");
            migrationBuilder.DropColumn(name: "CancelledAt", table: "Bookings");
            migrationBuilder.DropColumn(name: "Attended", table: "Bookings");
            migrationBuilder.DropColumn(name: "CheckInTime", table: "Bookings");
            migrationBuilder.DropColumn(name: "ReminderSent", table: "Bookings");
            migrationBuilder.AlterColumn<string>(
                name: "Status", table: "Bookings", type: "nvarchar(max)", nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(20)", oldMaxLength: 20);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive", table: "Events", type: "bit", nullable: false, defaultValue: true);
            migrationBuilder.Sql("UPDATE [Events] SET [IsActive] = CASE WHEN [Status] = 'Cancelled' THEN 0 ELSE 1 END");
            migrationBuilder.DropColumn(name: "Category", table: "Events");
            migrationBuilder.DropColumn(name: "Status", table: "Events");
            migrationBuilder.DropColumn(name: "CreatedAt", table: "Events");

            migrationBuilder.DropIndex(name: "IX_Users_Email", table: "Users");
            migrationBuilder.DropColumn(name: "ResetTokenHash", table: "Users");
            migrationBuilder.DropColumn(name: "ResetTokenExpiry", table: "Users");
            migrationBuilder.AlterColumn<string>(
                name: "FullName", table: "Users", type: "nvarchar(max)", nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(150)", oldMaxLength: 150);
            migrationBuilder.AlterColumn<string>(
                name: "Email", table: "Users", type: "nvarchar(max)", nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(256)", oldMaxLength: 256);
        }
    }
}
