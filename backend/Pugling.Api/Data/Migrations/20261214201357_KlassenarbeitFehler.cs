using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlassenarbeitFehler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KlassenarbeitFehlerListe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KlassenarbeitId = table.Column<int>(type: "INTEGER", nullable: false),
                    Text = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Art = table.Column<string>(type: "TEXT", nullable: false),
                    ExerciseId = table.Column<int>(type: "INTEGER", nullable: true),
                    ItemIndex = table.Column<int>(type: "INTEGER", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlassenarbeitFehlerListe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KlassenarbeitFehlerListe_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_KlassenarbeitFehlerListe_Klassenarbeiten_KlassenarbeitId",
                        column: x => x.KlassenarbeitId,
                        principalTable: "Klassenarbeiten",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KlassenarbeitFehlerListe_ExerciseId",
                table: "KlassenarbeitFehlerListe",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_KlassenarbeitFehlerListe_KlassenarbeitId",
                table: "KlassenarbeitFehlerListe",
                column: "KlassenarbeitId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KlassenarbeitFehlerListe");
        }
    }
}
