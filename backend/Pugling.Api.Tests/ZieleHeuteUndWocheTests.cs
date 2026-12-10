using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1636: the server splits the day's goals into today's (daily and "daily until done") and this week's, and the father's
/// daily overview carries the same figures as the child's <c>today</c> - one rule, read by both sides, instead of the
/// father seeing the sum under the name "daily goal".
/// </summary>
public class ZieleHeuteUndWocheTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private DateOnly Today => DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);

    private sealed record Kid(HttpClient Father, HttpClient Child, int ChildId, int ExerciseId);

    private async Task<Kid> KidAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "5" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Ziele-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        return new Kid(father, await TestApi.ChildAsync(factory, childId, pin), childId, exerciseId);
    }

    // A further position in an existing plan, created like the plan's first one.
    private int AddPosition(int planId, GoalCadence cadence, int order)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var first = db.PlanPositions.First(p => p.StudyPlanId == planId);
        var pos = new PlanPosition
        {
            StudyPlanId = planId,
            CreatedAt = first.CreatedAt,
            ExerciseId = first.ExerciseId,
            Order = order,
            Stage = first.Stage,
            Cadence = cadence,
            UseLeitner = true,
            PointsGoalMet = 20,
        };
        db.PlanPositions.Add(pos);
        db.SaveChanges();
        TestApi.MarkIntroduced(factory, pos.Id);
        return pos.Id;
    }

    private void SeedPassedTest(int planId, int positionId, DateOnly day)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var at = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        db.TestAttempts.Add(new TestAttempt
        {
            StudyPlanId = planId,
            PlanPositionId = positionId,
            Day = day,
            StageValue = (int)TestStage.FreeText,
            Graded = true,
            StartedAt = at,
            CompletedAt = at,
            TotalItems = 2,
            CorrectItems = 2,
            ScorePercent = 100,
            Passed = true,
        });
        db.SaveChanges();
    }

    private static async Task<JsonElement> GetAsync(HttpClient c, string url)
    {
        var res = await c.GetAsync(url);
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static (int DailyTotal, int DailyMet, int WeeklyTotal, int WeeklyMet, int GoalsTotal) Figures(JsonElement e) =>
        (e.GetProperty("dailyGoalsTotal").GetInt32(), e.GetProperty("dailyGoalsMet").GetInt32(),
         e.GetProperty("weeklyGoalsTotal").GetInt32(), e.GetProperty("weeklyGoalsMet").GetInt32(), e.GetProperty("goalsTotal").GetInt32());

    // The at-a-glance duty in the same order (B-1640): its parts carry the suffix "Today", its whole is goalsTotalToday.
    private async Task<(int DailyTotal, int DailyMet, int WeeklyTotal, int WeeklyMet, int GoalsTotal)> GlanceFiguresAsync(Kid k)
    {
        var glance = await GetAsync(k.Father, "/api/v1/supervisor/children/at-a-glance");
        var d = glance.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == k.ChildId)
            .GetProperty("duty");
        return (d.GetProperty("dailyGoalsTotalToday").GetInt32(), d.GetProperty("dailyGoalsMetToday").GetInt32(),
            d.GetProperty("weeklyGoalsTotalToday").GetInt32(), d.GetProperty("weeklyGoalsMetToday").GetInt32(),
            d.GetProperty("goalsTotalToday").GetInt32());
    }

    /// <summary>
    /// AK 1 and 4: plan A holds a daily goal (met today) and a remediation "daily until done"; plan B a weekly goal and a free
    /// position. Today: 1 of 2, this week: 0 of 1 - for the child's <c>today</c> and the father's daily overview alike, and
    /// both parts add up to <c>goalsTotal</c>; the at-a-glance view the child hub reads splits the same way (B-1640). Red when "until done" is not counted as today (1 of 1), when the weekly goal
    /// lands in today (1 of 3), when the free position is counted, or when one side counts apart from the other.
    /// </summary>
    [Fact]
    public async Task Kind_Und_Vater_Sehen_Dieselbe_Aufteilung()
    {
        var k = await KidAsync();
        var (planA, daily) = TestApi.SeedLeitnerPosition(factory, k.ExerciseId, (int)TestStage.FreeText, childId: k.ChildId);
        AddPosition(planA, GoalCadence.UntilDone, order: 2);
        var (planB, _) = TestApi.SeedLeitnerPosition(factory, k.ExerciseId, (int)TestStage.FreeText, childId: k.ChildId,
            cadence: GoalCadence.Weekly);
        AddPosition(planB, GoalCadence.None, order: 2);
        SeedPassedTest(planA, daily, Today);

        var today = await GetAsync(k.Child, $"/api/v1/student/children/{k.ChildId}/today");
        Assert.Equal((2, 1, 1, 0, 3), Figures(today));

        var overview = await GetAsync(k.Father, "/api/v1/supervisor/children/daily-overview");
        var row = overview.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == k.ChildId);
        Assert.Equal((2, 1, 1, 0, 3), Figures(row));
        Assert.Equal((2, 1, 1, 0, 3), await GlanceFiguresAsync(k));
    }

    /// <summary>
    /// AK 2 at the source: a child with a weekly goal only (met this week) has nothing for today and one goal of one this
    /// week, in the daily overview and at a glance (B-1640). Red when the weekly goal is counted as today, or when the week's
    /// met goals are not counted.
    /// </summary>
    [Fact]
    public async Task Nur_Wochenziel_Zaehlt_Nicht_Als_Heute()
    {
        var k = await KidAsync();
        var (plan, weekly) = TestApi.SeedLeitnerPosition(factory, k.ExerciseId, (int)TestStage.FreeText, childId: k.ChildId,
            cadence: GoalCadence.Weekly);
        SeedPassedTest(plan, weekly, Today);

        var overview = await GetAsync(k.Father, "/api/v1/supervisor/children/daily-overview");
        var row = overview.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == k.ChildId);
        Assert.Equal((0, 0, 1, 1, 1), Figures(row));
        Assert.Equal((0, 0, 1, 1, 1), await GlanceFiguresAsync(k));
    }
}
