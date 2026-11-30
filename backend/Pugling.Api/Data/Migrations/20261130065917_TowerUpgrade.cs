using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TowerUpgrade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ConsumedAt",
                table: "TowerGameRunItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Slot",
                table: "TowerGameRunItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TowerUpgradeRounds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RunId = table.Column<int>(type: "INTEGER", nullable: false),
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Succeeded = table.Column<bool>(type: "INTEGER", nullable: false),
                    Points = table.Column<int>(type: "INTEGER", nullable: false),
                    ConcurrencyStamp = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TowerUpgradeRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TowerUpgradeRounds_TowerGameRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "TowerGameRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TowerUpgradeWords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RoundId = table.Column<int>(type: "INTEGER", nullable: false),
                    RunItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    Order = table.Column<int>(type: "INTEGER", nullable: false),
                    Ease = table.Column<string>(type: "TEXT", nullable: false),
                    AnsweredAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Correct = table.Column<bool>(type: "INTEGER", nullable: false),
                    Points = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TowerUpgradeWords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TowerUpgradeWords_TowerGameRunItems_RunItemId",
                        column: x => x.RunItemId,
                        principalTable: "TowerGameRunItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TowerUpgradeWords_TowerUpgradeRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "TowerUpgradeRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TowerUpgradeRounds_RunId",
                table: "TowerUpgradeRounds",
                column: "RunId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TowerUpgradeWords_RoundId_Order",
                table: "TowerUpgradeWords",
                columns: new[] { "RoundId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TowerUpgradeWords_RunItemId",
                table: "TowerUpgradeWords",
                column: "RunItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TowerUpgradeWords");

            migrationBuilder.DropTable(
                name: "TowerUpgradeRounds");

            migrationBuilder.DropColumn(
                name: "ConsumedAt",
                table: "TowerGameRunItems");

            migrationBuilder.DropColumn(
                name: "Slot",
                table: "TowerGameRunItems");
        }
    }
}
