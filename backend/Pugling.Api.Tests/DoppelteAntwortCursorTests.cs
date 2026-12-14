using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1660: an answer to a card the round has already passed (sent twice, a second tab) leaves the server cursor where it is.
/// Before, every answer moved the cursor on, so the repeat skipped the next card of the round.
/// </summary>
public class DoppelteAntwortCursorTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private async Task<(HttpClient Child, string Route, int SessionId)> RoundAsync(bool introduced)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Doppel"), pin = "4719" }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ("one", "eins"), ("two", "zwei"), ("three", "drei"));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            introduced: introduced);
        var child = await TestApi.ChildAsync(factory, childId, "4719");
        var start = await child.PostAsJsonAsync(TestApi.PracticeBase(planId, positionId), new { });
        Assert.True(start.IsSuccessStatusCode, await start.Content.ReadAsStringAsync());
        var sessionId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return (child, $"{TestApi.PracticeBase(planId, positionId)}/{sessionId}", sessionId);
    }

    private (int Cursor, int First) Session(int sessionId)
    {
        using var scope = factory.Services.CreateScope();
        var s = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PracticeSessions.AsNoTracking().Single(x => x.Id == sessionId);
        return (s.Cursor, s.Order[0]);
    }

    /// <summary>
    /// The same answer twice for the card at the cursor: the second one is for a card behind the cursor and leaves it on 1.
    /// Red when the cursor moves on for every answer (it would stand on 2 and the round would never show the second card),
    /// for a known card (the main path) and for a learn card (its own path).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Doppelte_Antwort_Rueckt_Den_Cursor_Nur_Einmal_Vor(bool introduced)
    {
        var (child, route, sessionId) = await RoundAsync(introduced);
        var first = Session(sessionId).First;

        for (var i = 0; i < 2; i++)
        {
            var res = await child.PostAsJsonAsync($"{route}/review", new { itemIndex = first, givenAnswer = "falsch" });
            Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        }

        Assert.Equal(1, Session(sessionId).Cursor);
    }

    /// <summary>
    /// The exam answers the question under the cursor, and a copy of an answer already given must not answer the next one:
    /// the same answer sent twice leaves the cursor on 1 and the second question open. Red when the copy is graded against the
    /// next question (cursor 2, the second question answered with a text the child never gave it).
    /// </summary>
    [Fact]
    public async Task Doppelte_Testantwort_Beantwortet_Nicht_Die_Naechste_Frage()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("DoppelTest"), pin = "4721" }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ("one", "eins"), ("two", "zwei"), ("three", "drei"));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var child = await TestApi.ChildAsync(factory, childId, "4721");
        var tests = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var start = await child.PostAsJsonAsync(tests, new { });
        Assert.True(start.StatusCode == System.Net.HttpStatusCode.Created, await start.Content.ReadAsStringAsync());
        var attemptId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("attemptId").GetInt32();
        int[] order;
        using (var scope = factory.Services.CreateScope())
            order = [.. scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TestAttempts.AsNoTracking().Single(a => a.Id == attemptId).Order];

        for (var i = 0; i < 2; i++)
        {
            var res = await child.PostAsJsonAsync($"{tests}/{attemptId}/answer", new { itemIndex = order[0], givenAnswer = "falsch" });
            Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        }

        using var read = factory.Services.CreateScope();
        var attempt = read.ServiceProvider.GetRequiredService<PuglingDbContext>().TestAttempts.AsNoTracking()
            .Include(a => a.Results).Single(a => a.Id == attemptId);
        Assert.Equal(1, attempt.Cursor);
        Assert.Null(attempt.Results.Single(r => r.ItemIndex == order[1]).GivenAnswer);
    }
}
