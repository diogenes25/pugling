using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BeuteSitzungsReferenz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<bool>(
                name: "LootChestEarned",
                table: "PracticeSessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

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

            migrationBuilder.AddColumn<int>(
                name: "PracticeSessionId",
                table: "ChildPointsEntries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TestAttemptId",
                table: "ChildPointsEntries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChildPointsEntries_PracticeSessionId",
                table: "ChildPointsEntries",
                column: "PracticeSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ChildPointsEntries_TestAttemptId",
                table: "ChildPointsEntries",
                column: "TestAttemptId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChildPointsEntries_PracticeSessions_PracticeSessionId",
                table: "ChildPointsEntries",
                column: "PracticeSessionId",
                principalTable: "PracticeSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ChildPointsEntries_TestAttempts_TestAttemptId",
                table: "ChildPointsEntries",
                column: "TestAttemptId",
                principalTable: "TestAttempts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChildPointsEntries_PracticeSessions_PracticeSessionId",
                table: "ChildPointsEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_ChildPointsEntries_TestAttempts_TestAttemptId",
                table: "ChildPointsEntries");

            migrationBuilder.DropIndex(
                name: "IX_ChildPointsEntries_PracticeSessionId",
                table: "ChildPointsEntries");

            migrationBuilder.DropIndex(
                name: "IX_ChildPointsEntries_TestAttemptId",
                table: "ChildPointsEntries");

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
                name: "LootChestEarned",
                table: "PracticeSessions");

            migrationBuilder.DropColumn(
                name: "LootStreakAfter",
                table: "PracticeSessions");

            migrationBuilder.DropColumn(
                name: "LootStreakBefore",
                table: "PracticeSessions");

            migrationBuilder.DropColumn(
                name: "PracticeSessionId",
                table: "ChildPointsEntries");

            migrationBuilder.DropColumn(
                name: "TestAttemptId",
                table: "ChildPointsEntries");
        }
    }
}
