using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1446: the timetable taken over from an iCalendar file (the way in without a WebUntis access). The parser is checked on its
/// own; the endpoint on the replacement rule (only the file's entries on the weekdays the file shows), the unmatched subjects and
/// the refusal of an unreadable file.
/// </summary>
public class StundenplanDateiImportTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private static string Url(int childId) => $"/api/v1/supervisor/children/{childId}/timetable";

    private static string Ics(params (string Start, string Summary)[] events) =>
        "BEGIN:VCALENDAR\r\nVERSION:2.0\r\n" + string.Concat(events.Select(e =>
            $"BEGIN:VEVENT\r\nDTSTART:{e.Start}\r\nSUMMARY:{e.Summary}\r\nEND:VEVENT\r\n")) + "END:VCALENDAR\r\n";

    private async Task<(HttpClient Father, int ChildId)> ChildAsync()
    {
        var father = await TestApi.AdultAsync(host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Dateikind"), pin = "1357" }));
        return (father, childId);
    }

    private static async Task<(int Id, string Name)> SubjectAsync(HttpClient father, string stem)
    {
        var name = TestApi.UniqueName(stem);
        return (await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name })), name);
    }

    private static Task<HttpResponseMessage> ImportAsync(HttpClient father, int childId, string ics) =>
        father.PostAsJsonAsync($"{Url(childId)}/file-import", new { ics });

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>
    /// The parser reads weekday and start time from DTSTART (floating, UTC converted by the given function, all-day without a time),
    /// unfolds long lines and unescapes the summary. Red if a UTC time keeps its UTC weekday (the Z event, 23:30 UTC Monday, is
    /// Tuesday here), if folding is not undone or if the all-day event carries a time.
    /// </summary>
    [Fact]
    public void Parser_liest_Wochentag_und_Zeit()
    {
        var ics = "BEGIN:VCALENDAR\nBEGIN:VEVENT\nDTSTART:20261214T080000\nSUMMARY:Englisch\\, Gruppe\n A\nEND:VEVENT\n"
            + "BEGIN:VEVENT\nDTSTART:20261214T233000Z\nSUMMARY:Latein\nEND:VEVENT\n"
            + "BEGIN:VEVENT\nDTSTART;VALUE=DATE:20261216\nSUMMARY:Ausflug\nEND:VEVENT\nEND:VCALENDAR";

        var result = IcsTimetableParser.Parse(ics, utc => utc.AddHours(1));

        Assert.Equal(
            [("Englisch, GruppeA", DayOfWeek.Monday, (TimeOnly?)new TimeOnly(8, 0)), ("Latein", DayOfWeek.Tuesday, new TimeOnly(0, 30)),
                ("Ausflug", DayOfWeek.Wednesday, null)],
            result.Lessons!.Select(l => (l.Subject, l.Day, l.Start)).ToArray());
    }

    /// <summary>
    /// A weekly rule's BYDAY gives a lesson on each weekday; a rule without BYDAY stays the start's day. Red if BYDAY is ignored
    /// (only Monday would come back) or a daily rule is expanded.
    /// </summary>
    [Fact]
    public void Parser_nimmt_BYDAY_einer_woechentlichen_Regel_mit()
    {
        var ics = "BEGIN:VCALENDAR\nBEGIN:VEVENT\nDTSTART:20261214T080000\nRRULE:FREQ=WEEKLY;BYDAY=MO,WE\nSUMMARY:Mathe\nEND:VEVENT\n"
            + "BEGIN:VEVENT\nDTSTART:20261214T090000\nRRULE:FREQ=DAILY;BYDAY=TU\nSUMMARY:Kunst\nEND:VEVENT\nEND:VCALENDAR";

        var lessons = IcsTimetableParser.Parse(ics, utc => utc).Lessons!;

        Assert.Equal([("Mathe", DayOfWeek.Monday), ("Mathe", DayOfWeek.Wednesday), ("Kunst", DayOfWeek.Monday)],
            lessons.Select(l => (l.Subject, l.Day)).ToArray());
    }

    /// <summary>
    /// AK 1 to 3: lessons become entries marked File; a second import replaces only those on the seen weekdays, the hand entry of
    /// the same weekday and subject stays, unmatched subjects are listed. Red if the second import removes the hand entry
    /// (Source Manual must survive), duplicates a slot (unique index would answer 409), leaves the old file entry of a seen weekday
    /// (Mathe on Monday must be gone) or guesses the unknown subject.
    /// </summary>
    [Fact]
    public async Task Import_ersetzt_nur_Datei_Eintraege_und_meldet_Unbekanntes()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        var math = await SubjectAsync(father, "Mathe");
        (await father.PostAsJsonAsync(Url(childId), new { subjectId = math.Id, dayOfWeek = "Tuesday" })).EnsureSuccessStatusCode();

        var first = await JsonAsync(await ImportAsync(father, childId, Ics(
            ("20261214T080000", english.Name), ("20261214T093000", math.Name), ("20261215T080000", math.Name),
            ("20261214T101500", "Kunst"))));
        Assert.Equal(["Kunst"], first.GetProperty("unmatchedSubjects").EnumerateArray().Select(e => e.GetString()!).ToArray());
        var rows = first.GetProperty("entries").EnumerateArray()
            .Select(e => (e.GetProperty("subjectName").GetString(), e.GetProperty("dayOfWeek").GetString(), e.GetProperty("source").GetString(),
                e.GetProperty("timeOfDay").GetString())).ToList();
        Assert.Contains((english.Name, "Monday", "File", "08:00"), rows);
        Assert.Contains((math.Name, "Monday", "File", "09:30"), rows);
        Assert.Contains((math.Name, "Tuesday", "Manual", null), rows); // the hand entry holds its slot; the file's Tuesday Mathe is not doubled
        Assert.DoesNotContain(rows, r => r.Item3 == "File" && r.Item2 == "Tuesday");

        var second = await JsonAsync(await ImportAsync(father, childId, Ics(("20261214T080000", english.Name))));
        var after = second.GetProperty("entries").EnumerateArray()
            .Select(e => (e.GetProperty("subjectName").GetString(), e.GetProperty("dayOfWeek").GetString(), e.GetProperty("source").GetString())).ToList();
        Assert.Contains((english.Name, "Monday", "File"), after);
        Assert.DoesNotContain((math.Name, "Monday", "File"), after);
        Assert.Contains((math.Name, "Tuesday", "Manual"), after);
    }

    /// <summary>
    /// AK 4: an unreadable file changes nothing and names the line. Red if the broken DTSTART on line 7 is skipped (the old
    /// entries would then be replaced by the first event alone) or the answer is not 400 validation_error with "Line 7".
    /// </summary>
    [Fact]
    public async Task Unlesbare_Datei_aendert_nichts_und_nennt_die_Zeile()
    {
        var (father, childId) = await ChildAsync();
        var english = await SubjectAsync(father, "Englisch");
        await JsonAsync(await ImportAsync(father, childId, Ics(("20261214T080000", english.Name))));

        var bad = await ImportAsync(father, childId,
            $"BEGIN:VCALENDAR\nBEGIN:VEVENT\nDTSTART:20261215T080000\nSUMMARY:{english.Name}\nEND:VEVENT\nBEGIN:VEVENT\nDTSTART:morgen früh\nSUMMARY:{english.Name}\nEND:VEVENT\nEND:VCALENDAR");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var body = await bad.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation_error", body.GetProperty("code").GetString());
        Assert.Contains("Line 7", body.GetProperty("detail").GetString());

        var entries = await JsonAsync(await father.GetAsync(Url(childId)));
        Assert.Equal(["Monday"], entries.EnumerateArray().Select(e => e.GetProperty("dayOfWeek").GetString()!).ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await ImportAsync(father, childId, "kein Kalender")).StatusCode);
    }

    [Fact]
    public async Task Fremdes_Kind_antwortet_404()
    {
        var (_, childId) = await ChildAsync();
        var strangerId = await TestApi.IdAsync(await host.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremd"), pin = "3535" }));
        var other = await TestApi.AdultAsync(host, strangerId, "3535");
        Assert.Equal(HttpStatusCode.NotFound, (await ImportAsync(other, childId, Ics(("20261214T080000", "x")))).StatusCode);
    }
}
