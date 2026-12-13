using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1204: the migration <c>VaterTagesaufgabe</c> against a database in the state before it. A daily task stored before it was set by
/// the planner, so it keeps <c>AddedByAdultId</c> = NULL and every other value. Rows go in raw and are read raw, not through the model.
/// </summary>
public sealed class VaterTagesaufgabeMigrationTests
{
    private const string Before = "20261212085752_ProbeKlausur";
    private const string Target = "20261212152156_VaterTagesaufgabe";

    /// <summary>
    /// Red when the migration fills the new column for old rows (a planner task would read as a supervisor's), drops or rewrites the
    /// old row (its struck stamp or reason changes), or the column is missing.
    /// </summary>
    [Fact]
    public async Task Alte_Tagesaufgaben_Bleiben_Planer_Aufgaben()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-vater-tagesaufgabe-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            await using var db = new PuglingDbContext(options);
            await db.GetService<IMigrator>().MigrateAsync(Before);

            var kind = await LegacyChildRow.InsertAsync(db, "Kind");
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO DailyPlans (ChildId, Day, Mode, NewWordsBudget, Warnings, CreatedAt)
                VALUES ({kind}, '2026-12-11', 'Enforced', 3, '[]', '2026-12-11 05:00:00')
                """);
            var planId = await db.Database.SqlQuery<int>($"SELECT MAX(Id) AS Value FROM DailyPlans").SingleAsync();
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO DailyTasks (DailyPlanId, ExerciseId, ExerciseTitle, "Order", DueReviews, NewWords, Reason, StruckAt)
                VALUES ({planId}, 7, 'Unit 1', 1, 4, 2, 'Bestand', '2026-12-11 09:00:00')
                """);
            var taskId = await db.Database.SqlQuery<int>($"SELECT MAX(Id) AS Value FROM DailyTasks").SingleAsync();

            await db.GetService<IMigrator>().MigrateAsync(Target);

            Assert.Null(await db.Database.SqlQuery<int?>($"SELECT AddedByAdultId AS Value FROM DailyTasks WHERE Id = {taskId}").SingleAsync());
            Assert.Equal("Bestand|4|2|2026-12-11 09:00:00", await db.Database.SqlQuery<string>(
                $"SELECT Reason || '|' || DueReviews || '|' || NewWords || '|' || StruckAt AS Value FROM DailyTasks WHERE Id = {taskId}").SingleAsync());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }
}
