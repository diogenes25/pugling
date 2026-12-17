using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pugling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AnsichtBonusLaeufe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MixedReviewRuns_ChildId",
                table: "MixedReviewRuns");

            migrationBuilder.DropIndex(
                name: "IX_ExtraTrainingRuns_ChildId_ExerciseId",
                table: "ExtraTrainingRuns");

            migrationBuilder.AddColumn<bool>(
                name: "Impersonated",
                table: "MixedReviewRuns",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ImpersonatorAccountId",
                table: "MixedReviewRuns",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Impersonated",
                table: "ExtraTrainingRuns",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ImpersonatorAccountId",
                table: "ExtraTrainingRuns",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MixedReviewRuns_ChildId",
                table: "MixedReviewRuns",
                column: "ChildId",
                unique: true,
                filter: "[CompletedAt] IS NULL AND [Impersonated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MixedReviewRuns_ChildId_ImpersonatorAccountId",
                table: "MixedReviewRuns",
                columns: new[] { "ChildId", "ImpersonatorAccountId" },
                unique: true,
                filter: "[CompletedAt] IS NULL AND [Impersonated] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ExtraTrainingRuns_ChildId_ExerciseId",
                table: "ExtraTrainingRuns",
                columns: new[] { "ChildId", "ExerciseId" },
                unique: true,
                filter: "[CompletedAt] IS NULL AND [Impersonated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ExtraTrainingRuns_ChildId_ExerciseId_ImpersonatorAccountId",
                table: "ExtraTrainingRuns",
                columns: new[] { "ChildId", "ExerciseId", "ImpersonatorAccountId" },
                unique: true,
                filter: "[CompletedAt] IS NULL AND [Impersonated] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MixedReviewRuns_ChildId",
                table: "MixedReviewRuns");

            migrationBuilder.DropIndex(
                name: "IX_MixedReviewRuns_ChildId_ImpersonatorAccountId",
                table: "MixedReviewRuns");

            migrationBuilder.DropIndex(
                name: "IX_ExtraTrainingRuns_ChildId_ExerciseId",
                table: "ExtraTrainingRuns");

            migrationBuilder.DropIndex(
                name: "IX_ExtraTrainingRuns_ChildId_ExerciseId_ImpersonatorAccountId",
                table: "ExtraTrainingRuns");

            migrationBuilder.DropColumn(
                name: "Impersonated",
                table: "MixedReviewRuns");

            migrationBuilder.DropColumn(
                name: "ImpersonatorAccountId",
                table: "MixedReviewRuns");

            migrationBuilder.DropColumn(
                name: "Impersonated",
                table: "ExtraTrainingRuns");

            migrationBuilder.DropColumn(
                name: "ImpersonatorAccountId",
                table: "ExtraTrainingRuns");

            migrationBuilder.CreateIndex(
                name: "IX_MixedReviewRuns_ChildId",
                table: "MixedReviewRuns",
                column: "ChildId",
                unique: true,
                filter: "[CompletedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExtraTrainingRuns_ChildId_ExerciseId",
                table: "ExtraTrainingRuns",
                columns: new[] { "ChildId", "ExerciseId" },
                unique: true,
                filter: "[CompletedAt] IS NULL");
        }
    }
}
