using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PenaltyNoticeSeen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PenaltyNoticeSeenUpTo",
                table: "Children",
                type: "INTEGER",
                nullable: true);

            // Penalties booked before the notice existed count as seen: otherwise the first notice would list every
            // penalty since the test phase began. Only deductions count, as in PenaltyNoticeService.
            migrationBuilder.Sql("""
                UPDATE "Children" SET "PenaltyNoticeSeenUpTo" =
                    (SELECT MAX(e."Id") FROM "ChildPointsEntries" AS e
                     WHERE e."ChildId" = "Children"."Id" AND e."Kind" = 'GoalPenalty' AND e."Amount" < 0);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PenaltyNoticeSeenUpTo",
                table: "Children");
        }
    }
}
