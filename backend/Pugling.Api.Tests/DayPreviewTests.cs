using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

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
    /// B-3200: the prep exercise can be played as a warm-up for nothing. Red if it books coins or learning state (the run table and
    /// the child's points must stay empty), if the check says anything but the right answer is right, or if any exercise other
    /// than tomorrow's prep ("Zweite", same unit) can be started here - that would be a back door around the bonus lock.
    /// </summary>
    [Fact]
    public async Task Vorab_Uebung_Laesst_Sich_Ohne_Muenzen_Spielen_Und_Nur_Diese()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        await EnterAsync(father, childId, english.Id, Tomorrow.DayOfWeek);
        var (series, unit) = await BookWithSeriesAsync(father, childId, english.Id, "Unit 1");
        var other = await ExerciseAsync(father, series, unit, "Zweite", 2);
        var prep = await ExerciseAsync(father, series, unit, "Erste", 1);
        await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/homework",
            new { text = "E", dueOn = DateOnly.FromDateTime(_host.Clock.GetUtcNow().UtcDateTime), subjectId = english.Id }));
        var child = await TestApi.ChildAsync(_host, childId, "1357");
        var url = $"/api/v1/student/children/{childId}/warm-up";

        var run = await JsonAsync(await child.PostAsync($"{url}/{prep}/runs", null));
        Assert.Equal((0, 0, 1), (run.GetProperty("runId").GetInt32(), run.GetProperty("coinsPerHit").GetInt32(),
            run.GetProperty("cards").GetArrayLength()));
        var itemIndex = run.GetProperty("cards")[0].GetProperty("itemIndex").GetInt32();

        var right = await JsonAsync(await child.PostAsJsonAsync($"{url}/{prep}/check",
            new { answers = new[] { new { itemIndex, givenAnswer = "42" } } }));
        Assert.Equal((1, 1, 0), (right.GetProperty("total").GetInt32(), right.GetProperty("correct").GetInt32(),
            right.GetProperty("coinsAwarded").GetInt32()));
        var wrong = await JsonAsync(await child.PostAsJsonAsync($"{url}/{prep}/check",
            new { answers = new[] { new { itemIndex, givenAnswer = "41" } } }));
        Assert.Equal(0, wrong.GetProperty("correct").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, (await child.PostAsync($"{url}/{other}/runs", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await child.PostAsJsonAsync($"{url}/{other}/check",
            new { answers = new[] { new { itemIndex, givenAnswer = "42" } } })).StatusCode);
        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.Equal((0, 0), (db.ExtraTrainingRuns.Count(r => r.ChildId == childId), db.ChildPointsEntries.Count(e => e.ChildId == childId)));
    }

    /// <summary>
    /// B-2301: opening the preview remembers the warm-up for tomorrow (once, however often it is opened), and tomorrow's queue
    /// offers it as a free <c>prep</c> entry - only under the enforced planner and only while the homework is open. Red (expected
    /// 1 reminder, then 1 queue entry, then 0 after a hand-in or under a shadow plan) when the preview does not write the reminder,
    /// writes it twice, or the queue ignores the planner mode or the homework status.
    /// </summary>
    [Fact]
    public async Task Vorab_Uebung_Wird_Vorgemerkt_Und_Steht_In_Der_Warteschlange_Von_Morgen()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        await EnterAsync(father, childId, english.Id, Tomorrow.DayOfWeek);
        var (series, unit) = await BookWithSeriesAsync(father, childId, english.Id, "Unit 1");
        var prep = await ExerciseAsync(father, series, unit, "Erste", 1);
        await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/homework",
            new { text = "E", dueOn = Tomorrow, subjectId = english.Id }));
        var child = await TestApi.ChildAsync(_host, childId, "1357");

        await JsonAsync(await child.GetAsync(Preview(childId)));
        await JsonAsync(await child.GetAsync(Preview(childId)));

        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<Pugling.Api.Services.Student.ChildQueueService>();
        var reminder = Assert.Single(db.PrepReminders.Where(r => r.ChildId == childId));
        Assert.Equal((Tomorrow, prep), (reminder.Day, reminder.ExerciseId));

        // Without a plan of that day (planner off) the queue offers nothing.
        Assert.DoesNotContain((await queue.ComputeAsync(childId, Tomorrow, default)).Today, e => e.Kind == "prep");

        var plan = new DailyPlan { ChildId = childId, Day = Tomorrow, Mode = PlannerMode.Shadow, CreatedAt = DateTime.UtcNow };
        db.DailyPlans.Add(plan);
        await db.SaveChangesAsync();
        Assert.DoesNotContain((await queue.ComputeAsync(childId, Tomorrow, default)).Today, e => e.Kind == "prep");

        plan.Mode = PlannerMode.Enforced;
        await db.SaveChangesAsync();
        var entry = Assert.Single((await queue.ComputeAsync(childId, Tomorrow, default)).Today, e => e.Kind == "prep");
        Assert.Equal((prep, 0, false), (entry.ExerciseId, entry.PenaltyCoins, entry.Duty));

        db.Homeworks.Single(h => h.ChildId == childId).Status = Pugling.Contracts.HomeworkStatus.Submitted;
        await db.SaveChangesAsync();
        Assert.DoesNotContain((await queue.ComputeAsync(childId, Tomorrow, default)).Today, e => e.Kind == "prep");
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
