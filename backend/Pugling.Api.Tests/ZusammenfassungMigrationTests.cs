using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-739, AK 8: the migration <c>Tageszusammenfassung</c> applied to a database that already holds evaluated days. Every
/// evaluation row and day mark stays, and no day has a summary. Same pattern as <see cref="HausaufgabenMigrationTests"/>:
/// seeded fully migrated, then taken back one step (which drops the new table) and forward again.
/// </summary>
public sealed class ZusammenfassungMigrationTests
{
    private const string Before = "20261202072728_NotenstufeNebenlaeufigkeit";
    private const string Target = "20261202094305_Tageszusammenfassung";

    /// <summary>
    /// Red when the migration is missing (the summary table does not exist and the count throws), or when its <c>Up</c> touches
    /// the evaluation rows or seeds a summary.
    /// </summary>
    [Fact]
    public async Task Bestand_bleibt_und_hat_keine_Zusammenfassung()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-summary-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            var day = new DateOnly(2026, 11, 27);
            int childId;
            await using (var db = new PuglingDbContext(options))
            {
                await db.Database.MigrateAsync();
                var child = new Child { Name = "Bestand" };
                db.Children.Add(child);
                await db.SaveChangesAsync();
                childId = child.Id;
                db.DailyEvaluations.Add(new DailyEvaluation { ChildId = childId, Day = day, CorrectAnswers = 7, WrongAnswers = 2 });
                db.EvaluatedDays.Add(new EvaluatedDay { ChildId = childId, Day = day });
                await db.SaveChangesAsync();

                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(Before);
                await migrator.MigrateAsync(Target);
            }

            await using (var db = new PuglingDbContext(options))
            {
                var row = await db.DailyEvaluations.SingleAsync(d => d.ChildId == childId);
                Assert.Equal((day, 7, 2), (row.Day, row.CorrectAnswers, row.WrongAnswers));
                Assert.Equal(1, await db.EvaluatedDays.CountAsync(d => d.ChildId == childId));
                Assert.Equal(0, await db.DailySummaries.CountAsync());
            }
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
