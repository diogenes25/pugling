using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Pugling.Api.Data;
using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>B-1761: the additive <c>LehrerAuftrag</c> migration must carry a database that already holds plans and positions.</summary>
public class LehrerAuftragMigrationTests
{
    /// <summary>
    /// The database is taken one migration back (the two new tables vanish) and forward again with a child, a plan and a
    /// position in it. Red when the migration rewrites or drops an existing table, or does not create both new tables
    /// usable (an assignment with a join row is saved after it).
    /// </summary>
    [Fact]
    public async Task Migration_Traegt_Bestehende_Plaene_Und_Legt_Die_Auftragstabellen_An()
    {
        const string before = "20261214203415_HomeworkStoff";
        const string target = "20261215071324_LehrerAuftrag";
        var dbPath = Path.Combine(Path.GetTempPath(), $"pugling-auftrag-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath}";
        try
        {
            var options = new DbContextOptionsBuilder<PuglingDbContext>().UseSqlite(connectionString).Options;
            int positionId, childId, unitId, subjectId;
            await using (var db = new PuglingDbContext(options))
            {
                await db.Database.MigrateAsync();
                var child = new Child { Name = "Bestand" };
                var subject = new Subject { Name = "Fach" };
                var unit = new SeriesUnit { Series = new TextbookSeries { Name = "Reihe", Slug = "reihe-auftrag", Subject = subject }, Label = "Unit 1" };
                var exercise = new Exercise { SeriesUnit = unit, Type = ExerciseTypeKeys.Vocabulary, Title = "Wörter" };
                db.Exercises.Add(exercise);
                db.Children.Add(child);
                await db.SaveChangesAsync();
                var start = new DateOnly(2026, 12, 1);
                var plan = new StudyPlan { ChildId = child.Id, Title = "Bestand", StartDate = start, EndDate = start.AddDays(20) };
                plan.Positions.Add(new PlanPosition { ExerciseId = exercise.Id });
                db.StudyPlans.Add(plan);
                await db.SaveChangesAsync();
                positionId = plan.Positions.Single().Id;
                childId = child.Id;
                unitId = unit.Id;
                subjectId = subject.Id;

                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(before);
                await migrator.MigrateAsync(target);
            }

            await using (var db = new PuglingDbContext(options))
            {
                Assert.Equal(childId, await db.PlanPositions.Where(p => p.Id == positionId).Select(p => p.StudyPlan!.ChildId).SingleAsync());
                var cls = new TeacherClass { Teacher = new Adult { Name = "Lehrerin" }, Name = "7b", JoinCode = "MIGRATION1" };
                var a = new TeacherAssignment { Class = cls, SeriesUnitId = unitId, SubjectId = subjectId, DueDate = new DateOnly(2026, 12, 20) };
                a.Positions.Add(new AssignmentPosition { ChildId = childId, PlanPositionId = positionId });
                db.TeacherAssignments.Add(a);
                await db.SaveChangesAsync();
                Assert.Equal(1, await db.AssignmentPositions.CountAsync());
            }
        }
        finally
        {
            using (var own = new SqliteConnection(connectionString)) SqliteConnection.ClearPool(own);
            File.Delete(dbPath);
        }
    }
}
