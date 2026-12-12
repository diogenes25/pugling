using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1610: how many database commands "class-test material first" (B-1563) costs a child's day view. Before the change
/// every position over the daily card cap asked again for its plan, the class tests in their window and their bundles, and
/// the day's preparation order asked once more; now one request reads the bundles once. Measured on this host.
/// </summary>
public class KlausurstoffAbfragenMessungTests(CommandCountingWebAppFactory factory, ITestOutputHelper output)
    : IClassFixture<CommandCountingWebAppFactory>
{
    private DateOnly Today => DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);

    // A fresh child with one plan of `count` daily vocabulary positions of 30 due words each (over the cap of 20, so the
    // learn engine asks whether new words go first) and - with `withTest` - a planned class test in the plan's subject,
    // three days ahead, whose bundle holds every position's exercise.
    private async Task<(HttpClient Child, int ChildId)> SetupAsync(int count, bool withTest)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Klausurstoff-Kind"), pin }));
        var words = Enumerable.Range(0, 30).Select(i => ($"k{i}-{Guid.NewGuid():N}"[..14], $"Wort{i}-{Guid.NewGuid():N}"[..14])).ToArray();
        var exerciseIds = new List<int>();
        var positions = new List<(int planId, int positionId)>();
        for (var i = 0; i < count; i++)
        {
            var exerciseId = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de", words);
            exerciseIds.Add(exerciseId);
            positions.Add(TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId));
        }

        int subjectId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            subjectId = db.Subjects.OrderBy(s => s.Id).Select(s => s.Id).First();
            var planId = positions[0].planId;
            var positionIds = positions.Select(p => p.positionId).ToList();
            foreach (var pos in db.PlanPositions.Where(p => positionIds.Contains(p.Id))) pos.StudyPlanId = planId;
            var others = positions.Skip(1).Select(p => p.planId).ToList();
            db.StudyPlans.RemoveRange(db.StudyPlans.Where(p => others.Contains(p.Id)));
            db.StudyPlans.Single(p => p.Id == planId).SubjectId = subjectId;
            if (withTest)
            {
                var test = new Klassenarbeit
                {
                    ChildId = childId,
                    SubjectId = subjectId,
                    Title = "Vokabeltest",
                    ScheduledDate = Today.AddDays(3),
                    // The preparation duty (B-752) stays out: this measures the bundle reads, not a started preparation.
                    PrepWindowDays = 7,
                    PrepStartedOn = Today,
                };
                test.Exercises.AddRange(exerciseIds.Select(e => new KlassenarbeitExercise { ExerciseId = e }));
                db.Klassenarbeiten.Add(test);
            }
            db.SaveChanges();
        }
        return (await TestApi.ChildAsync(factory, childId, pin), childId);
    }

    private async Task<(int All, int ClassTest, int Plan)> CountTodayAsync(HttpClient child, int childId)
    {
        // A first call settles the lazy work of the day (snapshots, reconcile); the second is the steady page load.
        (await child.GetAsync($"/api/v1/student/children/{childId}/today")).EnsureSuccessStatusCode();
        factory.Counter.Reset();
        factory.Counter.Enabled = true;
        try
        {
            (await child.GetAsync($"/api/v1/student/children/{childId}/today")).EnsureSuccessStatusCode();
        }
        finally
        {
            factory.Counter.Enabled = false;
        }
        var commands = factory.Counter.Commands;
        return (commands.Count, commands.Count(c => c.Contains("\"Klassenarbeit", StringComparison.Ordinal)),
            commands.Count(c => c.Contains("FROM \"StudyPlans\"", StringComparison.Ordinal)));
    }

    /// <summary>
    /// The class-test reads of a day view do not grow with the positions over the cap: one plan of one or three such
    /// positions reads the class tests and their bundles, and the plan's subject, the same number of times - with and
    /// without a class test in the window. Red when every position asks again.
    /// </summary>
    [Fact]
    public async Task Klausurstoff_Abfragen_Wachsen_Nicht_Mit_Den_Positionen()
    {
        var one = await SetupAsync(1, withTest: true);
        var three = await SetupAsync(3, withTest: true);
        var withoutOne = await SetupAsync(1, withTest: false);
        var withoutThree = await SetupAsync(3, withTest: false);

        var a = await CountTodayAsync(one.Child, one.ChildId);
        var b = await CountTodayAsync(three.Child, three.ChildId);
        var c = await CountTodayAsync(withoutOne.Child, withoutOne.ChildId);
        var d = await CountTodayAsync(withoutThree.Child, withoutThree.ChildId);
        output.WriteLine($"mit Arbeit: 1 Position {a.All} Befehle ({a.ClassTest} Klassenarbeit, {a.Plan} Plan), 3 Positionen {b.All} ({b.ClassTest}, {b.Plan})");
        output.WriteLine($"ohne Arbeit: 1 Position {c.All} Befehle ({c.ClassTest} Klassenarbeit, {c.Plan} Plan), 3 Positionen {d.All} ({d.ClassTest}, {d.Plan})");

        Assert.True(a.ClassTest > 0 && a.Plan > 0, "the counter must see the class-test and plan reads at all");
        Assert.Equal(a.ClassTest, b.ClassTest);
        Assert.Equal(c.ClassTest, d.ClassTest);
        Assert.Equal(a.Plan, b.Plan);
        Assert.Equal(c.Plan, d.Plan);
    }
}
