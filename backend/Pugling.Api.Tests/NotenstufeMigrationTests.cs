using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-741: the migration <c>NotenstufeChildSubjectLevel</c> applied to a database with existing data. The table is new
/// and starts empty; what matters is that the real database takes it without losing its rows, and that the unique
/// index holds one level per (child, subject) from the first evaluation on.
/// </summary>
public sealed class NotenstufeMigrationTests
{
    private const string Before = "20261124021739_MixMixedReviewRuns";
    private const string Target = "20261124021849_NotenstufeChildSubjectLevel";

    /// <summary>Red if the migration touched existing rows or lacked the unique index on (child, subject).</summary>
    [Fact]
    public async Task Bestand_bleibt_und_die_Stufe_ist_je_Kind_und_Fach_eindeutig()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-notenstufe-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            int childId, subjectId;
            await using (var db = new PuglingDbContext(options))
            {
                await db.Database.MigrateAsync();
                var child = new Child { Name = "Bestand" };
                var subject = new Subject { Name = "Bestandsfach" };
                db.AddRange(child, subject);
                await db.SaveChangesAsync();
                (childId, subjectId) = (child.Id, subject.Id);

                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(Before);
                await migrator.MigrateAsync(Target);
            }

            await using (var db = new PuglingDbContext(options))
            {
                Assert.True(await db.Children.AnyAsync(c => c.Id == childId));
                Assert.True(await db.Subjects.AnyAsync(s => s.Id == subjectId));
                Assert.False(await db.ChildSubjectLevels.AnyAsync());

                // Raw SQL, not the model: the schema stands at the target migration, and the current model carries columns
                // later migrations added (B-745), which the INSERT of an entity would name.
                const string insert =
                    "INSERT INTO ChildSubjectLevels (ChildId, SubjectId, Level, BestLevel, EvaluatedOn) VALUES ({0}, {1}, {2}, {2}, '2026-11-23')";
                await db.Database.ExecuteSqlRawAsync(insert, childId, subjectId, 3);
                await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync(insert, childId, subjectId, 2));
            }
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
