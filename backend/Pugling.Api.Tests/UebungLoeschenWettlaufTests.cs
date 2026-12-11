using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1602: deleting an exercise races the supervisor adding it to a study plan. The delete counts the uses and then
/// removes; the create checks that the exercise exists and then inserts. Interleaved, either the delete met the stored
/// position at the foreign key (<c>Restrict</c>) or the create met the vanished exercise there - a 500 either way.
/// Whatever the interleaving, the two requests must answer like one after the other. Known limit: the race is likely,
/// not certain - red is proven by the mutant probe of B-1602, not by every run.
/// </summary>
public class UebungLoeschenWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded check-then-write loses at least once on this machine.</summary>
    private const int Rounds = 20;

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    /// <summary>
    /// <c>POST position {exerciseId: E}</c> next to <c>DELETE E</c>. Either the create wins (201, the delete answers
    /// <c>409 exercise_in_use</c> and E is still there) or the delete wins (204, the create answers
    /// <c>400 invalid_reference</c>). Red: the two checks run outside one write lock - one round answers 500.
    /// </summary>
    [Fact]
    public async Task Uebung_Loeschen_Neben_Position_Anlegen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, await TestApi.DefaultSubjectIdAsync(father));
        var grammar = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/grammar";
        var planId = await TestApi.CreateEmptyPlanAsync(father);
        for (var round = 0; round < Rounds; round++)
        {
            var e = await TestApi.IdAsync(await father.PostAsJsonAsync(grammar, new
            {
                title = TestApi.UniqueName("Loeschen-Wettlauf"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new { instruction = "Setze ein.", tasks = new[] { new { prompt = "Je vais ___ cinéma.", answer = "au" } } },
            }));
            var create = father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions", new { exerciseId = e });
            var delete = father.DeleteAsync($"{grammar}/{e}");
            var (created, deleted) = (await create, await delete);

            if (created.IsSuccessStatusCode)
            {
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
                Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.Equal("exercise_in_use", await CodeAsync(deleted));
                Assert.Equal(HttpStatusCode.OK, (await father.GetAsync($"{grammar}/{e}")).StatusCode);
            }
            else
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.True(created.StatusCode == HttpStatusCode.BadRequest, $"{created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
                Assert.Equal("invalid_reference", await CodeAsync(created));
            }
        }
    }

    /// <summary>
    /// Two <c>DELETE E</c> at once: one removes (204), the other finds E gone (404). Red: the delete removes the entity it
    /// loaded before the lock without looking again - the loser removes zero rows and answers 500.
    /// </summary>
    [Fact]
    public async Task Doppeltes_Loeschen_Derselben_Uebung_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, await TestApi.DefaultSubjectIdAsync(father));
        var grammar = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/grammar";
        for (var round = 0; round < Rounds; round++)
        {
            var e = await TestApi.IdAsync(await father.PostAsJsonAsync(grammar, new
            {
                title = TestApi.UniqueName("Doppelt-Loeschen"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new { instruction = "Setze ein.", tasks = new[] { new { prompt = "Je vais ___ cinéma.", answer = "au" } } },
            }));
            var answers = await Task.WhenAll(father.DeleteAsync($"{grammar}/{e}"), father.DeleteAsync($"{grammar}/{e}"));
            var codes = answers.Select(a => a.StatusCode).OrderBy(c => c).ToList();
            Assert.True(codes.SequenceEqual([HttpStatusCode.NoContent, HttpStatusCode.NotFound]), string.Join(", ", codes));
        }
    }
}
