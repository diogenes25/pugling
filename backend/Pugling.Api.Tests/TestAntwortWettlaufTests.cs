using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
    /// A loser of the insert only acknowledges the winner's cursor (see the next test), but a second answer that read the attempt
    /// before the winner's save and the row after it inserts nothing, answers the same question again and leaves the cursor
    /// at 1 - a copy for an already passed question leaves the cursor (B-1660, <c>DoppelteAntwortCursorTests</c>).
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
    /// <summary>
    /// A loser of the insert is retried only for the question it was sent for. The winner is played by an interceptor: right
    /// before the loser's save opens its transaction, the same answer runs as a real request and commits - the progress row
    /// and the cursor on 1. The loser then loses the insert and is worked out again. Red: a retry that grades the reloaded
    /// cursor (the loser answers cursor 2 and books "hallo" against the second question, which the child never saw).
    /// </summary>
    [Fact]
    public async Task Verlierer_Der_Ersten_Testantwort_Beantwortet_Nicht_Die_Naechste_Frage()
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
        var answer = $"{tests}/{attemptId}/answer";

        var winner = new AnsweringWinner(() => child.PostAsJsonAsync(answer, new { itemIndex = 0, givenAnswer = "hallo" }));
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(winner))));
        var loser = host.CreateClient();
        loser.DefaultRequestHeaders.Authorization = child.DefaultRequestHeaders.Authorization;

        var lost = await loser.PostAsJsonAsync(answer, new { itemIndex = 0, givenAnswer = "hallo" });
        Assert.NotNull(winner.Response);
        Assert.True(winner.Response!.IsSuccessStatusCode, await winner.Response.Content.ReadAsStringAsync());
        Assert.True(lost.StatusCode == HttpStatusCode.OK, await lost.Content.ReadAsStringAsync());
        Assert.Equal(1, (await lost.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("cursor").GetInt32());

        using var scope = factory.Services.CreateScope();
        var attempt = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TestAttempts.AsNoTracking()
            .Include(a => a.Results).Single(a => a.Id == attemptId);
        Assert.Equal(1, attempt.Cursor);
        Assert.Null(attempt.Results.Single(r => r.ItemIndex == attempt.Order[1]).GivenAnswer);
    }

    // Runs the winning request once, right before the loser's insert of the progress row opens its transaction - no transaction holds the
    // database then, so the winner commits on its own connection and the loser's insert of the same row fails after it.
    private sealed class AnsweringWinner(Func<Task<HttpResponseMessage>> win) : DbTransactionInterceptor
    {
        public HttpResponseMessage? Response { get; private set; }

        public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection,
            TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default)
        {
            // Only the save that adds the cold word's progress row - an earlier transaction in the request would let the
            // winner run before the loser read the attempt, and the loser would simply answer second.
            if (Response is null && eventData.Context is { } db && db.ChangeTracker.Entries<PositionItemProgress>()
                    .Any(e => e.State == EntityState.Added))
                Response = await win();
            return result;
        }
    }
}
