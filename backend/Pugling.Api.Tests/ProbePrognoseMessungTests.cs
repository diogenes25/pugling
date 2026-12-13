using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1752: what the mock-exam forecast costs the supervisor's class-test list. The forecasts of every row come from one
/// query on the mock exam rounds, so a list of eight tests with mock exams reads them as often as a list of one. Measured
/// on this host. Only the rounds are counted: the preparation summary of the same list reads each row's bundle on its own
/// (two commands per row, measured 2026-12-13), which is older than the forecast and filed apart (B-1792).
/// </summary>
public class ProbePrognoseMessungTests(CommandCountingWebAppFactory factory, ITestOutputHelper output)
    : IClassFixture<CommandCountingWebAppFactory>
{
    // A fresh child with `count` planned class tests, each with one graded mock exam round.
    private async Task<(HttpClient Father, string Url)> SetupAsync(int count)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Prognose-Liste"), pin = "7" + Random.Shared.Next(100, 999) }));
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var res = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
                new { childId, title = $"Test {i}", scheduledDate = "2099-05-01" });
            res.EnsureSuccessStatusCode();
            ids.Add((await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32());
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            foreach (var id in ids)
                db.ProbeRuns.Add(new ProbeRun
                {
                    KlassenarbeitId = id,
                    Day = new DateOnly(2099, 4, 28),
                    StartedAt = new DateTime(2099, 4, 28, 15, 0, 0, DateTimeKind.Utc),
                    CompletedAt = new DateTime(2099, 4, 28, 16, 0, 0, DateTimeKind.Utc),
                    GradedCount = 10,
                    CorrectCount = 9,
                });
            db.SaveChanges();
        }
        return (father, $"/api/v1/supervisor/class-tests?childId={childId}");
    }

    private async Task<int> CountAsync(HttpClient father, string url, int rows)
    {
        // A first call settles any lazy work; the second is the steady page load.
        (await father.GetAsync(url)).EnsureSuccessStatusCode();
        factory.Counter.Reset();
        factory.Counter.Enabled = true;
        try
        {
            var list = await father.GetFromJsonAsync<JsonElement>(url);
            Assert.Equal(rows, list.GetArrayLength());
            Assert.All(list.EnumerateArray(), r => Assert.Equal(2, r.GetProperty("probeForecastGrade").GetInt32()));
        }
        finally
        {
            factory.Counter.Enabled = false;
        }
        return factory.Counter.Commands.Count(c => c.Contains("FROM \"ProbeRuns\"", StringComparison.Ordinal));
    }

    /// <summary>Red when the list asks the mock exams once per row instead of once per page.</summary>
    [Fact]
    public async Task Probe_Prognose_Waechst_Nicht_Mit_Der_Liste()
    {
        var one = await SetupAsync(1);
        var eight = await SetupAsync(8);

        var a = await CountAsync(one.Father, one.Url, 1);
        var b = await CountAsync(eight.Father, eight.Url, 8);
        output.WriteLine($"one test: {a} round queries, eight tests: {b} round queries");
        Assert.Equal(1, a);
        Assert.Equal(1, b);
    }
}
