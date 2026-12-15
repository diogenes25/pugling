using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-3101: "x of y words secure" against the stuff the supervisor confirmed as taught. Each case names the change that turns it red.
/// </summary>
public class TargetStatusTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>
    /// Six words, two confirmed ranges (1-2 and 2-3, so word 2 lies in both), a third homework whose text only SUGGESTS words 5-6, and
    /// a second subject with no confirmation. Mastery: word 1 = 100, word 2 = 20, word 3 = 0, words 4-6 = 100. Expected "1 of 3".
    /// Red if the ranges are added instead of united (4), if the unconfirmed suggestion counts (5), if words outside the confirmed
    /// ranges count as secure (3 of 3 secure words would show 4), or if the subject without a confirmation is listed.
    /// </summary>
    [Fact]
    public async Task Stand_zaehlt_die_Vereinigung_der_bestaetigten_Bereiche_und_nur_diese()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Soll-Kind"), pin = "9531" }));
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Englisch-Soll") }));
        var otherSubject = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Latein-Soll") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 3 – Growing up");
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", new
        {
            title = "Wörter", orderIndex = 1, rewardPoints = 10,
            config = new
            {
                direction = "front-to-back", sourceLang = "en", targetLang = "de",
                items = new[] { "a", "b", "c", "d", "e", "f" }.Select(w => new { front = w + "x", back = w + "y" }),
            },
        }));
        (await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/textbooks", new
        {
            title = TestApi.UniqueName("Buch"), subjectName = (string?)null, subjectId, grade = (int?)null, publisher = (string?)null,
            isbn = (string?)null, currentChapter = (string?)null, seriesId, currentUnitId = unitId,
        })).EnsureSuccessStatusCode();
        var homework = $"/api/v1/supervisor/children/{childId}/homework";
        async Task ConfirmAsync(string text, int from, int to)
        {
            var id = (await JsonAsync(await father.PostAsJsonAsync(homework, new { subjectId, text, dueOn = "2030-01-01" }))).GetProperty("id").GetInt32();
            (await father.PutAsJsonAsync($"{homework}/{id}/stoff", new { seriesUnitId = unitId, wordFrom = from, wordTo = to })).EnsureSuccessStatusCode();
        }
        await ConfirmAsync("Vokabeln 1-2", 1, 2);
        await ConfirmAsync("Vokabeln 2-3", 2, 3);
        await JsonAsync(await father.PostAsJsonAsync(homework, new { subjectId, text = "Kapitel 3, Vokabeln 5 bis 6", dueOn = "2030-01-01" }));
        await JsonAsync(await father.PostAsJsonAsync(homework, new { subjectId = otherSubject, text = "Lektion 1 lernen", dueOn = "2030-01-01" }));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var items = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).ToList();
            var mastery = new[] { 100, 20, 0, 100, 100, 100 };
            for (var n = 0; n < items.Count; n++)
                db.ItemProgress.Add(new ItemProgress { ChildId = childId, ItemId = items[n].Id, ExerciseId = exerciseId,
                    VocabularyId = items[n].VocabularyId, MasteryPercent = mastery[n] });
            await db.SaveChangesAsync();
        }

        var status = await JsonAsync(await father.GetAsync($"/api/v1/supervisor/children/{childId}/evaluations/target-status"));
        var row = Assert.Single(status.EnumerateArray());
        Assert.Equal((subjectId, 3, 1, 50), (row.GetProperty("subjectId").GetInt32(), row.GetProperty("totalWords").GetInt32(),
            row.GetProperty("secureWords").GetInt32(), row.GetProperty("weakBelowPercent").GetInt32()));
    }
}
