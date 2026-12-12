using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1711: deleting a subject races the supervisor adding a goal milestone on it. The delete checked that no milestone
/// points at the subject and then removed it; the milestone's foreign key on the subject is <c>Restrict</c>. A milestone
/// stored in between made the delete a 500, a delete in between made the milestone one. Whatever the interleaving, the
/// two requests must answer like one after the other. Known limit: the race is likely, not certain - red is proven by
/// the mutant probe of B-1711, not by every run.
/// </summary>
public class FachLoeschenWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded check-then-write loses at least once on this machine.</summary>
    private const int Rounds = 20;

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    /// <summary>
    /// <c>POST key-results {subjectId: S}</c> next to <c>DELETE subject S</c>. Either the milestone wins (201, the delete
    /// answers <c>409 subject_in_use</c>) or the delete wins (204, the milestone answers <c>400 invalid_reference</c>).
    /// Red: either side checks outside the write lock - one round answers 500.
    /// </summary>
    [Fact]
    public async Task Fach_Loeschen_Neben_Etappe_Anlegen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var objectiveId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children/1/objectives", new
        {
            title = TestApi.UniqueName("Fach-Wettlauf"),
            kind = "Committed",
            rewardOnComplete = 0,
            rewardPerKeyResult = 0,
        }));
        for (var round = 0; round < Rounds; round++)
        {
            var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
                new { name = TestApi.UniqueName("Wettlauf-Fach") }));
            var add = father.PostAsJsonAsync($"/api/v1/supervisor/children/1/objectives/{objectiveId}/key-results", new
            {
                subjectId,
                seriesUnitId = (int?)null,
                exerciseId = (int?)null,
                metric = "AvgMastery",
                targetValue = 80,
                title = (string?)null,
            });
            var delete = father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}");
            var (added, deleted) = (await add, await delete);

            if (added.IsSuccessStatusCode)
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.Equal("subject_in_use", await CodeAsync(deleted));
            }
            else
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.True(added.StatusCode == HttpStatusCode.BadRequest, $"{added.StatusCode}: {await added.Content.ReadAsStringAsync()}");
                Assert.Equal("invalid_reference", await CodeAsync(added));
            }
        }
    }

    /// <summary>
    /// Runs <paramref name="link"/> (a class test naming subject S) next to <c>DELETE subject S</c>. A class test does not
    /// block the delete (its subject is set to null), so the delete always answers 204; the class test either lands first
    /// (2xx) or finds S gone (<c>400 invalid_reference</c>).
    /// </summary>
    private async Task ClassTestRaceAsync(Func<HttpClient, int, Task<HttpResponseMessage>> link)
    {
        var father = await TestApi.AdultAsync(factory);
        for (var round = 0; round < Rounds; round++)
        {
            var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
                new { name = TestApi.UniqueName("Wettlauf-Arbeitsfach") }));
            var linking = link(father, subjectId);
            var deleting = father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}");
            var (linked, deleted) = (await linking, await deleting);

            Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
            if (!linked.IsSuccessStatusCode)
            {
                Assert.True(linked.StatusCode == HttpStatusCode.BadRequest, $"{linked.StatusCode}: {await linked.Content.ReadAsStringAsync()}");
                Assert.Equal("invalid_reference", await CodeAsync(linked));
            }
        }
    }

    /// <summary>Red: the class test's create checks its subject outside the write lock - the insert meets the foreign key.</summary>
    [Fact]
    public async Task Klassenarbeit_Mit_Fach_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500() =>
        await ClassTestRaceAsync((father, subjectId) => father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = 1,
            title = TestApi.UniqueName("Wettlauf-Fach-Arbeit"),
            subjectId,
            scheduledDate = "2099-01-15",
        }));

    /// <summary>Red: the class test's PATCH checks the new subject outside the write lock - the update meets the foreign key.</summary>
    [Fact]
    public async Task Klassenarbeit_Fach_Aendern_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var created = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = 1,
            title = TestApi.UniqueName("Wettlauf-Fach-Patch"),
            scheduledDate = "2099-01-15",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        await ClassTestRaceAsync((f, subjectId) => f.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{id}", new { subjectId }));
    }
    /// <summary>
    /// Two deletes of the same subject at once: one removes (204), the other finds it gone (404). Red: the delete removes
    /// the subject it loaded before the lock without looking again - the loser removes zero rows and answers 500. Likely,
    /// not certain.
    /// </summary>
    [Fact]
    public async Task Doppeltes_Loeschen_Desselben_Fachs_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        for (var round = 0; round < Rounds; round++)
        {
            var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
                new { name = TestApi.UniqueName("Doppelt-Fach") }));
            var route = $"/api/v1/creator/subjects/{subjectId}";
            var both = await Task.WhenAll(father.DeleteAsync(route), father.DeleteAsync(route));
            var codes = both.Select(r => r.StatusCode).Order().ToArray();
            Assert.True(codes.SequenceEqual([HttpStatusCode.NoContent, HttpStatusCode.NotFound]), string.Join(", ", codes));
        }
    }
    /// <summary>
    /// <c>POST timetable {subjectId: S}</c> next to <c>DELETE subject S</c>. Either the entry wins (201, the delete answers
    /// <c>409 subject_in_use</c>) or the delete wins (204, the entry answers <c>400 invalid_reference</c>). Red: the entry
    /// checks its subject outside the write lock and maps the foreign-key error to <c>409 timetable_slot_taken</c>.
    /// Likely, not certain.
    /// </summary>
    [Fact]
    public async Task Stundenplan_Eintrag_Neben_Fach_Loeschen_Nennt_Den_Richtigen_Grund()
    {
        var father = await TestApi.AdultAsync(factory);
        for (var round = 0; round < Rounds; round++)
        {
            var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
                new { name = TestApi.UniqueName("Wettlauf-Stundenfach") }));
            var adding = father.PostAsJsonAsync("/api/v1/supervisor/children/1/timetable",
                new { subjectId, dayOfWeek = "Tuesday", timeOfDay = (string?)null });
            var deleting = father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}");
            var (added, deleted) = (await adding, await deleting);

            if (added.IsSuccessStatusCode)
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.Equal("subject_in_use", await CodeAsync(deleted));
            }
            else
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.True(added.StatusCode == HttpStatusCode.BadRequest, $"{added.StatusCode}: {await added.Content.ReadAsStringAsync()}");
                Assert.Equal("invalid_reference", await CodeAsync(added));
            }
        }
    }
}
