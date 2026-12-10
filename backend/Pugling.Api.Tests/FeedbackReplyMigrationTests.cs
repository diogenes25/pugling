using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-586: the migration <c>FeedbackReply</c> applied to a database that already holds a handled, acknowledged feedback. It
/// gets no answer - nothing is backfilled, so no old notice comes back to the child - and the rebuilt table (SQLite adds a
/// foreign key by rebuilding it) keeps the row with status, text and "seen". Same pattern as
/// <see cref="MeldungBuchtNachMigrationTests"/>: fully migrated and seeded, taken back and forward. A refunded penalty
/// points at the feedback (<c>RefundedByFeedbackId</c>, <c>SetNull</c>): the rebuild drops and recreates the table, so the
/// test also pins that this link survives instead of being nulled by the foreign key.
/// </summary>
public sealed class FeedbackReplyMigrationTests
{
    private const string Before = "20261203205843_TippAbruf";
    private const string Target = "20261209233420_FeedbackReply";

    /// <summary>
    /// Red when the migration fills an answer for existing rows, loses the row or its "seen" in the rebuild, or nulls the
    /// refund link a penalty holds to the feedback.
    /// </summary>
    [Fact]
    public async Task Bestand_Bleibt_Ohne_Antwort_Und_Gesehen()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-feedbackreply-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            var seen = new DateTime(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc);
            int feedbackId;
            int penaltyId;
            await using (var db = new PuglingDbContext(options))
            {
                await db.Database.MigrateAsync();
                var child = new Child { Name = "Bestand" };
                db.Children.Add(child);
                var series = new TextbookSeries { Name = "Reihe", Slug = "reihe-feedbackreply" };
                var unit = new SeriesUnit { Series = series, Label = "Unit 1" };
                var exercise = new Exercise { SeriesUnit = unit, Type = ExerciseTypeKeys.Vocabulary, Title = "Wörter" };
                db.Exercises.Add(exercise);
                await db.SaveChangesAsync();
                var feedback = new ExerciseFeedback
                {
                    ChildId = child.Id,
                    ExerciseId = exercise.Id,
                    ItemIndex = 0,
                    Text = "Warum zwei l?",
                    Status = FeedbackStatus.Done,
                    CreatedAt = seen.AddDays(-1),
                    LastReportedAt = seen.AddDays(-1),
                    DoneAt = seen.AddHours(-1),
                    SeenByChildAt = seen,
                };
                db.ExerciseFeedbacks.Add(feedback);
                await db.SaveChangesAsync();
                feedbackId = feedback.Id;

                var day = DateOnly.FromDateTime(seen);
                var plan = new StudyPlan { ChildId = child.Id, Title = "Bestand", StartDate = day, EndDate = day.AddDays(20) };
                plan.Positions.Add(new PlanPosition { ExerciseId = exercise.Id, Cadence = GoalCadence.Daily, PenaltyCoins = 5 });
                db.StudyPlans.Add(plan);
                await db.SaveChangesAsync();
                var penalty = new PositionGoalPenalty
                {
                    PlanPositionId = plan.Positions[0].Id,
                    Cadence = GoalCadence.Daily,
                    PeriodStart = day,
                    Day = day,
                    Points = 5,
                    AppliedAt = seen,
                    RefundedAt = seen,
                    RefundedByFeedbackId = feedbackId,
                };
                db.Add(penalty);
                await db.SaveChangesAsync();
                penaltyId = penalty.Id;

                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(Before);
                await migrator.MigrateAsync(Target);
            }

            await using (var db = new PuglingDbContext(options))
            {
                // Projected: a feedback column added by a later migration would not exist at the target yet.
                var row = await db.ExerciseFeedbacks.AsNoTracking().Where(f => f.Id == feedbackId)
                    .Select(f => new { f.Status, f.Text, f.SeenByChildAt, f.ReplyText, f.RepliedAt, f.RepliedByAdultId, f.ReplySeenAt })
                    .SingleAsync();
                Assert.Equal((FeedbackStatus.Done, "Warum zwei l?", (DateTime?)seen, (string?)null, (DateTime?)null, (int?)null, (DateTime?)null),
                    (row.Status, row.Text, row.SeenByChildAt, row.ReplyText, row.RepliedAt, row.RepliedByAdultId, row.ReplySeenAt));

                var refundedBy = await db.Set<PositionGoalPenalty>().AsNoTracking().Where(p => p.Id == penaltyId)
                    .Select(p => p.RefundedByFeedbackId).SingleAsync();
                Assert.Equal(feedbackId, refundedBy);
            }
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
