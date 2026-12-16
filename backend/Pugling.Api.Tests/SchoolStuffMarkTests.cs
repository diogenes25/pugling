using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-5207: a position is "in the school's stuff" when the unit of its exercise is the unit of a confirmed homework of the
/// child due in the last 28 days. Display only. Each case names the change that turns it red.
/// </summary>
public class SchoolStuffMarkTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Father, int ChildId, int SubjectId, int PlanId, int HitUnitId, int OtherUnitId);

    // A child with a book of two units ("Unit 3", "Unit 4"), each with a vocabulary exercise, both assigned as positions.
    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Stoff-Marke"), pin = "9532" }));
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Englisch-Marke") }));
        var (seriesId, unit3) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 3");
        var unit4 = await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units", new
        {
            label = "Unit 4",
            grade = (int?)null,
            orderIndex = 2,
            topics = (string?)null,
            grammar = (string?)null,
            vocabularyNotes = (string?)null,
        }));
        (await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/textbooks", new
        {
            title = TestApi.UniqueName("Buch"),
            subjectName = (string?)null,
            subjectId,
            grade = (int?)null,
            publisher = (string?)null,
            isbn = (string?)null,
            currentChapter = (string?)null,
            seriesId,
            currentUnitId = unit3,
        })).EnsureSuccessStatusCode();
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Marken-Plan", subjectId, durationDays = 5 }));
        foreach (var unit in new[] { unit3, unit4 })
        {
            var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unit}/vocabulary", new
            {
                title = $"Wörter {unit}",
                orderIndex = 1,
                rewardPoints = 10,
                config = new { direction = "front-to-back", sourceLang = "en", targetLang = "de", items = new[] { new { front = "dog", back = "Hund" }, new { front = "cat", back = "Katze" } } },
            }));
            (await father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions", new { exerciseId, allowShortList = true })).EnsureSuccessStatusCode();
        }
        return new Setup(father, childId, subjectId, planId, unit3, unit4);
    }

    private static async Task<int> HomeworkAsync(Setup s, int daysAgo, int? confirmUnit)
    {
        var dueOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-daysAgo).ToString("yyyy-MM-dd");
        var url = $"/api/v1/supervisor/children/{s.ChildId}/homework";
        var id = await TestApi.IdAsync(await s.Father.PostAsJsonAsync(url, new { subjectId = s.SubjectId, text = "Kapitel 3, Vokabeln 1 bis 2", dueOn }));
        if (confirmUnit is { } unit)
            (await s.Father.PutAsJsonAsync($"{url}/{id}/stoff", new { seriesUnitId = unit })).EnsureSuccessStatusCode();
        return id;
    }

    private static async Task<Dictionary<string, bool>> MarksAsync(Setup s)
    {
        var list = await (await s.Father.GetAsync($"/api/v1/supervisor/study-plans/{s.PlanId}/positions")).Content.ReadFromJsonAsync<JsonElement>();
        return list.EnumerateArray().ToDictionary(p => p.GetProperty("exerciseTitle").GetString()!, p => p.GetProperty("inSchoolStuff").GetBoolean());
    }

    /// <summary>
    /// No confirmed homework: the text alone suggests "Unit 3" (B-3100) but marks nothing. Red if the suggestion is read as stuff.
    /// </summary>
    [Fact]
    public async Task Ein_Vorschlag_ohne_Bestaetigung_markiert_nichts()
    {
        var s = await SetupAsync();
        await HomeworkAsync(s, daysAgo: 1, confirmUnit: null);
        Assert.All(await MarksAsync(s), m => Assert.False(m.Value));
    }

    /// <summary>
    /// A confirmed homework on Unit 3 marks the position of Unit 3 and only that one. Red if every position of the plan is
    /// marked, or if the mark is read from the child's current unit instead of the homework (both units are positions here).
    /// </summary>
    [Fact]
    public async Task Bestaetigte_Hausaufgabe_markiert_nur_ihre_Unit()
    {
        var s = await SetupAsync();
        await HomeworkAsync(s, daysAgo: 1, confirmUnit: s.HitUnitId);
        var marks = await MarksAsync(s);
        Assert.True(marks[$"Wörter {s.HitUnitId}"]);
        Assert.False(marks[$"Wörter {s.OtherUnitId}"]);
    }

    /// <summary>
    /// A confirmed homework due 40 days ago is no current stuff. Red if the 28-day window is dropped.
    /// </summary>
    [Fact]
    public async Task Alte_Hausaufgabe_markiert_nichts()
    {
        var s = await SetupAsync();
        await HomeworkAsync(s, daysAgo: 40, confirmUnit: s.HitUnitId);
        Assert.All(await MarksAsync(s), m => Assert.False(m.Value));
    }
}
