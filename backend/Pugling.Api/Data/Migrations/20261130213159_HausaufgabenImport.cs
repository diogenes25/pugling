using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class HausaufgabenImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "LastImportOn",
                table: "SchoolAccounts",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SchoolHomeworkImports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChildId = table.Column<int>(type: "INTEGER", nullable: false),
                    WebUntisId = table.Column<long>(type: "INTEGER", nullable: false),
                    HomeworkId = table.Column<int>(type: "INTEGER", nullable: true),
                    ImportedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolHomeworkImports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SchoolHomeworkImports_Children_ChildId",
                        column: x => x.ChildId,
                        principalTable: "Children",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SchoolHomeworkImports_Homeworks_HomeworkId",
                        column: x => x.HomeworkId,
                        principalTable: "Homeworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolHomeworkImports_ChildId_WebUntisId",
                table: "SchoolHomeworkImports",
                columns: new[] { "ChildId", "WebUntisId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolHomeworkImports_HomeworkId",
                table: "SchoolHomeworkImports",
                column: "HomeworkId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SchoolHomeworkImports");

            migrationBuilder.DropColumn(
                name: "LastImportOn",
                table: "SchoolAccounts");
        }
    }
}
