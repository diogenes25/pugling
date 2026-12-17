using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-3100: a homework's text suggests a unit and a word range of the child's book; only the supervisor's confirmation is
/// stored, and the suggestion counts for nothing. Each case names the change that turns it red.
/// </summary>
public class HomeworkStoffTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>
    /// The rules on their own. Red if "Kapitel 3, Vokabeln 1 bis 5" reads another unit or range, an inverted range
    /// ("5 bis 1") is kept, or a text without a unit keyword (only "Seite 3") yields a unit.
    /// </summary>
    [Theory]
    [InlineData("Kapitel 3, Vokabeln 1 bis 5 lernen", 3, 1, 5)]
    [InlineData("Unit 12: Wörter 10-20", 12, 10, 20)]
    [InlineData("Unité 4 lernen", 4, null, null)]
    [InlineData("Vokabeln 5 bis 1 aus Unit 2", 2, null, null)]
    public void Parser_liest_Unit_und_Wortbereich(string text, int unit, int? from, int? to) =>
        Assert.Equal(new HomeworkStoffParser.Reading(unit, from, to), HomeworkStoffParser.Parse(text));

    [Theory]
    [InlineData("Arbeitsblatt Seite 3 fertig machen")]
    [InlineData("")]
    [InlineData(null)]
    public void Parser_liest_nichts_ohne_Unit(string? text) => Assert.Null(HomeworkStoffParser.Parse(text));

    private sealed record Setup(HttpClient Father, int ChildId, int SubjectId, int SeriesId, int UnitId)
    {
        public string Url => $"/api/v1/supervisor/children/{ChildId}/homework";
    }

    // A child with a book of a fresh subject whose unit "Unit 3 – Growing up" holds a vocabulary exercise of six words.
    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Stoff-Kind"), pin = "9531" }));
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Englisch-Stoff") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 3 – Growing up");
        (await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", new
        {
            title = "Wörter",
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                direction = "front-to-back",
                sourceLang = "en",
                targetLang = "de",
                items = new[] { "a", "b", "c", "d", "e", "f" }.Select(w => new { front = w + "x", back = w + "y" }),
            },
        })).EnsureSuccessStatusCode();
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
            currentUnitId = unitId,
        })).EnsureSuccessStatusCode();
        return new Setup(father, childId, subjectId, seriesId, unitId);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> SetAsync(Setup s, string text, int? subjectId = null) =>
        s.Father.PostAsJsonAsync(s.Url, new { subjectId = subjectId ?? s.SubjectId, text, dueOn = "2030-01-01" });

    /// <summary>
    /// AK 1 and 2: "Kapitel 3, Vokabeln 1 bis 5" suggests the unit and range but stores nothing - <c>stoff</c> stays empty until the
    /// father confirms; a text without a rule hit, a range beyond the six words, and a subject-less homework suggest nothing. Red
    /// if the suggestion is written as the confirmation (stoff set), if "1 bis 9" is suggested against six words, or if no rule hit
    /// still suggests.
    /// </summary>
    [Fact]
    public async Task Vorschlag_aus_dem_Text_zaehlt_nicht_bis_der_Vater_bestaetigt()
    {
        var s = await SetupAsync();
        var hit = await JsonAsync(await SetAsync(s, "Kapitel 3, Vokabeln 1 bis 5"));
        Assert.Equal(JsonValueKind.Null, hit.GetProperty("stoff").ValueKind);
        var suggestion = hit.GetProperty("stoffSuggestion");
        Assert.Equal((s.UnitId, 1, 5), (suggestion.GetProperty("seriesUnitId").GetInt32(), suggestion.GetProperty("wordFrom").GetInt32(), suggestion.GetProperty("wordTo").GetInt32()));

        foreach (var text in new[] { "Arbeitsblatt fertig", "Kapitel 3, Vokabeln 1 bis 9", "Kapitel 7" })
            Assert.Equal(JsonValueKind.Null, (await JsonAsync(await SetAsync(s, text))).GetProperty("stoffSuggestion").ValueKind);
        var noSubject = await JsonAsync(await s.Father.PostAsJsonAsync(s.Url, new { text = "Kapitel 3, Vokabeln 1 bis 5", dueOn = "2030-01-01" }));
        Assert.Equal(JsonValueKind.Null, noSubject.GetProperty("stoffSuggestion").ValueKind);
    }

    /// <summary>
    /// Confirm, change, clear: the confirmation is stored and read back (it also leaves the list, so it was written to the
    /// database), the suggestion steps aside while one stands, and clearing brings the suggestion back. A word range beyond the
    /// word list, one number alone and a unit of no book of the child are refused. Red if the stored range is not read back, if a
    /// range of 9 is accepted for six words, or if a foreign unit is accepted.
    /// </summary>
    [Fact]
    public async Task Bestaetigen_aendern_und_loeschen_mit_Pruefung()
    {
        var s = await SetupAsync();
        var id = (await JsonAsync(await SetAsync(s, "Kapitel 3, Vokabeln 1 bis 5"))).GetProperty("id").GetInt32();
        var url = $"{s.Url}/{id}/stoff";

        var confirmed = await JsonAsync(await s.Father.PutAsJsonAsync(url, new { seriesUnitId = s.UnitId, wordFrom = 2, wordTo = 4 }));
        Assert.Equal((2, 4), (confirmed.GetProperty("stoff").GetProperty("wordFrom").GetInt32(), confirmed.GetProperty("stoff").GetProperty("wordTo").GetInt32()));
        Assert.Equal(JsonValueKind.Null, confirmed.GetProperty("stoffSuggestion").ValueKind);
        var listed = (await JsonAsync(await s.Father.GetAsync(s.Url))).EnumerateArray().Single(h => h.GetProperty("id").GetInt32() == id);
        Assert.Equal(4, listed.GetProperty("stoff").GetProperty("wordTo").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await s.Father.PutAsJsonAsync(url, new { seriesUnitId = s.UnitId, wordFrom = 1, wordTo = 9 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Father.PutAsJsonAsync(url, new { seriesUnitId = s.UnitId, wordFrom = 1 })).StatusCode);
        var other = await SetupAsync();
        Assert.False((await s.Father.PutAsJsonAsync(url, new { seriesUnitId = other.UnitId })).IsSuccessStatusCode);

        // The child itself (a student token) may not confirm stuff.
        var child = await TestApi.ChildAsync(factory);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PutAsJsonAsync(url, new { seriesUnitId = s.UnitId })).StatusCode);
        // A unit of this child's book in another subject is no stuff of an English homework.
        var otherSubject = await TestApi.IdAsync(await s.Father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Latein-Stoff") }));
        var (latinSeries, latinUnit) = await TestApi.CreateSeriesAndUnitAsync(s.Father, otherSubject, "Unit 1");
        (await s.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{s.ChildId}/textbooks", new
        {
            title = TestApi.UniqueName("Buch"),
            subjectName = (string?)null,
            subjectId = otherSubject,
            grade = (int?)null,
            publisher = (string?)null,
            isbn = (string?)null,
            currentChapter = (string?)null,
            seriesId = latinSeries,
            currentUnitId = latinUnit,
        })).EnsureSuccessStatusCode();
        Assert.False((await s.Father.PutAsJsonAsync(url, new { seriesUnitId = latinUnit })).IsSuccessStatusCode);

        var whole = await JsonAsync(await s.Father.PutAsJsonAsync(url, new { seriesUnitId = s.UnitId }));
        Assert.Equal(JsonValueKind.Null, whole.GetProperty("stoff").GetProperty("wordFrom").ValueKind);

        var cleared = await JsonAsync(await s.Father.PutAsJsonAsync(url, new { seriesUnitId = (int?)null }));
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("stoff").ValueKind);
        Assert.Equal(5, cleared.GetProperty("stoffSuggestion").GetProperty("wordTo").GetInt32());
    }

    /// <summary>
    /// Decision 1, doubt means no suggestion: a second unit of the same book that also carries "Unit 3" makes the number
    /// ambiguous. Red if the first match is taken.
    /// </summary>
    [Fact]
    public async Task Mehrdeutige_Unit_Nummer_ergibt_keinen_Vorschlag()
    {
        var s = await SetupAsync();
        (await s.Father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{s.SeriesId}/units", new
        {
            label = "Unit 3 – Revision",
            grade = (int?)null,
            orderIndex = 2,
            topics = (string?)null,
            grammar = (string?)null,
            vocabularyNotes = (string?)null,
        })).EnsureSuccessStatusCode();
        var created = await JsonAsync(await SetAsync(s, "Kapitel 3, Vokabeln 1 bis 5"));
        Assert.Equal(JsonValueKind.Null, created.GetProperty("stoffSuggestion").ValueKind);
    }
}
