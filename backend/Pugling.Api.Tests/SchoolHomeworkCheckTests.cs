using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// The supervisor's tick on a WebUntis homework: "seen, it is done", above the school's own flag, which WebUntis often leaves
/// unset. The test zone is UTC, so "today" is the UTC calendar day.
/// </summary>
public class SchoolHomeworkCheckTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private const int StudentId = 4711;
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();
    private readonly SchoolWebAppFactory _host = host;

    private static string Homework(int childId) => $"/api/v1/supervisor/children/{childId}/school-homework";
    private static string Check(int childId, long webUntisId) => $"{Homework(childId)}/{webUntisId}/check";

    private async Task<(HttpClient Father, int ChildId)> ChildWithAccessAsync()
    {
        var father = await TestApi.AdultAsync(_host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Hakenkind"), pin = "1357" }));
        await JsonAsync(await father.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/school-account",
            new { server = "nessa.webuntis.com", school = "test-gymnasium", userName = "eltern.test", password = "Pw-1234", studentId = StudentId }));
        return (father, childId);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static WebUntisHomework Hw(long id, DateOnly due, bool completed = false) =>
        new(id, "Mathe", "Frau Muster", due.AddDays(-3), due, $"Aufgabe {id}", null, completed, [StudentId]);

    private async Task<JsonElement> RowAsync(HttpClient father, int childId, long id) =>
        Assert.Single((await JsonAsync(await father.GetAsync(Homework(childId)))).EnumerateArray(),
            h => h.GetProperty("id").GetInt64() == id);

    /// <summary>
    /// A homework WebUntis keeps unticked after its due day is missed until the supervisor ticks it; then it carries the tick
    /// with the supervisor's name and is no longer missed, and taking the tick back makes it missed again. Red if the tick is
    /// not stored, if "missed" ignores it, if the response leaves out who ticked, or if taking it back leaves the row.
    /// </summary>
    [Fact]
    public async Task Der_Haken_Steht_Ueber_WebUntis_Und_Laesst_Sich_Zuruecknehmen()
    {
        var (father, childId) = await ChildWithAccessAsync();
        _fake.Next = (_, _, _) => [Hw(1, Today.AddDays(-1)), Hw(2, Today.AddDays(-2))];

        var before = await RowAsync(father, childId, 1);
        Assert.True(before.GetProperty("missed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("checkedAt").ValueKind);

        var tick = await JsonAsync(await father.PutAsync(Check(childId, 1), null));
        Assert.Equal(1, tick.GetProperty("webUntisId").GetInt64());
        var fatherName = ReadAdultNameOfTick(childId, 1);
        Assert.Equal(fatherName, tick.GetProperty("checkedBy").GetString());

        var after = await RowAsync(father, childId, 1);
        Assert.False(after.GetProperty("missed").GetBoolean());
        // The school's own flag stays what WebUntis says; the tick stands beside it.
        Assert.False(after.GetProperty("completed").GetBoolean());
        Assert.Equal(tick.GetProperty("checkedAt").GetDateTime(), after.GetProperty("checkedAt").GetDateTime());
        Assert.Equal(fatherName, after.GetProperty("checkedBy").GetString());
        // The tick is per homework: the other one stays missed.
        Assert.True((await RowAsync(father, childId, 2)).GetProperty("missed").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync(Check(childId, 1))).StatusCode);
        Assert.True((await RowAsync(father, childId, 1)).GetProperty("missed").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await father.DeleteAsync(Check(childId, 1))).StatusCode);
    }

    /// <summary>
    /// A second tick keeps the first one's time - a double click must not move "ticked on" - and leaves one row. Red if the
    /// second tick adds a row or overwrites the time.
    /// </summary>
    [Fact]
    public async Task Ein_Zweiter_Haken_Behaelt_Den_Ersten()
    {
        var (father, childId) = await ChildWithAccessAsync();
        var first = await JsonAsync(await father.PutAsync(Check(childId, 7), null));
        await Task.Delay(20);
        var second = await JsonAsync(await father.PutAsync(Check(childId, 7), null));

        Assert.Equal(first.GetProperty("checkedAt").GetDateTime(), second.GetProperty("checkedAt").GetDateTime());
        Assert.Equal(1, Read(db => db.SchoolHomeworkChecks.Count(c => c.ChildId == childId)));
    }

    /// <summary>
    /// Only a supervisor of the child ticks, and a WebUntis id is positive. Red if the ownership filter or the id check is
    /// dropped from the tick.
    /// </summary>
    [Fact]
    public async Task Nur_Der_Eigene_Supervisor_Hakt_Ab()
    {
        var (_, childId) = await ChildWithAccessAsync();
        var stranger = await TestApi.AdultAsync(_host, await TestApi.IdAsync(await _host.CreateClient().PostAsJsonAsync(
            "/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Fremd"), pin = "2468" })), "2468");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PutAsync(Check(childId, 3), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync(Check(childId, 3))).StatusCode);
        // The child carries no supervisor role: ticking its own homework off is exactly what the tick must not allow.
        var child = await TestApi.ChildAsync(_host, childId, "1357");
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PutAsync(Check(childId, 3), null)).StatusCode);
        Assert.Equal(0, Read(db => db.SchoolHomeworkChecks.Count(c => c.ChildId == childId)));

        var (father, own) = await ChildWithAccessAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PutAsync(Check(own, 0), null)).StatusCode);
    }

    private string? ReadAdultNameOfTick(int childId, long webUntisId) =>
        Read(db => db.SchoolHomeworkChecks.Include(c => c.Adult)
            .Single(c => c.ChildId == childId && c.WebUntisId == webUntisId).Adult!.Name);

    private T Read<T>(Func<PuglingDbContext, T> query)
    {
        using var scope = _host.Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }
}
