using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1562: three met daily goals open the daily chest and the bonus training, not all of them (replaces B-611's "every
/// daily goal"). Weekly goals do not count towards the threshold, the chest stays once per child and day, and the
/// exercise of a daily goal still open stays out of the bonus pool.
/// </summary>
public class TagesboxSchwelleTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Child, int ChildId, int PlanId, int ExerciseId, IReadOnlyList<int> DailyIds, int? WeeklyId);

    // A fresh child (the chest is once per child and day) with one plan of `daily` daily positions on the same two-word
    // exercise, optionally next to a weekly one. Every position is met by passing its test.
    private async Task<Setup> SetupAsync(int daily, bool withWeekly)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Schwelle-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father); // hello→hallo, goodbye→tschüss
        var (planId, firstId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText,
            childId: childId, cadence: GoalCadence.Daily);
        var dailyIds = new List<int> { firstId };
        int? weeklyId = null;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var first = db.PlanPositions.AsNoTracking().Single(p => p.Id == firstId);
            PlanPosition Copy(int order, GoalCadence cadence) => new()
            {
                StudyPlanId = planId,
                ExerciseId = exerciseId,
                Order = order,
                Stage = first.Stage,
                Cadence = cadence,
                UseLeitner = true,
                NewContentPoints = 10,
                PointsGoalMet = 20,
                CreatedAt = first.CreatedAt,
            };
            var added = Enumerable.Range(1, daily - 1).Select(i => Copy(i, GoalCadence.Daily)).ToList();
            db.PlanPositions.AddRange(added);
            var weekly = withWeekly ? Copy(daily, GoalCadence.Weekly) : null;
            if (weekly is not null) db.PlanPositions.Add(weekly);
            db.SaveChanges();
            dailyIds.AddRange(added.Select(p => p.Id));
            weeklyId = weekly?.Id;
        }
        foreach (var id in dailyIds.Skip(1).Concat(weeklyId is { } w ? [w] : [])) TestApi.MarkIntroduced(factory, id);
        return new Setup(await TestApi.ChildAsync(factory, childId, pin), childId, planId, exerciseId, dailyIds, weeklyId);
    }

    private static async Task PassTestAsync(Setup s, int positionId)
    {
        var testsUrl = $"/api/v1/student/study-plans/{s.PlanId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await s.Child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        var answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } };
        (await s.Child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new { answers })).EnsureSuccessStatusCode();
    }

    private static async Task<JsonElement> GetAsync(HttpClient c, string url)
    {
        var res = await c.GetAsync(url);
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<JsonElement> TodayAsync(Setup s) => GetAsync(s.Child, $"/api/v1/student/children/{s.ChildId}/today");

    private static Task<JsonElement> BonusAsync(Setup s) => GetAsync(s.Child, $"/api/v1/student/children/{s.ChildId}/extra-training");

    private static bool InPool(JsonElement bonus, int exerciseId) =>
        bonus.GetProperty("exercises").EnumerateArray().Any(e => e.GetProperty("exerciseId").GetInt32() == exerciseId);

    private int ClaimsOf(int childId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().DailyBoxClaims.Count(c => c.ChildId == childId);
    }

    /// <summary>
    /// AK 1 and AK 2: of seven daily goals, two met keep the chest and the bonus shut and name the open goals and the one
    /// still missing; the third opens both and books the chest. Red when the threshold is 4 or more (still shut at three),
    /// 2 or less (open at two), when the rule reads "all" again (shut at three), when <c>rewardGoalsNeeded</c> is not the
    /// threshold or when <c>goalsMissing</c> counts the open goals instead of the gap to the threshold (5 instead of 1).
    /// </summary>
    [Fact]
    public async Task Zwei_Von_Sieben_Zu_Drei_Von_Sieben_Offen()
    {
        var s = await SetupAsync(daily: 7, withWeekly: false);

        await PassTestAsync(s, s.DailyIds[0]);
        await PassTestAsync(s, s.DailyIds[1]);
        var two = await TodayAsync(s);
        JsonAssert.False(two, "rewardsUnlocked");
        Assert.Equal(7, two.GetProperty("rewardGoalsTotal").GetInt32());
        Assert.Equal(2, two.GetProperty("rewardGoalsMet").GetInt32());
        Assert.Equal(3, two.GetProperty("rewardGoalsNeeded").GetInt32());
        Assert.Equal(0, ClaimsOf(s.ChildId));
        var lockedBonus = await BonusAsync(s);
        JsonAssert.False(lockedBonus, "unlocked");
        Assert.Equal(5, lockedBonus.GetProperty("outstanding").GetArrayLength());
        Assert.Equal(1, lockedBonus.GetProperty("goalsMissing").GetInt32());

        await PassTestAsync(s, s.DailyIds[2]);
        var three = await TodayAsync(s);
        JsonAssert.True(three, "rewardsUnlocked");
        JsonAssert.False(three, "dutyDone");
        Assert.Equal(3, three.GetProperty("rewardGoalsMet").GetInt32());
        Assert.Equal(1, ClaimsOf(s.ChildId));
        var openBonus = await BonusAsync(s);
        JsonAssert.True(openBonus, "unlocked");
        Assert.Equal(0, openBonus.GetProperty("goalsMissing").GetInt32());
        // Four daily goals on this exercise are still open: played for bonus coins it would pay the duty's own work.
        Assert.False(InPool(openBonus, s.ExerciseId), "exercise of an open daily goal in the bonus pool");
    }

    /// <summary>
    /// AK 3: all seven met after the chest was earned at three - still one chest that day, and the exercise is back in the
    /// bonus pool. Red when the award loses its once-per-day check (seven or five claims) or when the pool filter keeps a
    /// met goal's exercise out.
    /// </summary>
    [Fact]
    public async Task Sieben_Von_Sieben_Bleibt_Eine_Truhe()
    {
        var s = await SetupAsync(daily: 7, withWeekly: false);

        foreach (var id in s.DailyIds) await PassTestAsync(s, id);

        var all = await TodayAsync(s);
        JsonAssert.True(all, "rewardsUnlocked");
        JsonAssert.True(all, "dutyDone");
        Assert.Equal(7, all.GetProperty("rewardGoalsMet").GetInt32());
        Assert.Equal(1, ClaimsOf(s.ChildId));
        Assert.True(InPool(await BonusAsync(s), s.ExerciseId), "exercise of met goals missing from the bonus pool");
    }

    /// <summary>
    /// Sprint brief: a met weekly goal does not count towards the threshold - two daily goals and the weekly one keep the chest
    /// shut. Red when the threshold counts every goal of the day instead of the daily ones.
    /// </summary>
    [Fact]
    public async Task Wochenziel_Zaehlt_Nicht_Zur_Schwelle()
    {
        var s = await SetupAsync(daily: 4, withWeekly: true);

        await PassTestAsync(s, s.WeeklyId!.Value);
        await PassTestAsync(s, s.DailyIds[0]);
        await PassTestAsync(s, s.DailyIds[1]);

        var today = await TodayAsync(s);
        JsonAssert.False(today, "rewardsUnlocked");
        Assert.Equal(4, today.GetProperty("rewardGoalsTotal").GetInt32());
        Assert.Equal(2, today.GetProperty("rewardGoalsMet").GetInt32());
        Assert.Equal(0, ClaimsOf(s.ChildId));
    }

    /// <summary>
    /// A day with fewer daily goals than the threshold needs all of them, never more than it has: two of two open the
    /// chest. Red when the threshold is not capped by the count (a two-goal day could never earn the chest).
    /// </summary>
    [Fact]
    public async Task Weniger_Ziele_Als_Schwelle_Alle_Genuegen()
    {
        var s = await SetupAsync(daily: 2, withWeekly: false);

        await PassTestAsync(s, s.DailyIds[0]);
        var one = await TodayAsync(s);
        JsonAssert.False(one, "rewardsUnlocked");
        Assert.Equal(2, one.GetProperty("rewardGoalsNeeded").GetInt32());

        await PassTestAsync(s, s.DailyIds[1]);
        JsonAssert.True(await TodayAsync(s), "rewardsUnlocked");
        Assert.Equal(1, ClaimsOf(s.ChildId));
    }

    /// <summary>
    /// The threshold is a daily rule: a plan with weekly goals only still needs every one of them (B-612) - three of four
    /// keep the chest shut with one goal missing. Red when the threshold also applies to weekly goals (open at three).
    /// </summary>
    [Fact]
    public async Task Nur_Wochenziele_Brauchen_Alle()
    {
        var s = await SetupAsync(daily: 4, withWeekly: false);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            foreach (var p in db.PlanPositions.Where(p => s.DailyIds.Contains(p.Id))) p.Cadence = GoalCadence.Weekly;
            db.SaveChanges();
        }

        foreach (var id in s.DailyIds.Take(3)) await PassTestAsync(s, id);

        var today = await TodayAsync(s);
        JsonAssert.False(today, "rewardsUnlocked");
        Assert.Equal(4, today.GetProperty("rewardGoalsNeeded").GetInt32());
        Assert.Equal(1, (await BonusAsync(s)).GetProperty("goalsMissing").GetInt32());
        Assert.Equal(0, ClaimsOf(s.ChildId));
    }

    /// <summary>
    /// A bonus run started before (here: an open run of yesterday) on an exercise that is an open daily goal today is not
    /// paid at three of seven: the pool hides the exercise, and the submit must not be the way around it. Red when the
    /// submit only checks that the bonus is open (then 200 and coins for the duty's own work).
    /// </summary>
    [Fact]
    public async Task Alter_Lauf_Auf_Offene_Pflicht_Zahlt_Nicht()
    {
        var s = await SetupAsync(daily: 7, withWeekly: false);
        foreach (var id in s.DailyIds.Take(3)) await PassTestAsync(s, id);
        int runId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var run = new ExtraTrainingRun
            {
                ChildId = s.ChildId,
                ExerciseId = s.ExerciseId,
                Day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
                Form = ExtraForm.Typed,
                Stage = (int)TestStage.FreeText,
                StartedAt = DateTime.UtcNow.AddDays(-1),
                ItemCount = 2,
            };
            db.ExtraTrainingRuns.Add(run);
            db.SaveChanges();
            runId = run.Id;
        }

        var answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } };
        var res = await s.Child.PostAsJsonAsync(
            $"/api/v1/student/children/{s.ChildId}/extra-training/runs/{runId}/submit", new { answers });

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Contains("extra_training_locked", await res.Content.ReadAsStringAsync());
    }
}
