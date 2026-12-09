using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1542: the child's hint request stamps the card's progress row and creates it when the card has none yet. Two
/// requests at once on such a fresh card (a double tap that slips past the client's lock, a second tab) both found no
/// row and both added one; the unique (position, exercise, item) index let one through and the other ended as a 500.
/// </summary>
public class TippAbrufWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded read-then-add loses at least once on this machine.</summary>
    private const int Rounds = 10;

    private const string Tipp = "à + le wird zu au";

    /// <summary>
    /// One rule task with a hint on the free-text stage. A rule task has no introduction card, so nothing writes its
    /// progress row before the first answer - the hint request is the first writer. Returns the child and the round's route.
    /// </summary>
    private async Task<(HttpClient Child, string Base, int PositionId)> RoundAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/grammar", new
            {
                title = TestApi.UniqueName("Tipp-Wettlauf"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    instruction = "Setze ein.",
                    tasks = new[] { new { prompt = "Je vais ___ (à + le) cinéma.", answer = "au", ruleHint = Tipp } },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(factory);
        var start = await child.PostAsJsonAsync(TestApi.PracticeBase(planId, positionId), new { });
        Assert.True(start.IsSuccessStatusCode, await start.Content.ReadAsStringAsync());
        var sessionId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return (child, $"{TestApi.PracticeBase(planId, positionId)}/{sessionId}", positionId);
    }

    private int ProgressRows(int positionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.PositionItemProgress.AsNoTracking().Count(p => p.PlanPositionId == positionId && p.ItemIndex == 0);
    }

    /// <summary>
    /// Two hint requests at once on a card without a progress row both answer 200 with the hint, and one row is left.
    /// Red: the stamp saves without handling the lost insert - one request answers 500.
    /// </summary>
    [Fact]
    public async Task Doppelter_Tippabruf_Auf_Frischer_Karte_Endet_Nie_Im_500()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var (child, baseRoute, positionId) = await RoundAsync();
            // The race needs a fresh card: no row before the first request, or there is nothing to insert twice.
            Assert.Equal(0, ProgressRows(positionId));

            var answers = await Task.WhenAll(
                child.PostAsync($"{baseRoute}/cards/0/hint", null),
                child.PostAsync($"{baseRoute}/cards/0/hint", null));

            foreach (var a in answers)
            {
                Assert.True(a.StatusCode == HttpStatusCode.OK, $"{a.StatusCode}: {await a.Content.ReadAsStringAsync()}");
                Assert.Equal(Tipp, (await a.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hint").GetString());
            }
            Assert.Equal(1, ProgressRows(positionId));
        }
    }
}
