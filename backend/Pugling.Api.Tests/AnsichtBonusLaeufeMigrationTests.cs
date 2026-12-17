using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-5203: the migration <c>AnsichtBonusLaeufe</c> against a database in the state before it. Every bonus run and mixed
/// review round stored so far is a child's, so the new <c>Impersonated</c> column must read 0 - the query filter would
/// otherwise hide the children's whole bonus history - and the rebuilt open-run indexes must keep one open run per child
/// while allowing one more per view. Rows go in raw and are read raw, not through the model.
/// </summary>
public sealed class AnsichtBonusLaeufeMigrationTests
{
    private const string Before = "20261217095403_StudyTimeSince";
    private const string Target = "20261217141029_AnsichtBonusLaeufe";

    /// <summary>
    /// Red when the fill leaves another value than 0 (the filter hides the old run), when the model no longer reads the old
    /// rows afterwards, when the child's old open run no longer blocks a second one, or when a view's open run is refused.
    /// </summary>
    [Fact]
    public async Task Bestand_Bleibt_Des_Kindes_Und_Sichtbar_Und_Die_Indizes_Halten()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-ansicht-bonus-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite($"Data Source={dbPath}").Options;
            await using var db = new PuglingDbContext(options);
            await db.GetService<IMigrator>().MigrateAsync(Before);
            var kind = await LegacyChildRow.InsertAsync(db, "Kind");
            // The rows need no exercise: the check of this step is the column and the indexes, not the foreign keys.
            await db.Database.OpenConnectionAsync();
            await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF");
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO ExtraTrainingRuns (ChildId, ExerciseId, Day, Pass, Form, Stage, StartedAt, ItemCount, CorrectCount, CoinsAwarded)
                VALUES ({kind}, 7, '2026-12-16', 0, 'SelfAssess', 1, '2026-12-16 10:00:00', 4, 0, 0)
                """);
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO MixedReviewRuns (ChildId, Day, StartedAt, CorrectCount, CoinsAwarded)
                VALUES ({kind}, '2026-12-16', '2026-12-16 10:00:00', 0, 0)
                """);

            await db.GetService<IMigrator>().MigrateAsync(Target);

            Assert.Equal(0, await db.Database.SqlQuery<int>($"SELECT Impersonated AS Value FROM ExtraTrainingRuns").SingleAsync());
            Assert.Equal(0, await db.Database.SqlQuery<int>($"SELECT Impersonated AS Value FROM MixedReviewRuns").SingleAsync());
            Assert.Equal(2, await db.ExtraTrainingRuns.CountAsync() + await db.MixedReviewRuns.CountAsync());

            // The child's open run still blocks a second open run of the child...
            await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlAsync($"""
                INSERT INTO MixedReviewRuns (ChildId, Day, StartedAt, CorrectCount, CoinsAwarded, Impersonated)
                VALUES ({kind}, '2026-12-17', '2026-12-17 10:00:00', 0, 0, 0)
                """));
            await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlAsync($"""
                INSERT INTO ExtraTrainingRuns (ChildId, ExerciseId, Day, Pass, Form, Stage, StartedAt, ItemCount, CorrectCount, CoinsAwarded, Impersonated)
                VALUES ({kind}, 7, '2026-12-17', 0, 'SelfAssess', 1, '2026-12-17 10:00:00', 4, 0, 0, 0)
                """));
            // ...but a view of account 5 holds one of its own, and only one.
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO MixedReviewRuns (ChildId, Day, StartedAt, CorrectCount, CoinsAwarded, Impersonated, ImpersonatorAccountId)
                VALUES ({kind}, '2026-12-17', '2026-12-17 10:00:00', 0, 0, 1, 5)
                """);
            await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlAsync($"""
                INSERT INTO MixedReviewRuns (ChildId, Day, StartedAt, CorrectCount, CoinsAwarded, Impersonated, ImpersonatorAccountId)
                VALUES ({kind}, '2026-12-17', '2026-12-17 10:05:00', 0, 0, 1, 5)
                """));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }
}
