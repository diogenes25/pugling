using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PenaltyMadeGood : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "MadeGoodAt",
                table: "PositionGoalPenalties",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MadeGoodAt",
                table: "DailyTaskPenalties",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MadeGoodAt",
                table: "PositionGoalPenalties");

            migrationBuilder.DropColumn(
                name: "MadeGoodAt",
                table: "DailyTaskPenalties");
        }
    }
}
