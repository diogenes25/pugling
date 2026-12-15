using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1442: the migration <c>AnsichtAlsKind</c> against a database in the state before it. Every round and attempt the
/// children played so far is theirs, so the new column must read false - otherwise the global query filter would hide the
/// sons' whole history from goals, evaluation and dashboards. The rows go in raw (both tables gain the column) and the
/// fill is read raw as well, not through the model.
/// </summary>
public sealed class AnsichtAlsKindMigrationTests
{
    private const string Before = "20261130213159_HausaufgabenImport";
    private const string Target = "20261202133000_AnsichtAlsKind";

    /// <summary>
    /// Red when the fill leaves another value than 0 in an existing row (the filter would then hide it) or the model no
    /// longer sees the existing round and attempt after the migration.
    /// </summary>
    [Fact]
    public async Task Bestand_Bleibt_Des_Kindes_Und_Sichtbar()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-ansicht-als-kind-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            int planId;
            await using (var db = new PuglingDbContext(options))
            {
                await db.GetService<IMigrator>().MigrateAsync(Before);
                var subject = new Subject { Name = "Englisch" };
                db.Subjects.Add(subject);
                await db.SaveChangesAsync();
                var series = new TextbookSeries { Name = "Access", Slug = "access", SubjectId = subject.Id };
                db.TextbookSeries.Add(series);
                await db.SaveChangesAsync();
                var unit = new SeriesUnit { SeriesId = series.Id, Label = "Unit 1", OrderIndex = 1 };
                db.SeriesUnits.Add(unit);
                await db.SaveChangesAsync();
                var exercise = new Exercise { SeriesUnitId = unit.Id, Type = "Vocabulary", Title = "Wörter", ConfigJson = "{}" };
                db.Exercises.Add(exercise);
                await db.SaveChangesAsync();
                // Only the two tables gain a column, so everything else goes in through the model of today - except the
                // child: Children gained a column later (PenaltyNoticeSeen), which this step's table does not have yet.
                var childId = await LegacyChildRow.InsertAsync(db, "Kind");
                var start = new DateOnly(2026, 11, 1);
                // PlanPositions gained SourceBoundBySupervisor after this step (B-1861): the model of today writes it, so the
                // column stands in for the insert and goes again before the migration adds it for real.
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE PlanPositions ADD COLUMN SourceBoundBySupervisor INTEGER NOT NULL DEFAULT 0");
                // Likewise TowerLevelsPerTest (B-852).
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE PlanPositions ADD COLUMN TowerLevelsPerTest INTEGER NOT NULL DEFAULT 0");
                // And PlacedOn (B-587).
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE PlanPositions ADD COLUMN PlacedOn TEXT NULL");
                var plan = new StudyPlan { ChildId = childId, Title = "Plan", SubjectId = subject.Id, StartDate = start, EndDate = start.AddDays(29) };
                plan.Positions.Add(new PlanPosition { ExerciseId = exercise.Id });
                db.StudyPlans.Add(plan);
                await db.SaveChangesAsync();
                planId = plan.Id;
                var positionId = plan.Positions.Single().Id;
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE PlanPositions DROP COLUMN SourceBoundBySupervisor");
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE PlanPositions DROP COLUMN TowerLevelsPerTest");
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE PlanPositions DROP COLUMN PlacedOn");
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO PracticeSessions (StudyPlanId, PlanPositionId, Day, StartedAt, EndedAt, ActiveSeconds, Mode,
                        "Order", Cursor)
                    VALUES ({planId}, {positionId}, '2026-11-20', '2026-11-20 10:00:00', NULL, 30, 'Lern', '[0,1]', 1)
                    """);
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO TestAttempts (StudyPlanId, PlanPositionId, Day, StageValue, Graded, BySupervisor, StartedAt,
                        CompletedAt, TotalItems, CorrectItems, ScorePercent, Passed, "Order", Cursor)
                    VALUES ({planId}, {positionId}, '2026-11-20', 3, 1, 0, '2026-11-20 10:00:00', '2026-11-20 10:05:00',
                        2, 2, 100, 1, '[0,1]', 2)
                    """);

                await db.GetService<IMigrator>().MigrateAsync(Target);

                var sessions = await db.Database.SqlQuery<long>($"SELECT Impersonated AS Value FROM PracticeSessions").ToListAsync();
                var attempts = await db.Database.SqlQuery<long>($"SELECT Impersonated AS Value FROM TestAttempts").ToListAsync();
                Assert.Equal([0L], sessions);
                Assert.Equal([0L], attempts);
            }

            await using (var db = new PuglingDbContext(options))
            {
                Assert.Equal(1, await db.PracticeSessions.CountAsync(s => s.StudyPlanId == planId));
                Assert.Equal(1, await db.TestAttempts.CountAsync(t => t.StudyPlanId == planId));
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }
}
