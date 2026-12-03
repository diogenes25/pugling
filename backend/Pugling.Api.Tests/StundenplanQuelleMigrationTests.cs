using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1445: the migration marks every existing timetable entry as entered by hand, so the first WebUntis import never replaces
/// it. Red if the backfill is left out (an empty source in the database) or names another source.
/// </summary>
public class StundenplanQuelleMigrationTests
{
    private const string Before = "20261202094305_Tageszusammenfassung";
    private const string Target = "20261203101929_StundenplanQuelle";

    [Fact]
    public async Task Bestandseintraege_gelten_als_von_Hand_gepflegt()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-timetable-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            await using (var db = new PuglingDbContext(options))
            {
                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(Before);
                await db.Database.OpenConnectionAsync();
                var connection = (SqliteConnection)db.Database.GetDbConnection();
                var childId = await InsertRawAsync(connection, "Children", new());
                var subjectId = await InsertRawAsync(connection, "Subjects", new());
                await InsertRawAsync(connection, "TimetableEntries",
                    new() { ["ChildId"] = childId.ToString(), ["SubjectId"] = subjectId.ToString(), ["DayOfWeek"] = "'Monday'" });
                await migrator.MigrateAsync(Target);
            }

            await using (var db = new PuglingDbContext(options))
            {
                // The raw value: EF reads an empty enum string as the first member (Manual), so a missing backfill would look
                // right through the model and leave '' in the live database.
                var stored = await db.Database.SqlQueryRaw<string>("SELECT Source AS Value FROM TimetableEntries").SingleAsync();
                Assert.Equal("Manual", stored);
                Assert.Null(await db.TimetableEntries.AsNoTracking().Select(t => t.Topic).SingleAsync());
            }
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }

    /// <summary>
    /// Inserts a raw row: every NOT NULL column without a default gets a neutral value unless <paramref name="values"/> names
    /// it, so the row stands for any row of the live database without listing its columns here. Returns the new row id.
    /// </summary>
    private static async Task<long> InsertRawAsync(SqliteConnection connection, string table, Dictionary<string, string> values)
    {
        var columns = new List<(string Name, string Type)>();
        await using (var info = connection.CreateCommand())
        {
            info.CommandText = $"PRAGMA table_info({table});";
            await using var reader = await info.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                if (reader.GetInt32(3) == 1 && reader.IsDBNull(4) && reader.GetInt32(5) == 0)
                    columns.Add((reader.GetString(1), reader.GetString(2)));
        }
        foreach (var name in values.Keys.Where(k => columns.All(c => c.Name != k))) columns.Add((name, "INTEGER"));
        await using var insert = connection.CreateCommand();
        insert.CommandText = $"INSERT INTO {table} ({string.Join(", ", columns.Select(c => c.Name))}) VALUES (" +
            string.Join(", ", columns.Select(c => values.TryGetValue(c.Name, out var v) ? v : c.Type == "INTEGER" ? "0" : "''")) +
            "); SELECT last_insert_rowid();";
        return (long)(await insert.ExecuteScalarAsync())!;
    }
}
