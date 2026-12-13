using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1752: the supervisor's class-test list shows the forecast of the mock exams beside the grade - the grade of the latest
/// day with a graded first round, and how many days have one. B-1753: a class test carries its own grading key, which the
/// mock exam reads when grading, so it also re-grades rounds written before it was set. Rounds of earlier days are written
/// straight into the database: a day of its own cannot be reached through the API within one test.
/// </summary>
public class ProbePrognoseVaterTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Father, int ChildId, int ClassTestId);

    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Prognose-Kind"), pin = "7" + Random.Shared.Next(100, 999) }));
        var res = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
            new { childId, title = "Vokabeltest", scheduledDate = "2099-05-01" });
        res.EnsureSuccessStatusCode();
        var classTestId = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        return new Setup(father, childId, classTestId);
    }

    /// <summary>A round of the given day; <paramref name="completed"/> false leaves it open.</summary>
    private void Round(Setup s, string day, int graded, int correct, bool completed = true, int minute = 0)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var date = DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture);
        db.ProbeRuns.Add(new ProbeRun
        {
            KlassenarbeitId = s.ClassTestId,
            Day = date,
            StartedAt = date.ToDateTime(new TimeOnly(15, minute), DateTimeKind.Utc),
            CompletedAt = completed ? date.ToDateTime(new TimeOnly(16, minute), DateTimeKind.Utc) : null,
            GradedCount = graded,
            CorrectCount = correct,
        });
        db.SaveChanges();
    }

    private static async Task<JsonElement> RowAsync(Setup s)
    {
        var list = await s.Father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/class-tests?childId={s.ChildId}");
        return Assert.Single(list.EnumerateArray());
    }

    private static async Task<JsonElement> DetailAsync(Setup s) =>
        (await s.Father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/class-tests/{s.ClassTestId}")).GetProperty("klassenarbeit");

    private static async Task<int> OverviewGradeAsync(Setup s)
    {
        var overview = await s.Father.GetFromJsonAsync<JsonElement>(
            $"/api/v1/student/children/{s.ChildId}/class-tests/{s.ClassTestId}/probes");
        return Assert.Single(overview.GetProperty("days").EnumerateArray()).GetProperty("forecastGrade").GetInt32();
    }

    private static int? Grade(JsonElement row) =>
        row.GetProperty("probeForecastGrade").ValueKind == JsonValueKind.Null ? null : row.GetProperty("probeForecastGrade").GetInt32();

    private static decimal[] Bounds(JsonElement row, string field) =>
        [.. row.GetProperty(field).EnumerateArray().Select(e => e.GetDecimal())];

    private static Task<HttpResponseMessage> KeyAsync(Setup s, object body) =>
        s.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}", body);

    /// <summary>
    /// B-1752 AK 1 / decision 1: three days - the latest counts, not the mean or the first; list and detail agree. Red when
    /// the list takes the first day (grade 5) or a mean, or counts rounds instead of days.
    /// </summary>
    [Fact]
    public async Task Liste_Zeigt_Die_Prognose_Des_Juengsten_Probetags()
    {
        var s = await SetupAsync();
        Round(s, "2099-04-20", graded: 10, correct: 4);              // 40 % → 5
        Round(s, "2099-04-25", graded: 10, correct: 7);              // 70 % → 3
        Round(s, "2099-04-25", graded: 10, correct: 10, minute: 30); // second round of the day: practice
        Round(s, "2099-04-28", graded: 10, correct: 9);              // 90 % → 2

        foreach (var row in new[] { await RowAsync(s), await DetailAsync(s) })
        {
            Assert.Equal(2, Grade(row));
            Assert.Equal(3, row.GetProperty("probeDays").GetInt32());
        }
    }

    /// <summary>
    /// B-1752 decision 1, day rule: the first round of a day is its forecast; a better second one does not replace it. Red
    /// when the list takes the best or the last round of the latest day.
    /// </summary>
    [Fact]
    public async Task Liste_Nimmt_Die_Erste_Runde_Des_Tages()
    {
        var s = await SetupAsync();
        Round(s, "2099-04-28", graded: 10, correct: 5);              // 50 % → 4, first of the day
        Round(s, "2099-04-28", graded: 10, correct: 10, minute: 30); // 100 % → 1, practice

        var row = await RowAsync(s);
        Assert.Equal(4, Grade(row));
        Assert.Equal(1, row.GetProperty("probeDays").GetInt32());
    }

    /// <summary>
    /// B-1752 AK 2 + AK 3 / decision 3: no round, or only an open one, leaves the row without a mock-exam forecast. Red when
    /// an open round counts as a day.
    /// </summary>
    [Fact]
    public async Task Ohne_Abgegebene_Runde_Gibt_Es_Keine_Probe_Prognose()
    {
        var s = await SetupAsync();
        var none = await RowAsync(s);
        Assert.Null(Grade(none));
        Assert.Equal(0, none.GetProperty("probeDays").GetInt32());

        Round(s, "2099-04-28", graded: 0, correct: 0, completed: false);
        var open = await RowAsync(s);
        Assert.Null(Grade(open));
        Assert.Equal(0, open.GetProperty("probeDays").GetInt32());
    }

    /// <summary>
    /// B-1752: a round submitted without a single graded card measured nothing; the day's forecast is the next round - in
    /// the list as in the overview. Red when the list keeps the empty round as the day's first and drops the day.
    /// </summary>
    [Fact]
    public async Task Runde_Ohne_Gewertete_Karte_Macht_Platz_Fuer_Die_Naechste()
    {
        var s = await SetupAsync();
        Round(s, "2099-04-28", graded: 0, correct: 0);
        Round(s, "2099-04-28", graded: 10, correct: 7, minute: 30); // 70 % → 3

        var row = await RowAsync(s);
        Assert.Equal(3, Grade(row));
        Assert.Equal(1, row.GetProperty("probeDays").GetInt32());
        Assert.Equal(3, await OverviewGradeAsync(s));
    }

    /// <summary>
    /// B-1753 AK + decision 2: the test's own key re-grades a round already written - in the list and in the overview -
    /// a save without the field keeps it, and clearing it brings the default back. 75 % is a 3 by the default key
    /// (92/81/67/50/30) and a 4 by 95/90/80/70/60. Red when the key is not stored, not read when grading, or the PATCH
    /// drops it on an unrelated save.
    /// </summary>
    [Fact]
    public async Task Eigener_Schluessel_Rechnet_Auch_Geschriebene_Proben_Neu()
    {
        var s = await SetupAsync();
        Round(s, "2099-04-28", graded: 4, correct: 3);
        var before = await RowAsync(s);
        Assert.Equal(3, Grade(before));
        Assert.Equal(JsonValueKind.Null, before.GetProperty("gradeThresholds").ValueKind);
        Assert.Equal([92m, 81m, 67m, 50m, 30m], Bounds(before, "gradeThresholdsDefault"));

        Assert.Equal(HttpStatusCode.OK, (await KeyAsync(s, new { gradeThresholds = new[] { 95, 90, 80, 70, 60 } })).StatusCode);
        var row = await RowAsync(s);
        Assert.Equal(4, Grade(row));
        Assert.Equal([95m, 90m, 80m, 70m, 60m], Bounds(row, "gradeThresholds"));
        Assert.Equal(4, await OverviewGradeAsync(s));

        Assert.Equal(HttpStatusCode.OK, (await KeyAsync(s, new { title = "Vokabeltest Unit 2" })).StatusCode);
        Assert.Equal(4, Grade(await RowAsync(s)));

        Assert.Equal(HttpStatusCode.OK, (await KeyAsync(s, new { clearGradeThresholds = true })).StatusCode);
        var cleared = await RowAsync(s);
        Assert.Equal(3, Grade(cleared));
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("gradeThresholds").ValueKind);
    }

    /// <summary>B-1753 AK: a key that cannot grade is refused with 400 and leaves the stored one alone. Red per shape when
    /// the check lets it through.</summary>
    [Theory]
    [InlineData(new[] { 95, 90, 80, 70 })]          // four bounds
    [InlineData(new[] { 95, 90, 90, 70, 60 })]      // not strictly falling
    [InlineData(new[] { 60, 70, 80, 90, 95 })]      // rising
    [InlineData(new[] { 101, 90, 80, 70, 60 })]     // above 100
    [InlineData(new[] { 95, 90, 80, 70, 0 })]       // zero
    public async Task Ungueltiger_Schluessel_Wird_Abgelehnt(int[] bounds)
    {
        var s = await SetupAsync();
        var res = await KeyAsync(s, new { gradeThresholds = bounds });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("validation_error", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(JsonValueKind.Null, (await RowAsync(s)).GetProperty("gradeThresholds").ValueKind);
    }
}
