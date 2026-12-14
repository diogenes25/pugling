using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BeuteSerieSpaltenGestrichen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LootChestEarned",
                table: "TestAttempts");

            migrationBuilder.DropColumn(
                name: "LootStreakAfter",
                table: "TestAttempts");

            migrationBuilder.DropColumn(
                name: "LootStreakBefore",
                table: "TestAttempts");

            migrationBuilder.DropColumn(
                name: "LootStreakAfter",
                table: "PracticeSessions");

            migrationBuilder.DropColumn(
                name: "LootStreakBefore",
                table: "PracticeSessions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LootChestEarned",
                table: "TestAttempts",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "LootStreakAfter",
                table: "TestAttempts",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LootStreakBefore",
                table: "TestAttempts",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LootStreakAfter",
                table: "PracticeSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LootStreakBefore",
                table: "PracticeSessions",
                type: "INTEGER",
                nullable: true);
        }
    }
}
