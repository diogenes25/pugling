using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeedbackPracticeAnswer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ItemReviewEventId",
                table: "ExerciseFeedbacks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseFeedbacks_ItemReviewEventId",
                table: "ExerciseFeedbacks",
                column: "ItemReviewEventId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExerciseFeedbacks_ItemReviewEvents_ItemReviewEventId",
                table: "ExerciseFeedbacks",
                column: "ItemReviewEventId",
                principalTable: "ItemReviewEvents",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExerciseFeedbacks_ItemReviewEvents_ItemReviewEventId",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_ExerciseFeedbacks_ItemReviewEventId",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropColumn(
                name: "ItemReviewEventId",
                table: "ExerciseFeedbacks");
        }
    }
}
