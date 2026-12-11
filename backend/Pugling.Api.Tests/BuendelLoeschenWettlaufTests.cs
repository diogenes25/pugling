using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1690: deleting an exercise races the supervisor putting it into a class-test bundle or a goal milestone. The delete
/// counts both as uses under its write lock (B-1602); the bundle and the milestone checked that the exercise exists and
/// inserted later, outside that lock. A delete between the two left the insert to the foreign key - a 500. Whatever the
/// interleaving, the two requests must answer like one after the other. Known limit: the race is likely, not certain -
/// red is proven by the mutant probe of B-1690, not by every run.
/// </summary>
public class BuendelLoeschenWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded check-then-insert loses at least once on this machine.</summary>
    private const int Rounds = 20;

    private sealed record Unit(HttpClient Father, int SubjectId, int SeriesId, int UnitId)
    {
        public string Vocabulary => $"/api/v1/creator/textbook-series/{SeriesId}/units/{UnitId}/vocabulary";
    }

    private async Task<Unit> UnitAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        return new Unit(father, subjectId, seriesId, unitId);
    }

    /// <summary>A fresh vocabulary exercise in the unit: the only type a goal milestone may point at.</summary>
    private static async Task<int> ExerciseAsync(Unit u) =>
        await TestApi.IdAsync(await u.Father.PostAsJsonAsync(u.Vocabulary, new
        {
            title = TestApi.UniqueName("Buendel-Wettlauf"),
            orderIndex = 1,
            rewardPoints = 10,
            config = new { direction = "front-to-back", sourceLang = "en", targetLang = "de", items = new[] { new { front = "hello", back = "hallo" } } },
        }));

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    /// <summary>
    /// Runs <paramref name="link"/> next to <c>DELETE E</c>, <see cref="Rounds"/> times. Either the link wins (2xx, the
    /// delete answers <c>409 exercise_in_use</c> and E is still there) or the delete wins (204, the link answers
    /// <c>400 invalid_reference</c>).
    /// </summary>
    private static async Task RaceAsync(Unit u, Func<int, Task<HttpResponseMessage>> link)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var e = await ExerciseAsync(u);
            var linking = link(e);
            var deleting = u.Father.DeleteAsync($"{u.Vocabulary}/{e}");
            var (linked, deleted) = (await linking, await deleting);

            if (linked.IsSuccessStatusCode)
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.Equal("exercise_in_use", await CodeAsync(deleted));
                Assert.Equal(HttpStatusCode.OK, (await u.Father.GetAsync($"{u.Vocabulary}/{e}")).StatusCode);
            }
            else
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.True(linked.StatusCode == HttpStatusCode.BadRequest, $"{linked.StatusCode}: {await linked.Content.ReadAsStringAsync()}");
                Assert.Equal("invalid_reference", await CodeAsync(linked));
            }
        }
    }

    /// <summary>Red: the class test's create checks the bundle outside the delete's write lock.</summary>
    [Fact]
    public async Task Klassenarbeit_Anlegen_Mit_Buendel_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var u = await UnitAsync();
        await RaceAsync(u, e => u.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = 1,
            title = TestApi.UniqueName("Wettlauf-Arbeit"),
            scheduledDate = "2099-01-15",
            exerciseIds = new[] { e },
        }));
    }

    /// <summary>Red: assigning exercises to an existing class test checks them outside the delete's write lock.</summary>
    [Fact]
    public async Task Klassenarbeit_Uebung_Zuweisen_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var u = await UnitAsync();
        var created = await u.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = 1,
            title = TestApi.UniqueName("Wettlauf-Zuweisen"),
            scheduledDate = "2099-01-15",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        await RaceAsync(u, e => u.Father.PostAsJsonAsync($"/api/v1/supervisor/class-tests/{id}/exercises", new { exerciseIds = new[] { e } }));
    }

    private static object Milestone(Unit u, int e) => new
    {
        subjectId = u.SubjectId,
        seriesUnitId = (int?)u.UnitId,
        exerciseId = (int?)e,
        metric = "AvgMastery",
        targetValue = 80,
        title = (string?)null,
    };

    /// <summary>Red: an objective created with an exercise milestone checks the exercise outside the delete's write lock.</summary>
    [Fact]
    public async Task Ziel_Mit_Uebungs_Etappe_Anlegen_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var u = await UnitAsync();
        await RaceAsync(u, e => u.Father.PostAsJsonAsync("/api/v1/supervisor/children/1/objectives", new
        {
            title = TestApi.UniqueName("Wettlauf-Ziel"),
            kind = "Committed",
            rewardOnComplete = 0,
            rewardPerKeyResult = 0,
            keyResults = new[] { Milestone(u, e) },
        }));
    }

    /// <summary>Red: adding an exercise milestone to an objective checks the exercise outside the delete's write lock.</summary>
    [Fact]
    public async Task Uebungs_Etappe_Hinzufuegen_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var u = await UnitAsync();
        var objectiveId = await TestApi.IdAsync(await u.Father.PostAsJsonAsync("/api/v1/supervisor/children/1/objectives", new
        {
            title = TestApi.UniqueName("Wettlauf-Etappen"),
            kind = "Committed",
            rewardOnComplete = 0,
            rewardPerKeyResult = 0,
        }));
        await RaceAsync(u, e => u.Father.PostAsJsonAsync(
            $"/api/v1/supervisor/children/1/objectives/{objectiveId}/key-results", Milestone(u, e)));
    }

    /// <summary>
    /// Two <c>POST class-tests/{id}/exercises {[E]}</c> at once: both answer 200 and E is in the bundle once. Red: the
    /// bundle is read before the write lock - both find E missing, both add it, and the unique (test, exercise) index makes
    /// one of them a 500.
    /// </summary>
    [Fact]
    public async Task Doppeltes_Zuweisen_Derselben_Uebung_Endet_Nie_Im_500()
    {
        var u = await UnitAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var created = await u.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
            {
                childId = 1,
                title = TestApi.UniqueName("Wettlauf-Doppelt"),
                scheduledDate = "2099-01-15",
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
            var e = await ExerciseAsync(u);
            var route = $"/api/v1/supervisor/class-tests/{id}/exercises";
            var answers = await Task.WhenAll(
                u.Father.PostAsJsonAsync(route, new { exerciseIds = new[] { e } }),
                u.Father.PostAsJsonAsync(route, new { exerciseIds = new[] { e } }));
            foreach (var a in answers)
                Assert.True(a.StatusCode == HttpStatusCode.OK, $"{a.StatusCode}: {await a.Content.ReadAsStringAsync()}");
        }
    }
}
