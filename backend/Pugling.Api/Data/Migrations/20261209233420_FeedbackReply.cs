using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeedbackReply : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RepliedAt",
                table: "ExerciseFeedbacks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RepliedByAdultId",
                table: "ExerciseFeedbacks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReplySeenAt",
                table: "ExerciseFeedbacks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReplyText",
                table: "ExerciseFeedbacks",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseFeedbacks_RepliedByAdultId",
                table: "ExerciseFeedbacks",
                column: "RepliedByAdultId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExerciseFeedbacks_Adults_RepliedByAdultId",
                table: "ExerciseFeedbacks",
                column: "RepliedByAdultId",
                principalTable: "Adults",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExerciseFeedbacks_Adults_RepliedByAdultId",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_ExerciseFeedbacks_RepliedByAdultId",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropColumn(
                name: "RepliedAt",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropColumn(
                name: "RepliedByAdultId",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropColumn(
                name: "ReplySeenAt",
                table: "ExerciseFeedbacks");

            migrationBuilder.DropColumn(
                name: "ReplyText",
                table: "ExerciseFeedbacks");
        }
    }
}
