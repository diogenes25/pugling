using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1447: the preview of tomorrow's school day - subjects of tomorrow's weekday and their topic, the school's (WebUntis) first,
/// else the current unit of the child's book in that subject. The test zone is UTC, so "tomorrow" is the next UTC day.
/// </summary>
public class DayPreviewTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    // B-1651: the test and the server read one frozen instant. On the wall clock a case that ran across UTC midnight
    // entered its lessons for one "tomorrow" and asked the server on the next (expected 3 lessons, got 1).
    private readonly SchoolWebAppFactory _host = Frozen(host);
    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();

    private DateOnly Tomorrow => DateOnly.FromDateTime(_host.Clock.GetUtcNow().UtcDateTime).AddDays(1);

    private static SchoolWebAppFactory Frozen(SchoolWebAppFactory host)
    {
        host.Clock.FreezeNow();
        return host;
    }

    private static string Preview(int childId) => $"/api/v1/student/children/{childId}/day-preview";
    private static string Timetable(int childId) => $"/api/v1/supervisor/children/{childId}/timetable";

    private async Task<(HttpClient Father, int ChildId)> ChildAsync()
    {
        var father = await TestApi.AdultAsync(_host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Vorschaukind"), pin = "1357" }));
        return (father, childId);
    }

    private static async Task<(int Id, string Name)> SubjectAsync(HttpClient father, string stem)
    {
        var name = TestApi.UniqueName(stem);
        return (await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name })), name);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task EnterAsync(HttpClient father, int childId, int subjectId, DayOfWeek day, string? time = null) =>
        (await father.PostAsJsonAsync(Timetable(childId), new { subjectId, dayOfWeek = day.ToString(), timeOfDay = time }))
            .EnsureSuccessStatusCode();

    /// <summary>A book of the child in the subject with <paramref name="unitLabel"/> as its current unit; returns the unit id.</summary>
    private static async Task<int> BookAsync(HttpClient father, int childId, int subjectId, string unitLabel) =>
        (await BookWithSeriesAsync(father, childId, subjectId, unitLabel)).UnitId;

    private static async Task<(int SeriesId, int UnitId)> BookWithSeriesAsync(HttpClient father, int childId, int subjectId, string unitLabel)
    {
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, unitLabel);
        (await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/textbooks",
            new
            {
                title = TestApi.UniqueName("Buch"),
                subjectName = (string?)null,
                subjectId,
                grade = (int?)null,
                publisher = (string?)null,
                isbn = (string?)null,
                currentChapter = (string?)null,
                seriesId,
                currentUnitId = unitId
            }))
            .EnsureSuccessStatusCode();
        return (seriesId, unitId);
    }

    private static JsonElement Lesson(JsonElement preview, string subjectName) =>
        preview.GetProperty("lessons").EnumerateArray().Single(l => l.GetProperty("subjectName").GetString() == subjectName);

    private static async Task<int> ExerciseAsync(HttpClient father, int seriesId, int unitId, string title, int orderIndex) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic",
            new { title, orderIndex, rewardPoints = 10, config = new { problems = new[] { new { prompt = "7 × 6", answer = 42, tolerance = 0 } } } }));

    /// <summary>
    /// B-2300 (B-1448 part 1): a subject with an open homework gets the first exercise of the current unit as a warm-up; a
    /// handed-in, overdue or other subject's homework gives none. Red if the warm-up ignores the homework (maths, id 3, would carry
    /// one without it), the status (Latin: submitted), the due day (Erdkunde: yesterday), or picks the later exercise
    /// (English must name "Erste", not "Zweite").
    /// </summary>
    [Fact]
    public async Task Offene_Hausaufgabe_Bringt_Eine_Vorab_Uebung_Aus_Der_Aktuellen_Unit()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        var latin = await SubjectAsync(father, "Latein");
        var math = await SubjectAsync(father, "Mathe");
        var geo = await SubjectAsync(father, "Erdkunde");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var homeworkUrl = $"/api/v1/supervisor/children/{childId}/homework";
        int exerciseOf = 0, homeworkOf = 0;
        foreach (var s in new[] { english, latin, math, geo })
        {
            await EnterAsync(father, childId, s.Id, Tomorrow.DayOfWeek);
            var (series, unit) = await BookWithSeriesAsync(father, childId, s.Id, "Unit 1");
            await ExerciseAsync(father, series, unit, "Zweite", 2);
            var first = await ExerciseAsync(father, series, unit, "Erste", 1);
            if (s == english) exerciseOf = first;
        }
        homeworkOf = await TestApi.IdAsync(await father.PostAsJsonAsync(homeworkUrl, new { text = "E", dueOn = today, subjectId = english.Id }));
        await TestApi.IdAsync(await father.PostAsJsonAsync(homeworkUrl, new { text = "L", dueOn = today, subjectId = latin.Id }));
        await TestApi.IdAsync(await father.PostAsJsonAsync(homeworkUrl, new { text = "G", dueOn = today.AddDays(-1), subjectId = geo.Id }));
        using (var scope = _host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.Homeworks.Single(h => h.ChildId == childId && h.SubjectId == latin.Id).Status = Pugling.Contracts.HomeworkStatus.Submitted;
            await db.SaveChangesAsync();
        }

        var preview = await JsonAsync(await father.GetAsync(Preview(childId)));

        var prep = Lesson(preview, english.Name).GetProperty("prep");
        Assert.Equal(("Erste", exerciseOf, homeworkOf), (prep.GetProperty("exerciseTitle").GetString(),
            prep.GetProperty("exerciseId").GetInt32(), prep.GetProperty("homeworkId").GetInt32()));
        foreach (var other in new[] { latin, math, geo })
            Assert.Equal(JsonValueKind.Null, Lesson(preview, other.Name).GetProperty("prep").ValueKind);
    }

    /// <summary>
    /// B-3200: the warm-up named by <c>prep</c> is playable by the child - cards, then a check - and pays and books nothing. Red if the
    /// warm-up runs through the bonus path (coins awarded, a run row), if it grades nothing (correct stays 0 for the right answer), if
    /// any exercise of the unit may be played (the second one must answer 404), or if the father may play (403).
    /// </summary>
    [Fact]
    public async Task Vorab_Uebung_Laesst_Sich_Spielen_Ohne_Muenzen_Und_Ohne_Buchung()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        await EnterAsync(father, childId, english.Id, Tomorrow.DayOfWeek);
        var (series, unit) = await BookWithSeriesAsync(father, childId, english.Id, "Unit 1");
        var second = await ExerciseAsync(father, series, unit, "Zweite", 2);
        var first = await ExerciseAsync(father, series, unit, "Erste", 1);
        await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/homework",
            new { text = "E", dueOn = Tomorrow, subjectId = english.Id }));
        var child = await TestApi.ChildAsync(_host, childId, "1357");
        var url = $"/api/v1/student/children/{childId}/warm-up";

        var run = await JsonAsync(await child.PostAsync($"{url}/{first}/runs", null));
        Assert.Equal((0, 1, 0), (run.GetProperty("runId").GetInt32(), run.GetProperty("cards").GetArrayLength(),
            run.GetProperty("cards")[0].GetProperty("coinsPerHit").GetInt32()));
        var wrong = await JsonAsync(await child.PostAsJsonAsync($"{url}/{first}/check",
            new { answers = new[] { new { itemIndex = 0, givenAnswer = "41" } } }));
        var right = await JsonAsync(await child.PostAsJsonAsync($"{url}/{first}/check",
            new { answers = new[] { new { itemIndex = 0, givenAnswer = "42" } } }));

        Assert.Equal((0, 1, 0, 0), (wrong.GetProperty("correct").GetInt32(), right.GetProperty("correct").GetInt32(),
            right.GetProperty("coinsAwarded").GetInt32(), wrong.GetProperty("coinsAwarded").GetInt32()));
        Assert.Equal(HttpStatusCode.NotFound, (await child.PostAsync($"{url}/{second}/runs", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await father.PostAsync($"{url}/{first}/runs", null)).StatusCode);
        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.False(db.ExtraTrainingRuns.Any(r => r.ChildId == childId));
        Assert.False(db.ChildPointsEntries.Any(e => e.ChildId == childId));
    }

    /// <summary>
    /// B-2301: on the school day itself the same warm-up is offered again - <c>today=true</c> reads today's lessons (a stateless reading,
    /// nothing stored), the default still reads tomorrow's, and the warm-up path plays it. Red if <c>today</c> is ignored (the day-view
    /// shows tomorrow's empty timetable), if the warm-up only accepts tomorrow's prep (404 on the morning), or if the reading writes a
    /// run or a coin entry.
    /// </summary>
    [Fact]
    public async Task Am_Schultag_Selbst_Bleibt_Die_Vorab_Uebung_Spielbar()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        var today = Tomorrow.AddDays(-1);
        // Lessons only today: tomorrow's timetable stays empty, so tomorrow's preview cannot be what plays the warm-up.
        await EnterAsync(father, childId, english.Id, today.DayOfWeek);
        var (series, unit) = await BookWithSeriesAsync(father, childId, english.Id, "Unit 1");
        var first = await ExerciseAsync(father, series, unit, "Erste", 1);
        await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/homework",
            new { text = "E", dueOn = today, subjectId = english.Id }));
        var child = await TestApi.ChildAsync(_host, childId, "1357");

        var morning = await JsonAsync(await child.GetAsync($"{Preview(childId)}?today=true"));
        var evening = await JsonAsync(await child.GetAsync(Preview(childId)));
        var run = await child.PostAsync($"/api/v1/student/children/{childId}/warm-up/{first}/runs", null);

        Assert.Equal(today, DateOnly.Parse(morning.GetProperty("day").GetString()!));
        Assert.Equal(first, morning.GetProperty("lessons")[0].GetProperty("prep").GetProperty("exerciseId").GetInt32());
        Assert.Equal(0, evening.GetProperty("lessons").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, run.StatusCode);
        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.False(db.ExtraTrainingRuns.Any(r => r.ChildId == childId));
    }

    [Fact]
    public async Task Morgen_Zeigt_Faecher_Mit_Thema_Aus_Der_Schule_Sonst_Aus_Der_Unit()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        var latin = await SubjectAsync(father, "Latein");
        var math = await SubjectAsync(father, "Mathe");
        var art = await SubjectAsync(father, "Kunst");
        // English: the school names a topic (imported from WebUntis) AND a book unit exists - the school wins.
        (await father.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/school-account",
            new { server = "nessa.webuntis.com", school = "test-gym", userName = "eltern.test", password = "Geheim-7c41", studentId = 4711 }))
            .EnsureSuccessStatusCode();
        _fake.NextTimetable = (_, _, _, _) => [new(Tomorrow, "E", english.Name, "Simple past")];
        await JsonAsync(await father.PostAsync($"{Timetable(childId)}/school-import", null));
        await BookAsync(father, childId, english.Id, "Unit 2");
        // Latin: no school topic, but a book with a current unit.
        await EnterAsync(father, childId, latin.Id, Tomorrow.DayOfWeek, "3. Stunde");
        var latinUnit = await BookAsync(father, childId, latin.Id, "Lektion 7");
        // A second, newer book of the subject: the older one with a unit wins (the story's risk 2).
        await BookAsync(father, childId, latin.Id, "Lektion 9");
        // Maths: neither - a lesson without topic. Neither a book of ANOTHER subject nor ANOTHER child's maths book lends it a unit.
        await EnterAsync(father, childId, math.Id, Tomorrow.DayOfWeek);
        var sibling = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Geschwister"), pin = "1357" }));
        await BookAsync(father, sibling, math.Id, "Bruchrechnung");
        // Art is on another weekday: not tomorrow.
        await EnterAsync(father, childId, art.Id, Tomorrow.AddDays(1).DayOfWeek);

        var preview = await JsonAsync(await father.GetAsync(Preview(childId)));

        Assert.Equal(Tomorrow.ToString("yyyy-MM-dd"), preview.GetProperty("day").GetString());
        Assert.Equal(3, preview.GetProperty("lessons").GetArrayLength());
        var en = Lesson(preview, english.Name);
        Assert.Equal(("Simple past", "School"), (en.GetProperty("topic").GetString(), en.GetProperty("topicSource").GetString()));
        var la = Lesson(preview, latin.Name);
        Assert.Equal(("Lektion 7", "Unit", latinUnit, "3. Stunde"), (la.GetProperty("topic").GetString(),
            la.GetProperty("topicSource").GetString(), la.GetProperty("unitId").GetInt32(), la.GetProperty("timeOfDay").GetString()));
        var ma = Lesson(preview, math.Name);
        Assert.Equal(JsonValueKind.Null, ma.GetProperty("topic").ValueKind);
        Assert.Equal("None", ma.GetProperty("topicSource").GetString());
    }

    [Fact]
    public async Task Ein_Altes_Schulthema_Gilt_Nicht_Fuer_Morgen_Die_Unit_Springt_Ein()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        (await father.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/school-account",
            new { server = "nessa.webuntis.com", school = "test-gym", userName = "eltern.test", password = "Geheim-7c41", studentId = 4711 }))
            .EnsureSuccessStatusCode();
        _fake.NextTimetable = (_, _, _, _) => [new(Tomorrow, "E", english.Name, "Simple past")];
        await JsonAsync(await father.PostAsync($"{Timetable(childId)}/school-import", null));
        await BookAsync(father, childId, english.Id, "Unit 2");
        // The import is a week older: its window (import day + 6) ended before tomorrow.
        using (var scope = _host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            foreach (var entry in db.TimetableEntries.Where(t => t.ChildId == childId)) entry.CreatedAt = entry.CreatedAt.AddDays(-7);
            await db.SaveChangesAsync();
        }

        var en = Lesson(await JsonAsync(await father.GetAsync(Preview(childId))), english.Name);

        // Rot: the stale text shown as tomorrow's school topic.
        Assert.Equal(("Unit 2", "Unit"), (en.GetProperty("topic").GetString(), en.GetProperty("topicSource").GetString()));
    }

    [Fact]
    public async Task Kind_Liest_Seine_Vorschau_Ohne_Dass_Etwas_Gebucht_Oder_Geplant_Wird()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        await EnterAsync(father, childId, english.Id, Tomorrow.DayOfWeek);
        var child = await TestApi.ChildAsync(_host, childId, "1357");

        int Count(PuglingDbContext db) => db.ChildPointsEntries.Count(p => p.ChildId == childId) + db.DailyPlans.Count(p => p.ChildId == childId);
        int before;
        using (var scope = _host.Services.CreateScope()) before = Count(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());

        var preview = await JsonAsync(await child.GetAsync(Preview(childId)));

        // The child reads its own preview (Lesson's Single is the presence check).
        Assert.Equal("None", Lesson(preview, english.Name).GetProperty("topicSource").GetString());
        using (var scope = _host.Services.CreateScope())
            Assert.Equal(before, Count(scope.ServiceProvider.GetRequiredService<PuglingDbContext>()));
    }

    [Fact]
    public async Task Stunden_Stehen_In_Schulreihenfolge_Nicht_Alphabetisch()
    {
        var (father, childId) = await ChildAsync();
        // B-3500: "10. Stunde" sorted before "3. Stunde" as text. Rot: ordering by the raw text gives 10, 3, 8.
        var third = await SubjectAsync(father, "Aaa");
        var tenth = await SubjectAsync(father, "Bbb");
        var clock = await SubjectAsync(father, "Ccc");
        await EnterAsync(father, childId, tenth.Id, Tomorrow.DayOfWeek, "10. Stunde");
        await EnterAsync(father, childId, third.Id, Tomorrow.DayOfWeek, "3. Stunde");
        await EnterAsync(father, childId, clock.Id, Tomorrow.DayOfWeek, "08:00");

        var preview = await JsonAsync(await father.GetAsync(Preview(childId)));

        var names = preview.GetProperty("lessons").EnumerateArray().Select(l => l.GetProperty("subjectName").GetString()).ToList();
        Assert.Equal([third.Name, tenth.Name, clock.Name], names);
        // The father's list follows the same order within the weekday.
        var list = await JsonAsync(await father.GetAsync(Timetable(childId)));
        Assert.Equal(names, list.EnumerateArray().Select(e => e.GetProperty("subjectName").GetString()).ToList());
    }

    [Theory]
    [InlineData("3. Stunde", "10. Stunde")]
    [InlineData("1./2. Stunde", "3. Stunde")]
    [InlineData("10. Stunde", "08:00")]
    [InlineData("08:00", "09:30")]
    [InlineData("9:30", "10:00")]
    [InlineData("10:00", "Nachmittag")]
    [InlineData("Nachmittag", null)]
    public void Der_Schluessel_Ordnet_Die_Beispiele(string earlier, string? later) =>
        Assert.True(Comparer<(int, int, string)>.Default.Compare(LessonOrder.Key(earlier), LessonOrder.Key(later)) < 0);

    [Fact]
    public async Task Ohne_Stunden_Morgen_Ist_Die_Liste_Leer()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        await EnterAsync(father, childId, english.Id, Tomorrow.AddDays(1).DayOfWeek);
        // A sibling has a lesson tomorrow: it is not this child's. Rot: the timetable read without the child.
        var sibling = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Geschwister"), pin = "1357" }));
        await EnterAsync(father, sibling, english.Id, Tomorrow.DayOfWeek);

        var preview = await JsonAsync(await father.GetAsync(Preview(childId)));

        Assert.Equal(0, preview.GetProperty("lessons").GetArrayLength());
    }

    [Fact]
    public async Task Fremdes_Kind_Ist_Nicht_Zu_Sehen()
    {
        var (_, childId) = await ChildAsync();
        var stranger = await TestApi.AdultAsync(_host, await TestApi.IdAsync(await _host.CreateClient().PostAsJsonAsync(
            "/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Fremd"), pin = "2468" })), "2468");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(Preview(childId))).StatusCode);
    }
}
