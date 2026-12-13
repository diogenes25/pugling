using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1156: the learn level. XP come from graded correct answers (1), met goals (10) and passed tests (25); the level
/// follows a triangular curve in steps of 100. Derived on read: reading books nothing. Every case uses a fresh child, so
/// its XP come from the test alone.
/// </summary>
public class LernLevelTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Mine = "/api/v1/student/me/level";
    private static string OfChild(int childId) => $"/api/v1/supervisor/children/{childId}/level";

    private sealed record Kind(int ChildId, HttpClient Child, HttpClient Father, int PlanId, int PositionId);

    /// <summary>A new child of the seeded father with one introduced self-assessed vocabulary position (combo off).</summary>
    private async Task<Kind> NewChildAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Levelkind"), pin }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, await TestApi.CreateVocabExerciseAsync(father),
            (int)TestStage.SelfAssess, childId: childId, comboThreshold: 0);
        return new Kind(childId, await TestApi.ChildAsync(factory, childId, pin), father, planId, positionId);
    }

    private static async Task<JsonElement> LevelAsync(HttpClient client, string url)
    {
        var res = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static int Int(JsonElement e, string name) => e.GetProperty(name).GetInt32();

    /// <summary>Seeds met goals (distinct days, so the unique index per period holds) and finished test attempts.</summary>
    private void Seed(Kind kind, int goals = 0, int passed = 0, int failed = 0, int passedAfterCorrection = 0,
        int failedAfterCorrection = 0, int firstGoalDaysAgo = 1)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        var at = DateTime.UtcNow;
        for (var i = 0; i < goals; i++)
        {
            var day = today.AddDays(-firstGoalDaysAgo - i);
            db.PositionGoalRewards.Add(new PositionGoalReward
            {
                PlanPositionId = kind.PositionId,
                Cadence = GoalCadence.Daily,
                PeriodStart = day,
                Day = day,
                Points = 20,
            });
        }
        void Attempts(int count, bool passedFlag, bool? afterCorrection)
        {
            for (var i = 0; i < count; i++)
                db.TestAttempts.Add(new TestAttempt
                {
                    StudyPlanId = kind.PlanId,
                    PlanPositionId = kind.PositionId,
                    Day = today,
                    StageValue = (int)TestStage.FreeText,
                    Graded = true,
                    StartedAt = at,
                    CompletedAt = at,
                    TotalItems = 2,
                    CorrectItems = passedFlag ? 2 : 0,
                    ScorePercent = passedFlag ? 100 : 0,
                    Passed = passedFlag,
                    PassedAfterCorrection = afterCorrection,
                });
        }
        Attempts(passed, true, null);
        Attempts(failed, false, null);
        Attempts(passedAfterCorrection, false, true);
        Attempts(failedAfterCorrection, true, false);
        db.SaveChanges();
    }

    private int LedgerRows(int childId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildPointsEntries.Count(e => e.ChildId == childId);
    }

    /// <summary>
    /// AK 2, curve: the edges 99/100/299/300 and the spans. Red when a level starts one step off (99 → level 2 or 300 →
    /// level 2), when the curve is linear (600 → level 7, not 4) or when the span inside a level is wrong.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 0, 100)]
    [InlineData(99, 1, 99, 100)]
    [InlineData(100, 2, 0, 200)]
    [InlineData(299, 2, 199, 200)]
    [InlineData(300, 3, 0, 300)]
    [InlineData(599, 3, 299, 300)]
    [InlineData(600, 4, 0, 400)]
    public void Kurve_Hat_Ihre_Grenzen_Bei_100_300_600(int xp, int level, int into, int span) =>
        Assert.Equal((level, into, span), LearnLevel.Of(xp));

    /// <summary>AK 2, weights: 1 per correct answer, 10 per goal, 25 per test. Red when a weight is swapped or off.</summary>
    [Fact]
    public void Gewichte_Sind_Eins_Zehn_Fuenfundzwanzig()
    {
        Assert.Equal(1, LearnLevel.XpOf(1, 0, 0));
        Assert.Equal(10, LearnLevel.XpOf(0, 1, 0));
        Assert.Equal(25, LearnLevel.XpOf(0, 0, 1));
        Assert.Equal(3 + 20 + 75, LearnLevel.XpOf(3, 2, 3));
    }

    /// <summary>AK 1: a child that has not learned yet stands at level 1 with 0 of 100.</summary>
    [Fact]
    public async Task Neues_Kind_Steht_Auf_Level_Eins()
    {
        var kind = await NewChildAsync();

        var level = await LevelAsync(kind.Child, Mine);

        Assert.Equal(kind.ChildId, Int(level, "childId"));
        Assert.Equal(0, Int(level, "xp"));
        Assert.Equal(1, Int(level, "level"));
        Assert.Equal(0, Int(level, "xpIntoLevel"));
        Assert.Equal(100, Int(level, "xpForNextLevel"));
    }

    /// <summary>
    /// AK 2: only a graded correct answer counts. The second answer to the same card on the same day is not due any more
    /// (not graded) and a wrong answer is no hit. Red when XP count every correct answer (the repeat would add one, 2
    /// instead of 1) or every answer (3).
    /// </summary>
    [Fact]
    public async Task Nur_Gewertete_Richtige_Antworten_Zaehlen()
    {
        var kind = await NewChildAsync();
        var sid = await TestApi.StartPositionSessionAsync(kind.Child, kind.PlanId, kind.PositionId);

        Assert.Equal(HttpStatusCode.OK, (await TestApi.PositionReviewAsync(kind.Child, kind.PlanId, kind.PositionId, sid, 0, wasKnown: true)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TestApi.PositionReviewAsync(kind.Child, kind.PlanId, kind.PositionId, sid, 0, wasKnown: true)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TestApi.PositionReviewAsync(kind.Child, kind.PlanId, kind.PositionId, sid, 1, wasKnown: false)).StatusCode);

        var level = await LevelAsync(kind.Child, Mine);
        Assert.Equal(1, Int(level, "correctAnswers"));
        Assert.Equal(1, Int(level, "xp"));
    }

    /// <summary>
    /// AK 2: met goals weigh 10, passed tests 25; a failed test counts nothing, a correction counts as the duty does
    /// (B-768: passed after correction yes, failed after correction no). 1 goal + (1 passed + 2 corrected to passed) = 85,
    /// still level 1; two goals more cross into level 2 with 5 of 200. The four kinds of attempt differ in number, so each
    /// wrong reading lands on another count: the stored flag alone gives 2 tests, flag or correction 4, every attempt 5.
    /// Red as well when a weight is wrong.
    /// </summary>
    [Fact]
    public async Task Pflicht_Und_Test_Zaehlen_Mit_Ihren_Gewichten()
    {
        var kind = await NewChildAsync();
        Seed(kind, goals: 1, passed: 1, failed: 1, passedAfterCorrection: 2, failedAfterCorrection: 1);

        var before = await LevelAsync(kind.Child, Mine);
        Assert.Equal(1, Int(before, "goalsMet"));
        Assert.Equal(3, Int(before, "testsPassed"));
        Assert.Equal(85, Int(before, "xp"));
        Assert.Equal(1, Int(before, "level"));
        Assert.Equal(85, Int(before, "xpIntoLevel"));

        // The new goals need periods of their own: the seeded one took yesterday.
        Seed(kind, goals: 2, firstGoalDaysAgo: 2);
        var after = await LevelAsync(kind.Child, Mine);
        Assert.Equal(105, Int(after, "xp"));
        Assert.Equal(2, Int(after, "level"));
        Assert.Equal(5, Int(after, "xpIntoLevel"));
        Assert.Equal(200, Int(after, "xpForNextLevel"));
    }

    /// <summary>
    /// AK 1: the father reads the same numbers for his child; a father who does not supervise it gets 404, and the
    /// child's own endpoint is closed to a supervisor. A sibling's rows do not count. Red when the supervisor route lacks
    /// the ownership filter or the count is not filtered by child.
    /// </summary>
    [Fact]
    public async Task Vater_Liest_Dasselbe_Nur_Fuer_Sein_Kind()
    {
        var kind = await NewChildAsync();
        var sibling = await NewChildAsync();
        Seed(kind, goals: 1, passed: 1);
        Seed(sibling, goals: 3, passed: 3);

        var own = await LevelAsync(kind.Child, Mine);
        var fathers = await LevelAsync(kind.Father, OfChild(kind.ChildId));
        Assert.Equal(35, Int(own, "xp"));
        Assert.Equal(own.GetRawText(), fathers.GetRawText());

        var pin = "8" + Random.Shared.Next(100, 999);
        var foreignId = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremder"), pin }));
        var foreign = await TestApi.AdultAsync(factory, foreignId, pin);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.GetAsync(OfChild(kind.ChildId))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await kind.Father.GetAsync(Mine)).StatusCode);
    }

    /// <summary>
    /// AK 6 (decision 5): reading the level books nothing, also when the XP cross a level edge. Red when the read pays a
    /// level-up or writes any ledger row.
    /// </summary>
    [Fact]
    public async Task Lesen_Bucht_Nichts_Auch_Ueber_Eine_Levelgrenze()
    {
        var kind = await NewChildAsync();
        Seed(kind, passed: 4);
        var rows = LedgerRows(kind.ChildId);

        var level = await LevelAsync(kind.Child, Mine);
        await LevelAsync(kind.Father, OfChild(kind.ChildId));

        Assert.Equal(2, Int(level, "level"));
        Assert.Equal(rows, LedgerRows(kind.ChildId));
    }
}
