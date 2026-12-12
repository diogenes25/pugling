using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1754: what the mock-exam check costs the child's class-test card. The readiness is read on every load of the start
/// page; whether a mock exam would find a card to ask is the exam's own candidate search, stopped at the first card -
/// so a bundle of ten vocabulary exercises costs the same number of database commands as a bundle of one. Measured on
/// this host.
/// </summary>
public class ProbeBereitschaftMessungTests(CommandCountingWebAppFactory factory, ITestOutputHelper output)
    : IClassFixture<CommandCountingWebAppFactory>
{
    // A fresh child with one planned class test whose bundle holds `count` vocabulary exercises.
    private async Task<(HttpClient Child, string Url)> SetupAsync(int count)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Bereitschaft-Kind"), pin }));
        var res = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
            new { childId, title = "Vokabeltest", scheduledDate = "2099-05-01" });
        res.EnsureSuccessStatusCode();
        var classTestId = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        var exerciseIds = new List<int>();
        for (var i = 0; i < count; i++) exerciseIds.Add(await TestApi.CreateVocabExerciseAsync(father));
        (await father.PostAsJsonAsync($"/api/v1/supervisor/class-tests/{classTestId}/exercises", new { exerciseIds }))
            .EnsureSuccessStatusCode();
        return (await TestApi.ChildAsync(factory, childId, pin),
            $"/api/v1/student/children/{childId}/class-tests/{classTestId}/readiness");
    }

    private async Task<int> CountAsync(HttpClient child, string url)
    {
        // A first call settles any lazy work; the second is the steady page load.
        (await child.GetAsync(url)).EnsureSuccessStatusCode();
        factory.Counter.Reset();
        factory.Counter.Enabled = true;
        try
        {
            var readiness = await child.GetFromJsonAsync<JsonElement>(url);
            Assert.True(readiness.GetProperty("hasCheckableCards").GetBoolean());
        }
        finally
        {
            factory.Counter.Enabled = false;
        }
        return factory.Counter.Commands.Count;
    }

    /// <summary>AK 4: red when the check resolves every bundle exercise instead of stopping at the first card.</summary>
    [Fact]
    public async Task Probe_Pruefung_Waechst_Nicht_Mit_Dem_Buendel()
    {
        var one = await SetupAsync(1);
        var ten = await SetupAsync(10);

        var a = await CountAsync(one.Child, one.Url);
        var b = await CountAsync(ten.Child, ten.Url);
        output.WriteLine($"Bereitschaft: 1 Übung {a} Befehle, 10 Übungen {b} Befehle");

        Assert.True(a > 0, "the counter must see the readiness reads at all");
        Assert.Equal(a, b);
    }
}
