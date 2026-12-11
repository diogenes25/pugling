using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1692: the migration <c>PenaltyNoticeSeen</c> against a database in the state before it. Penalties booked before the
/// notice existed count as seen, so the son's first notice does not list every penalty since the test phase began. Rows
/// go in raw and the fill is read raw, not through the model.
/// </summary>
public sealed class PenaltyNoticeSeenMigrationTests
{
    private const string Before = "20261209233420_FeedbackReply";
    private const string Target = "20261211154217_PenaltyNoticeSeen";

    /// <summary>
    /// Red when the fill is missing (the marker stays null), ignores the child (the marker takes another child's id),
    /// ignores the kind (a later withdrawal by the father moves it) or the sign (a later refund moves it). A child
    /// without penalties keeps null.
    /// </summary>
    [Fact]
    public async Task Alte_Malusse_Gelten_Als_Gesehen()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-penalty-notice-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            await using var db = new PuglingDbContext(options);
            await db.GetService<IMigrator>().MigrateAsync(Before);

            var kind = await LegacyChildRow.InsertAsync(db, "Kind");
            var ohne = await LegacyChildRow.InsertAsync(db, "Ohne Malus");
            var fremd = await LegacyChildRow.InsertAsync(db, "Fremd");
            var malus = await BookAsync(db, kind, -20, "GoalPenalty");
            await BookAsync(db, kind, 5, "GoalPenalty");
            await BookAsync(db, kind, 30, "PositionGoal");
            await BookAsync(db, kind, -10, "Manual");
            await BookAsync(db, ohne, 10, "PositionGoal");
            var fremdMalus = await BookAsync(db, fremd, -2, "GoalPenalty");

            await db.GetService<IMigrator>().MigrateAsync(Target);

            Assert.Equal(malus, await SeenAsync(db, kind));
            Assert.Null(await SeenAsync(db, ohne));
            Assert.Equal(fremdMalus, await SeenAsync(db, fremd));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(dbPath);
        }
    }

    private static async Task<int> BookAsync(PuglingDbContext db, int childId, int amount, string kind)
    {
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO ChildPointsEntries (ChildId, Amount, Kind, Reason, CreatedAt)
            VALUES ({childId}, {amount}, {kind}, 'Bestand', '2026-12-01 08:00:00')
            """);
        return await db.Database.SqlQuery<int>($"SELECT MAX(Id) AS Value FROM ChildPointsEntries").SingleAsync();
    }

    private static async Task<int?> SeenAsync(PuglingDbContext db, int childId) =>
        await db.Database.SqlQuery<int?>($"SELECT PenaltyNoticeSeenUpTo AS Value FROM Children WHERE Id = {childId}")
            .SingleAsync();
}
