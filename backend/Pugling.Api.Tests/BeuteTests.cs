using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1154: the loot of a round. Every credit a practice round or a test attempt books carries the round, the loot is the
/// sum of exactly those rows, a second close books nothing and reports the same loot, and a round without coins still
/// names the way to the chest.
/// </summary>
public class BeuteTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private async Task<(HttpClient Father, HttpClient Child, int ChildId)> FreshChildAsync(string pin)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Beute-Kind"), pin }));
        return (father, await TestApi.ChildAsync(factory, childId, pin), childId);
    }

    private List<ChildPointsEntry> Credits(int childId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.ChildPointsEntries.AsNoTracking().Where(e => e.ChildId == childId && e.Amount > 0).ToList();
    }

    private static async Task<JsonElement> EndAsync(HttpClient child, int planId, int positionId, int sessionId)
    {
        var res = await child.PostAsJsonAsync($"{TestApi.PracticeBase(planId, positionId)}/{sessionId}/end", new { });
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static int Line(JsonElement loot, string kind) =>
        loot.GetProperty("lines").EnumerateArray()
            .Where(l => l.GetProperty("kind").GetString() == kind)
            .Select(l => l.GetProperty("amount").GetInt32())
            .SingleOrDefault();

    /// <summary>
    /// AK 1 and AK 3 (practice): a round played through on a display day meets the daily goal at <c>end</c> - goal reward,
    /// the minutes mission and the chest land under the round, and the loot is the sum of its rows. Red when the stamp
    /// is missing (rows without a round, loot 0), when <c>end</c> does not report the loot, when the chest is detected
    /// after the fact only, or when the second close books or reports differently.
    /// </summary>
    [Fact]
    public async Task Uebungsrunde_Bringt_Zielbonus_Mission_Und_Truhe_Und_Zweites_Ende_Bucht_Nichts()
    {
        var (father, child, childId) = await FreshChildAsync("8411");
        (await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/missions", new
        {
            title = "Beute: 1 Minute",
            metric = "MinutesPracticed",
            target = 1,
            period = "Daily",
            rewardPoints = 7,
        })).EnsureSuccessStatusCode();
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        (await TestApi.PositionReviewAsync(child, planId, positionId, sid, 0, wasKnown: true)).EnsureSuccessStatusCode();
        (await TestApi.PositionReviewAsync(child, planId, positionId, sid, 1, wasKnown: true)).EnsureSuccessStatusCode();
        TestApi.BackdateSession(factory, sid, 600);
        (await child.PostAsJsonAsync($"{TestApi.PracticeBase(planId, positionId)}/{sid}/heartbeat",
            new { seconds = 120, active = true })).EnsureSuccessStatusCode();

        var first = await EndAsync(child, planId, positionId, sid);
        var loot = first.GetProperty("loot");

        var credits = Credits(childId);
        Assert.NotEmpty(credits);
        Assert.All(credits, c => Assert.Equal(sid, c.PracticeSessionId));
        Assert.Equal(20, Line(loot, "Goal"));
        Assert.Equal(7, Line(loot, "Mission"));
        Assert.Equal(credits.Where(c => PointKindCurrency.Of(c.Kind) == Currency.Coins).Sum(c => c.Amount),
            loot.GetProperty("coins").GetInt32());
        Assert.Equal(credits.Where(c => PointKindCurrency.Of(c.Kind) == Currency.Gems).Sum(c => c.Amount),
            loot.GetProperty("gems").GetInt32());
        JsonAssert.True(loot, "chestEarned");
        Assert.Equal(0, loot.GetProperty("goalsToChest").GetInt32());
        Assert.Equal(0, loot.GetProperty("streakBefore").GetInt32());
        Assert.Equal(1, loot.GetProperty("streakAfter").GetInt32());
        // B-1032: the loot carries the day's earned-coin sum - the figure of the start page. Red if the field stays 0 (the child's
        // day has booked coins by now) or is computed from the round alone.
        var coinsToday = (await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today")).GetProperty("coinsToday").GetInt32();
        Assert.True(coinsToday > 0);
        Assert.Equal(coinsToday, loot.GetProperty("coinsToday").GetInt32());

        // AK 1, second call: the cleanup's close after the loot screen's own - nothing booked, the same loot, the same end.
        var second = await EndAsync(child, planId, positionId, sid);
        Assert.Equal(credits.Count, Credits(childId).Count);
        Assert.Equal(loot.GetRawText(), second.GetProperty("loot").GetRawText());
        // The same instant; a re-read row leaves SQLite without its UTC marker, so the trailing "Z" is not compared.
        Assert.Equal(first.GetProperty("endedAt").GetString()!.TrimEnd('Z'), second.GetProperty("endedAt").GetString()!.TrimEnd('Z'));
    }

    /// <summary>
    /// AK 3 (review): the base points a typed answer books land under the round at the answer, before any close. Red when
    /// the review does not announce the round (the credit would stay without one).
    /// </summary>
    [Fact]
    public async Task Gutschrift_Einer_Antwort_Traegt_Die_Runde()
    {
        var (father, child, childId) = await FreshChildAsync("8416");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father); // hello→hallo, goodbye→tschüss
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var res = await TestApi.PositionReviewAsync(child, planId, positionId, sid, 0, givenAnswer: "hello");
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());

        var credits = Credits(childId);
        Assert.Contains(credits, c => c.Kind == PointKind.Base);
        Assert.All(credits, c => Assert.Equal(sid, c.PracticeSessionId));
    }

    /// <summary>
    /// AK 2 and AK 3 (test): the submit reports the attempt's loot - the goal reward, the chest it earned and the streak it
    /// completed - from rows stamped with the attempt. Red when the submit's answer carries no loot or the rows no attempt.
    /// </summary>
    [Fact]
    public async Task Testabgabe_Liefert_Die_Beute_Des_Versuchs()
    {
        var (father, child, childId) = await FreshChildAsync("8412");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father); // hello→hallo, goodbye→tschüss
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        var answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } };
        var res = await child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new { answers });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var loot = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("loot");

        var credits = Credits(childId);
        Assert.NotEmpty(credits);
        Assert.All(credits, c => Assert.Equal(attemptId, c.TestAttemptId));
        Assert.All(credits, c => Assert.Null(c.PracticeSessionId));
        Assert.Equal(20, Line(loot, "Goal"));
        Assert.Equal(credits.Where(c => PointKindCurrency.Of(c.Kind) == Currency.Coins).Sum(c => c.Amount),
            loot.GetProperty("coins").GetInt32());
        JsonAssert.True(loot, "chestEarned");
        Assert.Equal(0, loot.GetProperty("streakBefore").GetInt32());
        Assert.Equal(1, loot.GetProperty("streakAfter").GetInt32());
    }

    /// <summary>
    /// AK 1 (chest, second round of the day): the chest belongs to the round that earned it. A later round on the same day
    /// reports no chest, although the day's box exists. Red when "earned" is read as "a box exists for the day".
    /// </summary>
    [Fact]
    public async Task Zweite_Runde_Des_Tages_Meldet_Keine_Truhe()
    {
        var (father, child, childId) = await FreshChildAsync("8417");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var first = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        (await TestApi.PositionReviewAsync(child, planId, positionId, first, 0, wasKnown: true)).EnsureSuccessStatusCode();
        (await TestApi.PositionReviewAsync(child, planId, positionId, first, 1, wasKnown: true)).EnsureSuccessStatusCode();
        JsonAssert.True((await EndAsync(child, planId, positionId, first)).GetProperty("loot"), "chestEarned");

        var second = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var loot = (await EndAsync(child, planId, positionId, second)).GetProperty("loot");

        JsonAssert.False(loot, "chestEarned");
        Assert.Equal(0, loot.GetProperty("goalsToChest").GetInt32());
    }

    /// <summary>
    /// AK 3 (streak, later close): the streak is read again at every close, so a round closed while the day was open and
    /// closed again after another round completed it shows the completed day. Red when the streak is frozen at the first close.
    /// </summary>
    [Fact]
    public async Task Spaeteres_Schliessen_Liest_Die_Serie_Neu()
    {
        var (father, child, childId) = await FreshChildAsync("8418");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var early = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        Assert.Equal(0, (await EndAsync(child, planId, positionId, early)).GetProperty("loot").GetProperty("streakAfter").GetInt32());

        var full = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        (await TestApi.PositionReviewAsync(child, planId, positionId, full, 0, wasKnown: true)).EnsureSuccessStatusCode();
        (await TestApi.PositionReviewAsync(child, planId, positionId, full, 1, wasKnown: true)).EnsureSuccessStatusCode();
        await EndAsync(child, planId, positionId, full);

        Assert.Equal(1, (await EndAsync(child, planId, positionId, early)).GetProperty("loot").GetProperty("streakAfter").GetInt32());
    }

    /// <summary>
    /// AK 4 (server side of "never empty"): a round that earned nothing names how many reward goals are still missing before
    /// the chest, and an open day leaves the streak "after" at 0. Red when the gap is not read (0) or the chest is claimed.
    /// </summary>
    [Fact]
    public async Task Runde_Ohne_Muenzen_Nennt_Die_Ziele_Bis_Zur_Truhe()
    {
        var (father, child, childId) = await FreshChildAsync("8413");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            introduced: false);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var loot = (await EndAsync(child, planId, positionId, sid)).GetProperty("loot");

        Assert.Equal(0, loot.GetProperty("coins").GetInt32());
        Assert.Equal(0, loot.GetProperty("gems").GetInt32());
        Assert.Empty(loot.GetProperty("lines").EnumerateArray());
        JsonAssert.False(loot, "chestEarned");
        Assert.Equal(1, loot.GetProperty("goalsToChest").GetInt32());
        Assert.Equal(0, loot.GetProperty("streakAfter").GetInt32());
    }

    /// <summary>
    /// The stamp's own rules (decision 6 and the scope): a deduction, another child's credit and a row that already names
    /// a round stay as they are; only the announced child's new credit gets the round. Each assert is red on dropping its
    /// condition in <see cref="LedgerRunStamp"/>.
    /// </summary>
    [Fact]
    public async Task Stempel_Trifft_Nur_Gutschriften_Des_Angemeldeten_Kindes()
    {
        var (father, child, childId) = await FreshChildAsync("8414");
        var (_, _, otherChildId) = await FreshChildAsync("8415");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var otherSid = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        int credit, penalty, foreign, preset;
        using (var scope = factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<LedgerRunScope>().Practice(sid, childId);
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var rows = new[]
            {
                new ChildPointsEntry { ChildId = childId, Amount = 5, Kind = PointKind.Base, Reason = "Gutschrift" },
                new ChildPointsEntry { ChildId = childId, Amount = -5, Kind = PointKind.GoalPenalty, Reason = "Malus" },
                new ChildPointsEntry { ChildId = otherChildId, Amount = 5, Kind = PointKind.Base, Reason = "Fremd" },
                new ChildPointsEntry { ChildId = childId, Amount = 5, Kind = PointKind.Base, Reason = "Vorbelegt", PracticeSessionId = otherSid },
            };
            db.ChildPointsEntries.AddRange(rows);
            await db.SaveChangesAsync();
            (credit, penalty, foreign, preset) = (rows[0].Id, rows[1].Id, rows[2].Id, rows[3].Id);
        }

        using var check = factory.Services.CreateScope();
        var read = check.ServiceProvider.GetRequiredService<PuglingDbContext>();
        int? RoundOf(int id) => read.ChildPointsEntries.AsNoTracking().Single(e => e.Id == id).PracticeSessionId;
        Assert.Equal(sid, RoundOf(credit));
        Assert.Null(RoundOf(penalty));
        Assert.Null(RoundOf(foreign));
        Assert.Equal(otherSid, RoundOf(preset));
    }

    /// <summary>
    /// Decision 6 (no deductions in the loot): a negative row that names the round - a later correction - stays out of the
    /// sums and lines. Red when the loot sums every row of the round instead of its credits.
    /// </summary>
    [Fact]
    public async Task Beute_Zaehlt_Keine_Abzuege_Auch_Wenn_Sie_Die_Runde_Tragen()
    {
        var (father, child, childId) = await FreshChildAsync("8419");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        (await TestApi.PositionReviewAsync(child, planId, positionId, sid, 0, wasKnown: true)).EnsureSuccessStatusCode();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Amount = -9,
                Kind = PointKind.GoalPenalty,
                Reason = "Korrektur",
                PracticeSessionId = sid,
            });
            await db.SaveChangesAsync();
        }

        var loot = (await EndAsync(child, planId, positionId, sid)).GetProperty("loot");

        Assert.DoesNotContain(loot.GetProperty("lines").EnumerateArray(), l => l.GetProperty("amount").GetInt32() < 0);
        Assert.Equal(Credits(childId).Where(c => PointKindCurrency.Of(c.Kind) == Currency.Coins).Sum(c => c.Amount),
            loot.GetProperty("coins").GetInt32());
    }
}
