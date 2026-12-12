using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class VaterTagesaufgabe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AddedByAdultId",
                table: "DailyTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyTasks_AddedByAdultId",
                table: "DailyTasks",
                column: "AddedByAdultId");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyTasks_Adults_AddedByAdultId",
                table: "DailyTasks",
                column: "AddedByAdultId",
                principalTable: "Adults",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyTasks_Adults_AddedByAdultId",
                table: "DailyTasks");

            migrationBuilder.DropIndex(
                name: "IX_DailyTasks_AddedByAdultId",
                table: "DailyTasks");

            migrationBuilder.DropColumn(
                name: "AddedByAdultId",
                table: "DailyTasks");
        }
    }
}
