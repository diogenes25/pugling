using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1445: the timetable taken over from WebUntis into the weekly timetable. The connector is
/// <see cref="FakeWebUntisConnector"/>; the wire format is <see cref="WebUntisConnectorTests"/>' part. The test zone is UTC.
/// </summary>
public class SchoolTimetableTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private const int StudentId = 4711;
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();
    private readonly SchoolWebAppFactory _host = host;

    private static string Timetable(int childId) => $"/api/v1/supervisor/children/{childId}/timetable";
    private static string Import(int childId) => $"/api/v1/supervisor/children/{childId}/timetable/school-import";

    private async Task<(HttpClient Father, int ChildId)> ChildWithAccessAsync(bool withAccess = true)
    {
        var father = await TestApi.AdultAsync(_host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Stundenplankind"), pin = "1357" }));
        if (withAccess)
            (await father.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/school-account",
                new { server = "nessa.webuntis.com", school = "test-gym", userName = "eltern.test", password = "Geheim-7c41", studentId = StudentId }))
                .EnsureSuccessStatusCode();
        return (father, childId);
    }

    /// <summary>A subject with a unique name, so tests of one host do not see each other's subjects.</summary>
    private static async Task<(int Id, string Name)> SubjectAsync(HttpClient father, string stem)
    {
        var name = TestApi.UniqueName(stem);
        var id = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name }));
        return (id, name);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == status, $"{(int)res.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }

    /// <summary>The next day from today with the weekday <paramref name="day"/> - inside the seven imported days.</summary>
    private static DateOnly Next(DayOfWeek day) => Today.AddDays(((int)day - (int)Today.DayOfWeek + 7) % 7);

    private static List<(string Subject, DayOfWeek Day, string Source, string? Topic)> Rows(JsonElement entries) =>
        [.. entries.EnumerateArray().Select(e => (e.GetProperty("subjectName").GetString()!,
            Enum.Parse<DayOfWeek>(e.GetProperty("dayOfWeek").GetString()!), e.GetProperty("source").GetString()!,
            e.GetProperty("topic").ValueKind == JsonValueKind.Null ? null : e.GetProperty("topic").GetString()))];

    [Fact]
    public async Task Import_Ordnet_Faecher_Zu_Und_Meldet_Unbekannte()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var english = await SubjectAsync(father, "Englisch");
        var french = await SubjectAsync(father, "Franz");
        _fake.NextTimetable = (_, _, _, _) =>
        [
            // Matched by long name, case ignored; the topic comes from the lesson text.
            new(Next(DayOfWeek.Monday), "E", english.Name.ToUpperInvariant(), "Unit 3"),
            // A second lesson of the same subject that day gives no second entry.
            new(Next(DayOfWeek.Monday), "E", english.Name, null),
            // Matched by short name when the long one is unknown.
            new(Next(DayOfWeek.Tuesday), french.Name, "Französisch-unbekannt", null),
            new(Next(DayOfWeek.Wednesday), "Ku", "Kunst-unbekannt", null),
        ];

        var result = await JsonAsync(await father.PostAsync(Import(childId), null));

        Assert.Equal(StudentId, _fake.LastStudentId);
        Assert.Equal((Today, Today.AddDays(6)), (_fake.LastFrom, _fake.LastTo));
        var rows = Rows(result.GetProperty("entries"));
        Assert.Equal(2, rows.Count);
        Assert.Contains((english.Name, DayOfWeek.Monday, "WebUntis", (string?)"Unit 3"), rows);
        Assert.Contains((french.Name, DayOfWeek.Tuesday, "WebUntis", (string?)null), rows);
        Assert.Equal(["Kunst-unbekannt"], result.GetProperty("unmatchedSubjects").EnumerateArray().Select(e => e.GetString()));

        // The list reads the same entries, with their source.
        Assert.Equal(rows.OrderBy(r => r.Day).ThenBy(r => r.Subject), Rows(await JsonAsync(await father.GetAsync(Timetable(childId)))));
    }

    /// <summary>
    /// B-1541: one hour whose short name hits one Pugling subject and whose long name hits another lands on the same subject
    /// in the homework list and in the timetable - the short name's, as decided for homework in B-1444. Red when the
    /// timetable asks the long name first; the second lesson (short name unknown) is red when it stops asking the long name.
    /// </summary>
    [Fact]
    public async Task Hausaufgabe_Und_Stundenplan_Ordnen_Dieselbe_Stunde_Demselben_Fach_Zu()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var shortHit = await SubjectAsync(father, "Kuerzelfach");
        var longHit = await SubjectAsync(father, "Langfach");
        var other = await SubjectAsync(father, "Nur-Lang");
        _fake.Next = (_, _, _) =>
            [new(31, shortHit.Name, "Frau Muster", Today, Today.AddDays(1), "Aufgabe 31", null, false, [StudentId])
                { LongNames = [longHit.Name] }];
        _fake.NextTimetable = (_, _, _, _) =>
        [
            new(Next(DayOfWeek.Monday), shortHit.Name, longHit.Name, null),
            new(Next(DayOfWeek.Tuesday), "NL", other.Name, null),
        ];

        var homework = await JsonAsync(await father.GetAsync($"/api/v1/supervisor/children/{childId}/school-homework"));
        var rows = Rows((await JsonAsync(await father.PostAsync(Import(childId), null))).GetProperty("entries"));

        Assert.Equal(shortHit.Id, homework.EnumerateArray().Single(h => h.GetProperty("id").GetInt64() == 31).GetProperty("subjectId").GetInt32());
        Assert.Contains((shortHit.Name, DayOfWeek.Monday, "WebUntis", (string?)null), rows);
        Assert.Contains((other.Name, DayOfWeek.Tuesday, "WebUntis", (string?)null), rows);
        Assert.Equal(2, rows.Count);
    }

    [Fact]
    public async Task Zweiter_Import_Ersetzt_Nur_Die_Eigenen_Eintraege_Und_Verdoppelt_Nichts()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var english = await SubjectAsync(father, "Englisch");
        var math = await SubjectAsync(father, "Mathe");
        var art = await SubjectAsync(father, "Kunst");
        // The supervisor's own entries: one the school also lists, one it does not.
        (await father.PostAsJsonAsync(Timetable(childId), new { subjectId = english.Id, dayOfWeek = "Monday" })).EnsureSuccessStatusCode();
        (await father.PostAsJsonAsync(Timetable(childId), new { subjectId = art.Id, dayOfWeek = "Friday" })).EnsureSuccessStatusCode();

        _fake.NextTimetable = (_, _, _, _) =>
            [new(Next(DayOfWeek.Monday), "E", english.Name, "x"), new(Next(DayOfWeek.Thursday), "M", math.Name, null)];
        await JsonAsync(await father.PostAsync(Import(childId), null));

        // The school dropped Thursday's maths and moved it to Wednesday; Thursday still has a lesson, so it is replaced.
        _fake.NextTimetable = (_, _, _, _) =>
            [new(Next(DayOfWeek.Monday), "E", english.Name, "x"), new(Next(DayOfWeek.Wednesday), "M", math.Name, null),
             new(Next(DayOfWeek.Thursday), "E", english.Name, null)];
        var rows = Rows((await JsonAsync(await father.PostAsync(Import(childId), null))).GetProperty("entries"));

        Assert.Equal(4, rows.Count);
        Assert.Contains((english.Name, DayOfWeek.Monday, "Manual", (string?)null), rows);
        Assert.Contains((english.Name, DayOfWeek.Thursday, "WebUntis", (string?)null), rows);
        Assert.Contains((art.Name, DayOfWeek.Friday, "Manual", (string?)null), rows);
        Assert.Contains((math.Name, DayOfWeek.Wednesday, "WebUntis", (string?)null), rows);
    }

    [Fact]
    public async Task Ferienwoche_Und_Freier_Tag_Loeschen_Den_Importierten_Stundenplan_Nicht()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var english = await SubjectAsync(father, "Englisch");
        var math = await SubjectAsync(father, "Mathe");
        _fake.NextTimetable = (_, _, _, _) =>
            [new(Next(DayOfWeek.Monday), "E", english.Name, null), new(Next(DayOfWeek.Tuesday), "M", math.Name, null)];
        await JsonAsync(await father.PostAsync(Import(childId), null));

        // Holidays: WebUntis lists no lesson at all. Rot: every imported row deleted, the planner loses its lesson signal.
        _fake.NextTimetable = (_, _, _, _) => [];
        var holiday = Rows((await JsonAsync(await father.PostAsync(Import(childId), null))).GetProperty("entries"));
        Assert.Equal(2, holiday.Count);

        // A day off on Tuesday (public holiday): Monday is replaced, Tuesday's maths stays. Rot: a weekday without lessons replaced.
        _fake.NextTimetable = (_, _, _, _) => [new(Next(DayOfWeek.Monday), "M", math.Name, null)];
        var dayOff = Rows((await JsonAsync(await father.PostAsync(Import(childId), null))).GetProperty("entries"));
        Assert.Equal(2, dayOff.Count);
        Assert.Contains((math.Name, DayOfWeek.Monday, "WebUntis", (string?)null), dayOff);
        Assert.Contains((math.Name, DayOfWeek.Tuesday, "WebUntis", (string?)null), dayOff);
    }

    [Fact]
    public async Task Gescheiterter_Abruf_Laesst_Den_Stundenplan_Stehen()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var english = await SubjectAsync(father, "Englisch");
        _fake.NextTimetable = (_, _, _, _) => [new(Next(DayOfWeek.Monday), "E", english.Name, null)];
        await JsonAsync(await father.PostAsync(Import(childId), null));

        _fake.NextTimetable = (_, _, _, _) =>
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "down");
        await AssertProblemAsync(await father.PostAsync(Import(childId), null), HttpStatusCode.BadGateway, "school_unreachable");
        Assert.Single(Rows(await JsonAsync(await father.GetAsync(Timetable(childId)))));

        _fake.NextTimetable = (_, _, _, _) =>
            throw new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "nope");
        await AssertProblemAsync(await father.PostAsync(Import(childId), null), HttpStatusCode.Conflict, "school_login_failed");
        Assert.Single(Rows(await JsonAsync(await father.GetAsync(Timetable(childId)))));

        // The rejected login is not tried again, as for the homework.
        var calls = _fake.Calls;
        await AssertProblemAsync(await father.PostAsync(Import(childId), null), HttpStatusCode.Conflict, "school_login_failed");
        Assert.Equal(calls, _fake.Calls);
    }

    [Fact]
    public async Task Falsche_Schueler_Id_Hat_Einen_Eigenen_Code_Und_Sperrt_Den_Zugang_Nicht()
    {
        var (father, childId) = await ChildWithAccessAsync();
        _fake.NextTimetable = (_, _, _, _) =>
            throw new SchoolConnectorException(SchoolConnectorFailure.StudentIdRejected, "unknown id");
        await AssertProblemAsync(await father.PostAsync(Import(childId), null), HttpStatusCode.Conflict, "school_student_id_rejected");

        // Not a rejected login: the next import asks the school again (the id may have been fixed) and succeeds.
        var calls = _fake.Calls;
        _fake.NextTimetable = (_, _, _, _) => [];
        (await father.PostAsync(Import(childId), null)).EnsureSuccessStatusCode();
        Assert.Equal(calls + 1, _fake.Calls);
    }

    [Fact]
    public async Task Ohne_Zugang_Kommt_Der_Code_Des_Hausaufgaben_Abrufs()
    {
        var (father, childId) = await ChildWithAccessAsync(withAccess: false);
        var res = await father.PostAsync(Import(childId), null);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Equal("school_account_missing", JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
        Assert.Equal(0, _fake.Calls);
    }

    [Fact]
    public async Task Nur_Ein_Betreuer_Des_Kindes_Darf_Importieren()
    {
        var (_, childId) = await ChildWithAccessAsync();
        var stranger = await TestApi.AdultAsync(_host, await TestApi.IdAsync(await _host.CreateClient().PostAsJsonAsync(
            "/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Fremd"), pin = "2468" })), "2468");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync(Import(childId), null)).StatusCode);
        var child = await TestApi.ChildAsync(_host, childId, "1357");
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PostAsync(Import(childId), null)).StatusCode);
        Assert.Equal(0, _fake.Calls);
    }
}
