using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyTaskHomework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HomeworkId",
                table: "DailyTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyTasks_HomeworkId",
                table: "DailyTasks",
                column: "HomeworkId");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyTasks_Homeworks_HomeworkId",
                table: "DailyTasks",
                column: "HomeworkId",
                principalTable: "Homeworks",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyTasks_Homeworks_HomeworkId",
                table: "DailyTasks");

            migrationBuilder.DropIndex(
                name: "IX_DailyTasks_HomeworkId",
                table: "DailyTasks");

            migrationBuilder.DropColumn(
                name: "HomeworkId",
                table: "DailyTasks");
        }
    }
}
