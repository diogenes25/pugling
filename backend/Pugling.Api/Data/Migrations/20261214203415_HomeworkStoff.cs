using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class HomeworkStoff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StoffSeriesUnitId",
                table: "Homeworks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoffWordFrom",
                table: "Homeworks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoffWordTo",
                table: "Homeworks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Homeworks_StoffSeriesUnitId",
                table: "Homeworks",
                column: "StoffSeriesUnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_Homeworks_SeriesUnits_StoffSeriesUnitId",
                table: "Homeworks",
                column: "StoffSeriesUnitId",
                principalTable: "SeriesUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Homeworks_SeriesUnits_StoffSeriesUnitId",
                table: "Homeworks");

            migrationBuilder.DropIndex(
                name: "IX_Homeworks_StoffSeriesUnitId",
                table: "Homeworks");

            migrationBuilder.DropColumn(
                name: "StoffSeriesUnitId",
                table: "Homeworks");

            migrationBuilder.DropColumn(
                name: "StoffWordFrom",
                table: "Homeworks");

            migrationBuilder.DropColumn(
                name: "StoffWordTo",
                table: "Homeworks");
        }
    }
}
