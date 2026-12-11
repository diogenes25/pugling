using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1601: the first answer to a card creates its progress row. Two first answers at once on such a fresh card (a double
/// tap that slips past the client's lock, a second tab) both found no row and both added one; the unique
/// (position, exercise, item) index let one through and the other ended as a 500.
/// Known limit: the race is likely, not certain - two requests that happen to run one after the other pass without the
/// fix too; red is proven by the mutant probe of B-1601, not by every run.
/// </summary>
public class AntwortWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded read-then-add loses at least once on this machine.</summary>
    private const int Rounds = 10;

    /// <summary>
    /// One rule task on the free-text stage. A rule task has no introduction card, so nothing writes its progress row
    /// before the first answer - the answer is the first writer. Returns the child, the round's route and the ids.
    /// </summary>
    private async Task<(HttpClient Child, string Base, int PositionId)> RoundAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Antwort"), pin = "4713" }));
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/grammar", new
            {
                title = TestApi.UniqueName("Antwort-Wettlauf"),
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    instruction = "Setze ein.",
                    tasks = new[] { new { prompt = "Je vais ___ (à + le) cinéma.", answer = "au" } },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var child = await TestApi.ChildAsync(factory, childId, "4713");
        var start = await child.PostAsJsonAsync(TestApi.PracticeBase(planId, positionId), new { });
        Assert.True(start.IsSuccessStatusCode, await start.Content.ReadAsStringAsync());
        var sessionId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return (child, $"{TestApi.PracticeBase(planId, positionId)}/{sessionId}", positionId);
    }

    private T WithDb<T>(Func<PuglingDbContext, T> body)
    {
        using var scope = factory.Services.CreateScope();
        return body(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private int ProgressRows(int positionId) => WithDb(db =>
        db.PositionItemProgress.AsNoTracking().Count(p => p.PlanPositionId == positionId && p.ItemIndex == 0));

    /// <summary>
    /// Two right first answers at once on a card without a progress row both answer 200, one row is left, and the card
    /// pays once - the loser is the day's second answer on the card and earns no second graded hit.
    /// Red: the answer saves without handling the lost insert - one request answers 500.
    /// </summary>
    [Fact]
    public async Task Doppelte_Erste_Antwort_Auf_Frischer_Karte_Endet_Nie_Im_500()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var (child, baseRoute, positionId) = await RoundAsync();
            // The race needs a fresh card: no row before the first answer, or there is nothing to insert twice.
            Assert.Equal(0, ProgressRows(positionId));

            var answers = await Task.WhenAll(
                child.PostAsJsonAsync($"{baseRoute}/review", new { itemIndex = 0, givenAnswer = "au" }),
                child.PostAsJsonAsync($"{baseRoute}/review", new { itemIndex = 0, givenAnswer = "au" }));

            var awarded = new List<int>();
            foreach (var a in answers)
            {
                Assert.True(a.StatusCode == HttpStatusCode.OK, $"{a.StatusCode}: {await a.Content.ReadAsStringAsync()}");
                awarded.Add((await a.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("awarded").GetInt32());
            }
            Assert.Equal(1, ProgressRows(positionId));
            // The loser is the second answer of the day on this card: it pays nothing, the winner pays once.
            Assert.Single(awarded, a => a > 0);
            Assert.Equal(1, WithDb(db => db.ReviewEvents.AsNoTracking().Count(r => r.WasCorrect
                && r.PracticeSession!.PlanPositionId == positionId)));
        }
    }

    /// <summary>
    /// The learn card's answer saves on a path of its own (B-598): two recalls at once of a never-seen word both answer 200
    /// and leave one row. Red: that save does not handle the lost insert - one request answers 500.
    /// </summary>
    [Fact]
    public async Task Doppelte_Lernkarten_Antwort_Auf_Frischer_Karte_Endet_Nie_Im_500()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var father = await TestApi.AdultAsync(factory);
            var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
                new { name = TestApi.UniqueName("Lernkarte"), pin = "4714" }));
            var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
            var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText,
                childId: childId, introduced: false);
            var child = await TestApi.ChildAsync(factory, childId, "4714");
            var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
            var baseRoute = $"{TestApi.PracticeBase(planId, positionId)}/{sessionId}";
            var card = (await child.GetFromJsonAsync<List<JsonElement>>($"{baseRoute}/cards"))!.Single(c => c.GetProperty("itemIndex").GetInt32() == 0);
            // The race is about the learn card's own save; a round that served another form would test the main path again.
            Assert.True(card.GetProperty("learnCard").GetBoolean(), card.ToString());
            Assert.Equal(0, ProgressRows(positionId));

            var answers = await Task.WhenAll(
                child.PostAsJsonAsync($"{baseRoute}/review", new { itemIndex = 0, givenAnswer = "hello" }),
                child.PostAsJsonAsync($"{baseRoute}/review", new { itemIndex = 0, givenAnswer = "hello" }));

            var awarded = new List<int>();
            foreach (var a in answers)
            {
                Assert.True(a.StatusCode == HttpStatusCode.OK, $"{a.StatusCode}: {await a.Content.ReadAsStringAsync()}");
                awarded.Add((await a.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("awarded").GetInt32());
            }
            Assert.Equal(1, ProgressRows(positionId));
            // The new-word bonus is paid at most once, however the two answers interleave.
            Assert.True(awarded.Count(a => a > 0) <= 1, string.Join(", ", awarded));
        }
    }
}
