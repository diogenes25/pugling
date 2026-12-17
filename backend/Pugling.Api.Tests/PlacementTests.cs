using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-587: the one-off placement test of a vocabulary position. Words typed right cold start in box 3, count as introduced the day
/// before (so they cost no dose and need no learn card) and pay nothing; the test can be sat once, and a plan the child may not play
/// refuses it. Red if a hit stays unintroduced (rows 0), if the test pays coins (the ledger grows), if a miss is marked known
/// (rows 5), if the second start is allowed, or if <c>PlacedOn</c> is not stored (the second start passes).
/// </summary>
public class PlacementTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static string Url(int planId, int positionId) => $"/api/v1/student/study-plans/{planId}/positions/{positionId}/placement";

    [Fact]
    public async Task Sicher_Gewusste_Woerter_Starten_In_Einem_Hoeheren_Kasten_Und_Der_Test_Gilt_Einmal()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await TestApi.ChildAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, TestApi.AssignableVocab);
        var planId = await TestApi.CreateEmptyPlanAsync(father);
        var created = await father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions", new { exerciseId });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var positionId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // B-4300: the child's day view offers the test exactly while it can be sat. Red when the flag is always false (never
        // offered) or never cleared (offered after the 409).
        Assert.True(await OfferedAsync(child, positionId));

        Assert.Equal(HttpStatusCode.Forbidden, (await father.PostAsync($"{Url(planId, positionId)}/start", null)).StatusCode);
        var run = await (await child.PostAsync($"{Url(planId, positionId)}/start", null)).Content.ReadFromJsonAsync<JsonElement>();
        var cards = run.GetProperty("cards").EnumerateArray().ToList();
        Assert.Equal((0, 5, 0), (run.GetProperty("runId").GetInt32(), cards.Count, cards[0].GetProperty("coinsPerHit").GetInt32()));

        // The first three words are typed right, the other two wrong.
        // The card may ask in either direction: the answer is the other side of the pair.
        var back = TestApi.AssignableVocab.SelectMany(v => new[] { (v.Front, v.Back), (v.Back, v.Front) })
            .ToDictionary(v => v.Item1, v => v.Item2, StringComparer.OrdinalIgnoreCase);
        var answers = cards.Select((c, i) => new
        {
            itemIndex = c.GetProperty("itemIndex").GetInt32(),
            givenAnswer = i < 3 ? back[c.GetProperty("prompt").GetString()!] : "falsch",
        }).ToList();
        var coinsBefore = await ChildEntriesAsync();
        var res = await child.PostAsJsonAsync($"{Url(planId, positionId)}/check", new { answers });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var result = await res.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal((5, 3, 0), (result.GetProperty("total").GetInt32(), result.GetProperty("correct").GetInt32(),
            result.GetProperty("coinsAwarded").GetInt32()));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        var rows = db.PositionItemProgress.Where(p => p.PlanPositionId == positionId).ToList();
        Assert.Equal(3, rows.Count);
        Assert.All(rows, p => Assert.Equal((3, today.AddDays(-1), today.AddDays(-1), 1), (p.Box, p.IntroducedAt, p.ImprintedAt, p.ReviewCount)));
        Assert.Equal(today, db.PlanPositions.Single(p => p.Id == positionId).PlacedOn);
        Assert.Equal(coinsBefore, await ChildEntriesAsync());

        Assert.False(await OfferedAsync(child, positionId));

        // B-587 open point: the known words are really missing from the next round - only the two misses are left to learn.
        // Red when a hit is not marked introduced: the round would hold all five words.
        // Only a Leitner position hides words that are not due; a plain one plays the whole list every round.
        using (var leitner = factory.Services.CreateScope())
        {
            var ldb = leitner.ServiceProvider.GetRequiredService<PuglingDbContext>();
            ldb.PlanPositions.Single(p => p.Id == positionId).UseLeitner = true;
            await ldb.SaveChangesAsync();
        }
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var session = await child.GetFromJsonAsync<JsonElement>(
            $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions/{sessionId}");
        Assert.Equal(2, session.GetProperty("total").GetInt32());

        // B-4300 review: progress on ANY exercise of the position closes the offer, as the start endpoint reads it. Red when the flag
        // counts only the played exercise's progress: a row of another exercise would leave the offer on and start answers 409.
        var otherExerciseId = await TestApi.CreateVocabExerciseAsync(father, TestApi.AssignableVocab);
        using (var other = factory.Services.CreateScope())
        {
            var odb = other.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var pos = odb.PlanPositions.Single(p => p.Id == positionId);
            pos.PlacedOn = null;
            odb.PositionItemProgress.RemoveRange(odb.PositionItemProgress.Where(p => p.PlanPositionId == positionId));
            odb.PositionItemProgress.Add(new Pugling.Api.Models.PositionItemProgress
            {
                PlanPositionId = positionId, ExerciseId = otherExerciseId, ItemIndex = 0, IntroducedAt = today,
            });
            await odb.SaveChangesAsync();
        }
        Assert.False(await OfferedAsync(child, positionId));
        var startAfter = await child.PostAsync($"{Url(planId, positionId)}/start", null);
        Assert.Equal(HttpStatusCode.Conflict, startAfter.StatusCode);

        var again = await child.PostAsync($"{Url(planId, positionId)}/start", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("placement_unavailable", (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private static async Task<bool> OfferedAsync(HttpClient child, int positionId)
    {
        var today = await child.GetFromJsonAsync<JsonElement>("/api/v1/student/children/1/today");
        return today.GetProperty("positions").EnumerateArray().Single(p => p.GetProperty("positionId").GetInt32() == positionId)
            .GetProperty("placementOffered").GetBoolean();
    }

    private async Task<int> ChildEntriesAsync()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildPointsEntries.Count(e => e.ChildId == 1);
    }
}
