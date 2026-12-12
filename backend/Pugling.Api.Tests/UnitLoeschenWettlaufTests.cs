using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1710: deleting a series unit (or a whole series) cascades to its exercises and races the supervisor adding one of
/// them to a study plan. The delete checked the uses of every exercise of the scope and then removed it, outside the
/// write lock the position's create takes (B-1602): a position stored in between met the cascade at the foreign key
/// (<c>Restrict</c>) - a 500 on the delete. Whatever the interleaving, the two requests must answer like one after the
/// other. Known limit: the race is likely, not certain - red is proven by the mutant probe of B-1710, not by every run.
/// </summary>
public class UnitLoeschenWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded check-then-delete loses at least once on this machine.</summary>
    private const int Rounds = 20;

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    /// <summary>
    /// <c>POST position {exerciseId: E}</c> next to deleting the unit (or series) that holds E. Either the create wins (201,
    /// the delete answers <c>409 unit_content_in_use</c>) or the delete wins (204, the create answers
    /// <c>400 invalid_reference</c>).
    /// </summary>
    private async Task RaceAsync(Func<int, int, string> deleteRoute)
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var planId = await TestApi.CreateEmptyPlanAsync(father);
        for (var round = 0; round < Rounds; round++)
        {
            var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
            var e = await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/grammar", new
            {
                title = TestApi.UniqueName("Unit-Wettlauf"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new { instruction = "Setze ein.", tasks = new[] { new { prompt = "Je vais ___ cinéma.", answer = "au" } } },
            }));
            var create = father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions", new { exerciseId = e });
            var delete = father.DeleteAsync(deleteRoute(seriesId, unitId));
            var (created, deleted) = (await create, await delete);

            if (created.IsSuccessStatusCode)
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.Equal("unit_content_in_use", await CodeAsync(deleted));
            }
            else
            {
                Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
                Assert.True(created.StatusCode == HttpStatusCode.BadRequest, $"{created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
                Assert.Equal("invalid_reference", await CodeAsync(created));
            }
        }
    }

    /// <summary>Red: the unit's delete checks the uses of its exercises outside the write lock.</summary>
    [Fact]
    public async Task Unit_Loeschen_Neben_Position_Anlegen_Endet_Nie_Im_500() =>
        await RaceAsync((seriesId, unitId) => $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}");

    /// <summary>
    /// A series deleted under the write lock is gone after the 204, units included. Red: the delete does not commit its
    /// lock - the transaction rolls back on dispose and the series is still there.
    /// </summary>
    [Fact]
    public async Task Reihe_Ist_Nach_Dem_Loeschen_Weg()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, await TestApi.DefaultSubjectIdAsync(father));
        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"/api/v1/creator/textbook-series/{seriesId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await father.GetAsync($"/api/v1/creator/textbook-series/{seriesId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await father.GetAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}")).StatusCode);
    }

    /// <summary>Red: the series' delete checks the uses of its exercises outside the write lock.</summary>
    [Fact]
    public async Task Reihe_Loeschen_Neben_Position_Anlegen_Endet_Nie_Im_500() =>
        await RaceAsync((seriesId, _) => $"/api/v1/creator/textbook-series/{seriesId}");
    /// <summary>
    /// Two deletes of the same unit (or series) at once: one removes (204), the other finds it gone (404). Red: the delete
    /// removes the entity it loaded before the lock without looking again - the loser removes zero rows and answers 500.
    /// Known limit as above: likely, not certain.
    /// </summary>
    private async Task DoubleDeleteAsync(Func<int, int, string> deleteRoute)
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        for (var round = 0; round < Rounds; round++)
        {
            var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
            var route = deleteRoute(seriesId, unitId);
            var both = await Task.WhenAll(father.DeleteAsync(route), father.DeleteAsync(route));
            var codes = both.Select(r => r.StatusCode).Order().ToArray();
            Assert.True(codes.SequenceEqual([HttpStatusCode.NoContent, HttpStatusCode.NotFound]), string.Join(", ", codes));
        }
    }

    /// <summary>Red: the unit's delete does not look again under the lock.</summary>
    [Fact]
    public async Task Doppeltes_Loeschen_Derselben_Unit_Endet_Nie_Im_500() =>
        await DoubleDeleteAsync((seriesId, unitId) => $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}");

    /// <summary>Red: the series' delete does not look again under the lock.</summary>
    [Fact]
    public async Task Doppeltes_Loeschen_Derselben_Reihe_Endet_Nie_Im_500() =>
        await DoubleDeleteAsync((seriesId, _) => $"/api/v1/creator/textbook-series/{seriesId}");
}
