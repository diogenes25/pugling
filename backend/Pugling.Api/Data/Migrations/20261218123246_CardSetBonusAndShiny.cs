using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CardSetBonusAndShiny : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsShiny",
                table: "CollectedCards",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CardSetBonuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChildId = table.Column<int>(type: "INTEGER", nullable: false),
                    SeriesUnitId = table.Column<int>(type: "INTEGER", nullable: false),
                    Coins = table.Column<int>(type: "INTEGER", nullable: false),
                    ClaimedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardSetBonuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CardSetBonuses_Children_ChildId",
                        column: x => x.ChildId,
                        principalTable: "Children",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CardSetBonuses_SeriesUnits_SeriesUnitId",
                        column: x => x.SeriesUnitId,
                        principalTable: "SeriesUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CardSetBonuses_ChildId_SeriesUnitId",
                table: "CardSetBonuses",
                columns: new[] { "ChildId", "SeriesUnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CardSetBonuses_SeriesUnitId",
                table: "CardSetBonuses",
                column: "SeriesUnitId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CardSetBonuses");

            migrationBuilder.DropColumn(
                name: "IsShiny",
                table: "CollectedCards");
        }
    }
}
