using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class StundenplanQuelle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "TimetableEntries",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Topic",
                table: "TimetableEntries",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            // Every entry so far was entered by hand (B-1445): an import must never replace them.
            migrationBuilder.Sql("UPDATE TimetableEntries SET Source = 'Manual';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "TimetableEntries");

            migrationBuilder.DropColumn(
                name: "Topic",
                table: "TimetableEntries");
        }
    }
}
