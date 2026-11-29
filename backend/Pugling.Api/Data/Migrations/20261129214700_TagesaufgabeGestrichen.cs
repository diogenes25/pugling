using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TagesaufgabeGestrichen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "StruckAt",
                table: "DailyTasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TasksPlanned",
                table: "DailyEvaluations",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TasksStruck",
                table: "DailyEvaluations",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StruckAt",
                table: "DailyTasks");

            migrationBuilder.DropColumn(
                name: "TasksPlanned",
                table: "DailyEvaluations");

            migrationBuilder.DropColumn(
                name: "TasksStruck",
                table: "DailyEvaluations");
        }
    }
}
