using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1154, AK 3: the migration <c>BeuteSitzungsReferenz</c> on a database that already holds ledger rows and rounds. The
/// ledger table is rebuilt for its new foreign keys (SQLite), so every row must come through with its amount, and the new
/// columns read as "no round" - checked raw, not through the model. The chain runs on a throwaway file: fully migrated and
/// seeded, taken back one step (which drops the columns) and forward again, so the rows meet the migration as old rows.
/// </summary>
public sealed class BeuteSitzungsReferenzMigrationTests
{
    private const string Before = "20261212152156_VaterTagesaufgabe";
    private const string Target = "20261213114632_BeuteSitzungsReferenz";

    /// <summary>
    /// Red when the migration drops or alters ledger rows on the rebuild (count/sum), or fills the new references or loot
    /// columns of old rows with anything but NULL / false.
    /// </summary>
    [Fact]
    public async Task Altbuchungen_Und_Altrunden_Kommen_Ohne_Rundenbezug_Durch()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-beutemigration-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            await using (var db = new PuglingDbContext(options))
            {
                await db.Database.MigrateAsync();
                var child = new Child { Name = "Bestand" };
                db.Children.Add(child);
                await db.SaveChangesAsync();
                var plan = new StudyPlan { ChildId = child.Id, Title = "Alt", StartDate = new DateOnly(2026, 12, 1) };
                db.StudyPlans.Add(plan);
                await db.SaveChangesAsync();
                db.PracticeSessions.Add(new PracticeSession { StudyPlanId = plan.Id, Day = new DateOnly(2026, 12, 1) });
                db.TestAttempts.Add(new TestAttempt { StudyPlanId = plan.Id, Day = new DateOnly(2026, 12, 1) });
                db.ChildPointsEntries.AddRange(
                    new ChildPointsEntry { ChildId = child.Id, Amount = 12, Kind = PointKind.Base, Reason = "Alt 1" },
                    new ChildPointsEntry { ChildId = child.Id, Amount = -5, Kind = PointKind.GoalPenalty, Reason = "Alt 2" });
                await db.SaveChangesAsync();

                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(Before);
                await migrator.MigrateAsync(Target);
            }

            await using var raw = new SqliteConnection(connectionString);
            await raw.OpenAsync();
            async Task<long> Scalar(string sql)
            {
                await using var cmd = raw.CreateCommand();
                cmd.CommandText = sql;
                return Convert.ToInt64(await cmd.ExecuteScalarAsync());
            }
            Assert.Equal(2, await Scalar("SELECT COUNT(*) FROM ChildPointsEntries"));
            Assert.Equal(7, await Scalar("SELECT SUM(Amount) FROM ChildPointsEntries"));
            Assert.Equal(2, await Scalar("SELECT COUNT(*) FROM ChildPointsEntries WHERE PracticeSessionId IS NULL AND TestAttemptId IS NULL"));
            Assert.Equal(1, await Scalar("SELECT COUNT(*) FROM PracticeSessions WHERE LootChestEarned = 0 AND LootStreakBefore IS NULL AND LootStreakAfter IS NULL"));
            Assert.Equal(1, await Scalar("SELECT COUNT(*) FROM TestAttempts WHERE LootChestEarned = 0 AND LootStreakBefore IS NULL AND LootStreakAfter IS NULL"));
            await raw.CloseAsync();
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
