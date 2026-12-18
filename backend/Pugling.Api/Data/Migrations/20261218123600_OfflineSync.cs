using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OfflineSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OfflineSyncRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChildId = table.Column<int>(type: "INTEGER", nullable: false),
                    ClientId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Kind = table.Column<string>(type: "TEXT", nullable: false),
                    PackNonce = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    TowerGameRunId = table.Column<int>(type: "INTEGER", nullable: true),
                    SyncedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfflineSyncRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OfflineSyncRecords_Children_ChildId",
                        column: x => x.ChildId,
                        principalTable: "Children",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OfflineSyncRecords_TowerGameRuns_TowerGameRunId",
                        column: x => x.TowerGameRunId,
                        principalTable: "TowerGameRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OfflineSyncRecords_ChildId_ClientId",
                table: "OfflineSyncRecords",
                columns: new[] { "ChildId", "ClientId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OfflineSyncRecords_TowerGameRunId",
                table: "OfflineSyncRecords",
                column: "TowerGameRunId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OfflineSyncRecords");
        }
    }
}
