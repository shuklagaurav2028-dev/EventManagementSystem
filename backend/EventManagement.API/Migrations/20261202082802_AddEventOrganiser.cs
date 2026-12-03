using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventManagement.API.Migrations
{
    /// <inheritdoc />
    public partial class AddEventOrganiser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OrganiserId",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_OrganiserId",
                table: "Events",
                column: "OrganiserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Users_OrganiserId",
                table: "Events",
                column: "OrganiserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Events_Users_OrganiserId",
                table: "Events");

            migrationBuilder.DropIndex(
                name: "IX_Events_OrganiserId",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "OrganiserId",
                table: "Events");
        }
    }
}
