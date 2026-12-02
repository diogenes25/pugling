using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-745: the migration <c>Anker</c> applied to a database with an existing grade level. A level that existed before has
/// no class test behind it, so it must come out unanchored and without a run, its other columns untouched. The new columns
/// are read as raw SQL values, not through the model, so a missing or odd fill value cannot hide behind EF's conversion.
/// Same pattern as <see cref="PredictedLevelMigrationTests"/>: fully migrated and seeded, taken back one step and forward again.
/// </summary>
public sealed class AnkerMigrationTests
{
    private const string Before = "20261130213159_HausaufgabenImport";
    private const string Target = "20261201221258_Anker";

    /// <summary>Red when the migration's <c>Up</c> anchors existing levels, starts a run for them or touches their values.</summary>
    [Fact]
    public async Task Bestehende_Stufe_bleibt_ohne_Anker()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-anker-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            var day = new DateOnly(2026, 11, 28);
            int rowId;
            await using (var db = new PuglingDbContext(options))
            {
                await db.Database.MigrateAsync();
                var child = new Child { Name = "Bestand" };
                var subject = new Subject { Name = "Latein" };
                db.AddRange(child, subject);
                await db.SaveChangesAsync();
                var row = new ChildSubjectLevel
                {
                    ChildId = child.Id,
                    SubjectId = subject.Id,
                    Level = 4,
                    BestLevel = 2,
                    LastLoweredOn = day.AddDays(-3),
                    EvaluatedOn = day,
                };
                db.ChildSubjectLevels.Add(row);
                await db.SaveChangesAsync();
                rowId = row.Id;

                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(Before);
                await migrator.MigrateAsync(Target);
            }

            await using (var connection = new SqliteConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT Level, BestLevel, LastLoweredOn, EvaluatedOn, ExamAnchored, BetterSince FROM ChildSubjectLevels WHERE Id = $id";
                command.Parameters.AddWithValue("$id", rowId);
                await using var reader = await command.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.Equal(4L, reader.GetInt64(0));
                Assert.Equal(2L, reader.GetInt64(1));
                Assert.Equal("2026-11-25", reader.GetString(2));
                Assert.Equal("2026-11-28", reader.GetString(3));
                Assert.Equal(0L, reader.GetInt64(4));
                Assert.True(reader.IsDBNull(5));
            }
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
