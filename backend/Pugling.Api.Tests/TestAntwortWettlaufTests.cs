using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1691: in the position test the child's first answer to a cold word introduces it - and the introduction creates the
/// word's progress row. Two answers at once (a double tap past the client's lock, a second tab) both stood on the same
/// question, both found no row and both added one; the unique (position, exercise, item) index let one through and the
/// other ended as a 500. Known limit: the race is likely, not certain - red is proven by the mutant probe of B-1691, not
/// by every run.
/// </summary>
public class TestAntwortWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded read-then-add loses at least once on this machine.</summary>
    private const int Rounds = 10;

    private int ProgressRows(int positionId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PositionItemProgress.AsNoTracking()
            .Count(p => p.PlanPositionId == positionId);
    }

    /// <summary>
    /// Two answers at once on the first question of a test over two never-seen words both answer 200. Red: the answer
    /// saves without handling the lost insert - one request answers 500. Deliberately not asserted: where the cursor ends.
    /// A loser of the insert is worked out again after the winner (cursor 2), but a second answer that read the attempt
    /// before the winner's save and the row after it inserts nothing, answers the same question again and leaves the cursor
    /// at 1 - whether a duplicate answer may move the cursor at all is the open question of B-1660.
    /// </summary>
    [Fact]
    public async Task Doppelte_Erste_Testantwort_Auf_Kaltem_Wort_Endet_Nie_Im_500()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var father = await TestApi.AdultAsync(factory);
            var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
                new { name = TestApi.UniqueName("Testantwort"), pin = "4715" }));
            var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
            var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText,
                childId: childId, introduced: false);
            var child = await TestApi.ChildAsync(factory, childId, "4715");
            var tests = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
            var start = await child.PostAsJsonAsync(tests, new { });
            Assert.True(start.StatusCode == HttpStatusCode.Created, await start.Content.ReadAsStringAsync());
            var attemptId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("attemptId").GetInt32();
            // The race needs cold words: no row before the first answer, or there is nothing to insert twice.
            Assert.Equal(0, ProgressRows(positionId));

            var answers = await Task.WhenAll(
                child.PostAsJsonAsync($"{tests}/{attemptId}/answer", new { itemIndex = 0, givenAnswer = "hallo" }),
                child.PostAsJsonAsync($"{tests}/{attemptId}/answer", new { itemIndex = 0, givenAnswer = "hallo" }));

            foreach (var a in answers)
                Assert.True(a.StatusCode == HttpStatusCode.OK, $"{a.StatusCode}: {await a.Content.ReadAsStringAsync()}");
        }
    }
}
