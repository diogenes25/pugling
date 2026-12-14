using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1154: the migration <c>BeuteSerieSpaltenGestrichen</c> drops the loot columns nothing reads (the streak of both round
/// tables, the chest of the attempts). The ledger rows, rounds and the one kept loot column (the practice round's chest)
/// must come through. Run on a throwaway file taken back to the migration before and forward again, so the rows meet the
/// migration as old rows with loot values in the dropped columns.
/// </summary>
public sealed class BeuteSerieSpaltenGestrichenMigrationTests
{
    private const string Before = "20261213114632_BeuteSitzungsReferenz";

    /// <summary>
    /// Red when the drop loses a round or a ledger row, loses the kept chest flag, or leaves one of the five columns behind.
    /// </summary>
    [Fact]
    public async Task Runden_Und_Buchungen_Ueberleben_Das_Streichen_Der_Serien_Spalten()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-beuteserie-{Guid.NewGuid():N}.db");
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
                await db.SaveChangesAsync();
                await db.GetService<IMigrator>().MigrateAsync(Before);
            }

            await using (var raw = new SqliteConnection(connectionString))
            {
                await raw.OpenAsync();
                async Task Exec(string sql)
                {
                    await using var cmd = raw.CreateCommand();
                    cmd.CommandText = sql;
                    await cmd.ExecuteNonQueryAsync();
                }
                await Exec("UPDATE PracticeSessions SET LootChestEarned = 1, LootStreakBefore = 3, LootStreakAfter = 4");
                await Exec("UPDATE TestAttempts SET LootChestEarned = 1, LootStreakBefore = 3, LootStreakAfter = 4");
            }

            await using (var db = new PuglingDbContext(options))
                await db.Database.MigrateAsync();

            await using var check = new SqliteConnection(connectionString);
            await check.OpenAsync();
            async Task<long> Scalar(string sql)
            {
                await using var cmd = check.CreateCommand();
                cmd.CommandText = sql;
                return Convert.ToInt64(await cmd.ExecuteScalarAsync());
            }
            Assert.Equal(1, await Scalar("SELECT COUNT(*) FROM PracticeSessions WHERE LootChestEarned = 1"));
            Assert.Equal(1, await Scalar("SELECT COUNT(*) FROM TestAttempts"));
            Assert.Equal(0, await Scalar("SELECT COUNT(*) FROM pragma_table_info('PracticeSessions') WHERE name IN ('LootStreakBefore','LootStreakAfter')"));
            Assert.Equal(0, await Scalar("SELECT COUNT(*) FROM pragma_table_info('TestAttempts') WHERE name LIKE 'Loot%'"));
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
