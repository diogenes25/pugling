using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyPlanBonus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BonusExerciseTitle",
                table: "DailyPlans",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BonusPositionId",
                table: "DailyPlans",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BonusReason",
                table: "DailyPlans",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BonusExerciseTitle",
                table: "DailyPlans");

            migrationBuilder.DropColumn(
                name: "BonusPositionId",
                table: "DailyPlans");

            migrationBuilder.DropColumn(
                name: "BonusReason",
                table: "DailyPlans");
        }
    }
}
