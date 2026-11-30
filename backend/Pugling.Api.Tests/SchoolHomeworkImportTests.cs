using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1260: the daily import of the school homework into Pugling homework - one per subject, due today, confirmed by the
/// child's hand-in. The clock stands on a fixed Wednesday (the test zone is UTC), so the weekday and the two o'clock rule do
/// not depend on when the suite runs.
/// </summary>
public class SchoolHomeworkImportTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private const int StudentId = 4711;

    /// <summary>A Wednesday, half past two - after the import time.</summary>
    private static readonly DateTimeOffset Wednesday = new(2026, 12, 2, 14, 30, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Wednesday.UtcDateTime);

    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();
    private readonly SchoolWebAppFactory _host = Frozen(host);

    private static SchoolWebAppFactory Frozen(SchoolWebAppFactory host)
    {
        host.Clock.FreezeAt(Wednesday);
        return host;
    }

    private static string Import(int childId) => $"/api/v1/supervisor/children/{childId}/school-homework/import";

    private async Task<(HttpClient Father, int ChildId)> ChildWithAccessAsync()
    {
        var father = await TestApi.AdultAsync(_host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Hausaufgabenkind"), pin = "1357" }));
        await JsonAsync(await father.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/school-account",
            new { server = "nessa.webuntis.com", school = "test-gymnasium", userName = "eltern.test", password = "Pw-1234", studentId = StudentId }));
        return (father, childId);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static WebUntisHomework Hw(long id, string subject, DateOnly due, DateOnly? assigned = null, bool completed = false,
        long elementId = StudentId, string? remark = null) =>
        new(id, subject, "Frau Muster", assigned ?? Today, due, $"Aufgabe {id}", remark, completed, [elementId]);

    private T Read<T>(Func<PuglingDbContext, T> query)
    {
        using var scope = _host.Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private Task RunTimerAsync() =>
        ActivatorUtilities.CreateInstance<SchoolHomeworkImportTimer>(_host.Services).RunOnceAsync(CancellationToken.None);

    /// <summary>
    /// One homework per subject, due today, from the entries still to be done. Red if an entry ticked off in WebUntis, due
    /// today or before, set in the future or recorded for a sibling is taken over, if two entries of one subject become two
    /// homework, or if a matched subject is not set.
    /// </summary>
    [Fact]
    public async Task Je_Fach_Eine_Hausaufgabe_Faellig_Heute_Nur_Aus_Offenen_Eintraegen()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var englisch = await TestApi.DefaultSubjectIdAsync(father);
        var englischName = Read(db => db.Subjects.First(s => s.Id == englisch).Name);
        _fake.Next = (_, _, _) =>
        [
            Hw(1, englischName.ToUpperInvariant(), Today.AddDays(2), remark: "mit Vokabeln"),
            Hw(2, englischName, Today.AddDays(1)),
            Hw(3, "Tanz-AG", Today.AddDays(1)),
            Hw(4, "Tanz-AG", Today.AddDays(3), completed: true),
            Hw(5, "Tanz-AG", Today, assigned: Today.AddDays(-2)),
            Hw(6, "Tanz-AG", Today.AddDays(2), assigned: Today.AddDays(1)),
            Hw(7, "Tanz-AG", Today.AddDays(2), elementId: 999),
        ];

        var result = await JsonAsync(await father.PostAsync(Import(childId), null));

        Assert.Equal(3, result.GetProperty("taken").GetInt32());
        var created = result.GetProperty("created").EnumerateArray().ToList();
        Assert.Equal(2, created.Count);
        Assert.All(created, h => Assert.Equal(Today.ToString("yyyy-MM-dd"), h.GetProperty("dueOn").GetString()));

        var english = Assert.Single(created, h => h.GetProperty("subjectId").ValueKind == JsonValueKind.Number);
        Assert.Equal(englisch, english.GetProperty("subjectId").GetInt32());
        // Due day first, each entry on its own line with its due day; the matched subject is not repeated in the text.
        Assert.Equal($"Aufgabe 2 – fällig {Today.AddDays(1):dd.MM.}\nAufgabe 1 (mit Vokabeln) – fällig {Today.AddDays(2):dd.MM.}",
            english.GetProperty("text").GetString());

        var math = Assert.Single(created, h => h.GetProperty("subjectId").ValueKind == JsonValueKind.Null);
        Assert.Equal($"Tanz-AG:\nAufgabe 3 – fällig {Today.AddDays(1):dd.MM.}", math.GetProperty("text").GetString());
    }

    /// <summary>
    /// Each WebUntis entry comes once: a second import finds nothing, a new entry comes alone, and a homework the supervisor
    /// deleted does not come back. Red without the import record or if deleting the homework deletes the record with it.
    /// </summary>
    [Fact]
    public async Task Jeder_Eintrag_Kommt_Nur_Einmal()
    {
        var (father, childId) = await ChildWithAccessAsync();
        List<WebUntisHomework> school = [Hw(10, "Tanz-AG", Today.AddDays(1))];
        _fake.Next = (_, _, _) => school;

        var first = await JsonAsync(await father.PostAsync(Import(childId), null));
        Assert.Equal(1, first.GetProperty("taken").GetInt32());
        var again = await JsonAsync(await father.PostAsync(Import(childId), null));
        Assert.Equal(0, again.GetProperty("taken").GetInt32());
        Assert.Empty(again.GetProperty("created").EnumerateArray());

        school.Add(Hw(11, "Tanz-AG", Today.AddDays(2)));
        var later = await JsonAsync(await father.PostAsync(Import(childId), null));
        Assert.Equal(1, later.GetProperty("taken").GetInt32());
        Assert.Equal($"Tanz-AG:\nAufgabe 11 – fällig {Today.AddDays(2):dd.MM.}",
            Assert.Single(later.GetProperty("created").EnumerateArray()).GetProperty("text").GetString());

        var firstId = first.GetProperty("created")[0].GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent,
            (await father.DeleteAsync($"/api/v1/supervisor/children/{childId}/homework/{firstId}")).StatusCode);
        Assert.Equal(0, (await JsonAsync(await father.PostAsync(Import(childId), null))).GetProperty("taken").GetInt32());
        Assert.Equal(2, Read(db => db.SchoolHomeworkImports.Count(i => i.ChildId == childId)));
    }

    /// <summary>
    /// The child's "yes" is the hand-in: the imported homework is in its list and handing it in marks it submitted in time.
    /// Red if the import made the homework somewhere the child does not read, or due on another day than today.
    /// </summary>
    [Fact]
    public async Task Das_Kind_Bestaetigt_Mit_Der_Abgabe()
    {
        var (father, childId) = await ChildWithAccessAsync();
        _fake.Next = (_, _, _) => [Hw(20, "Tanz-AG", Today.AddDays(1))];
        var id = (await JsonAsync(await father.PostAsync(Import(childId), null))).GetProperty("created")[0].GetProperty("id").GetInt32();

        var child = await TestApi.ChildAsync(_host, childId, "1357");
        var mine = Assert.Single((await JsonAsync(await child.GetAsync("/api/v1/student/homework"))).EnumerateArray());
        Assert.Equal(id, mine.GetProperty("id").GetInt32());
        Assert.Equal("Open", mine.GetProperty("status").GetString());

        var done = await JsonAsync(await child.PostAsync($"/api/v1/student/homework/{id}/submissions", null));
        Assert.Equal("Submitted", done.GetProperty("status").GetString());
        Assert.True(done.GetProperty("submissions")[0].GetProperty("inTime").GetBoolean());
    }

    /// <summary>
    /// The timer imports on a school day from two o'clock, once per day: not before, not on a weekend, and a second pass
    /// the same day does not ask WebUntis again. Red if any of the three gates is missing or the day is not noted.
    /// </summary>
    [Fact]
    public async Task Timer_Importiert_Werktags_Ab_Vierzehn_Uhr_Einmal()
    {
        var (_, childId) = await ChildWithAccessAsync();
        _fake.Next = (_, _, _) => [Hw(30, "Tanz-AG", Today.AddDays(1))];
        int Homework() => Read(db => db.Homeworks.Count(h => h.ChildId == childId));
        DateOnly? Noted() => Read(db => db.SchoolAccounts.Single(a => a.ChildId == childId).LastImportOn);

        _host.Clock.FreezeAt(new DateTimeOffset(2026, 12, 2, 13, 59, 0, TimeSpan.Zero));
        await RunTimerAsync();
        _host.Clock.FreezeAt(new DateTimeOffset(2026, 12, 5, 15, 0, 0, TimeSpan.Zero)); // Saturday
        await RunTimerAsync();
        Assert.Equal(0, Homework());
        Assert.Null(Noted());

        _host.Clock.FreezeAt(Wednesday);
        await RunTimerAsync();
        Assert.Equal(1, Homework());
        Assert.Equal(Today, Noted());

        var calls = _fake.Calls;
        await RunTimerAsync();
        Assert.Equal(calls, _fake.Calls);
        Assert.DoesNotContain(_host.Services.GetServices<IHostedService>(), h => h is SchoolHomeworkImportTimer);
    }

    /// <summary>
    /// An unreachable school is tried again on the next tick, a rejected login is not (it would count toward the school's
    /// lockout). Red if the timer notes the day after an unreachable school or keeps retrying a rejected login.
    /// </summary>
    [Fact]
    public async Task Timer_Versucht_Nur_Eine_Unerreichbare_Schule_Erneut()
    {
        var (_, unreachable) = await ChildWithAccessAsync();
        var (_, rejected) = await ChildWithAccessAsync();
        _fake.Next = (login, _, _) => throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "down");
        // Only these two children: the class shares its host, earlier cases' children were noted already.
        await RunTimerAsync();
        Assert.Null(Read(db => db.SchoolAccounts.Single(a => a.ChildId == unreachable).LastImportOn));

        _fake.Next = (_, _, _) => throw new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "rejected");
        await RunTimerAsync();
        Assert.Equal(Today, Read(db => db.SchoolAccounts.Single(a => a.ChildId == rejected).LastImportOn));
        Assert.Equal(Today, Read(db => db.SchoolAccounts.Single(a => a.ChildId == unreachable).LastImportOn));
    }
}
