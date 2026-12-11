using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1672: the locked bonus overview marks each pool exercise whose own reward goal is still open (<c>ownGoalOpen</c>) - the
/// exercises the open bonus will keep out of its pool (B-1562). The child's "Noch einmal" reads this flag instead of
/// recounting the reward goals, so the rule lives once, over the child's whole day.
/// </summary>
public class EigenesZielOffenTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Child, int ChildId, int PlanId, IReadOnlyList<(int PositionId, int ExerciseId)> Positions);

    // A fresh child with one plan; each position sits on its own two-word exercise, so the flag is told apart per exercise.
    private async Task<Setup> SetupAsync(params GoalCadence[] cadences)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "6" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Eigenziel-Kind"), pin }));
        var firstExercise = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, firstId) = TestApi.SeedLeitnerPosition(factory, firstExercise, (int)TestStage.FreeText,
            childId: childId, cadence: cadences[0]);
        var positions = new List<(int, int)> { (firstId, firstExercise) };
        for (var i = 1; i < cadences.Length; i++)
        {
            var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
            int id;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
                var first = db.PlanPositions.AsNoTracking().Single(p => p.Id == firstId);
                var copy = new PlanPosition
                {
                    StudyPlanId = planId,
                    ExerciseId = exerciseId,
                    Order = i,
                    Stage = first.Stage,
                    Cadence = cadences[i],
                    UseLeitner = true,
                    NewContentPoints = 10,
                    PointsGoalMet = 20,
                    CreatedAt = first.CreatedAt,
                };
                db.PlanPositions.Add(copy);
                db.SaveChanges();
                id = copy.Id;
            }
            TestApi.MarkIntroduced(factory, id);
            positions.Add((id, exerciseId));
        }
        return new Setup(await TestApi.ChildAsync(factory, childId, pin), childId, planId, positions);
    }

    private static async Task PassTestAsync(Setup s, int positionId)
    {
        var testsUrl = $"/api/v1/student/study-plans/{s.PlanId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await s.Child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        var answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } };
        (await s.Child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new { answers })).EnsureSuccessStatusCode();
    }

    private static async Task<JsonElement> LockedBonusAsync(Setup s)
    {
        var res = await s.Child.GetAsync($"/api/v1/student/children/{s.ChildId}/extra-training");
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        var bonus = await res.Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.False(bonus, "unlocked");
        return bonus;
    }

    private static bool OwnGoalOpen(JsonElement bonus, int exerciseId)
    {
        var entry = bonus.GetProperty("exercises").EnumerateArray()
            .Single(e => e.GetProperty("exerciseId").GetInt32() == exerciseId);
        return entry.GetProperty("ownGoalOpen").GetBoolean();
    }

    /// <summary>
    /// AK 1 and AK 2: two daily goals, the first met - its exercise is free, the other one is held for its own goal. The bonus
    /// stays shut (two of two needed). Red when the flag is never set (the open goal's exercise reads false), or when the
    /// open-goal filter is dropped (the met goal's exercise reads true).
    /// </summary>
    [Fact]
    public async Task Erfuelltes_Tagesziel_Frei_Offenes_Gehalten()
    {
        var s = await SetupAsync(GoalCadence.Daily, GoalCadence.Daily);
        await PassTestAsync(s, s.Positions[0].PositionId);

        var bonus = await LockedBonusAsync(s);
        Assert.False(OwnGoalOpen(bonus, s.Positions[0].ExerciseId), "met daily goal still flagged");
        Assert.True(OwnGoalOpen(bonus, s.Positions[1].ExerciseId), "open daily goal not flagged");
    }

    /// <summary>
    /// AK 3: a weekly goal next to a daily one does not gate the rewards, so its exercise is not held for it. Red when the flag
    /// reads every open goal instead of the reward goals (<c>RewardObligations</c>).
    /// </summary>
    [Fact]
    public async Task Wochenziel_Neben_Tagesziel_Haelt_Nicht()
    {
        var s = await SetupAsync(GoalCadence.Daily, GoalCadence.Weekly);

        var bonus = await LockedBonusAsync(s);
        Assert.True(OwnGoalOpen(bonus, s.Positions[0].ExerciseId), "open daily goal not flagged");
        Assert.False(OwnGoalOpen(bonus, s.Positions[1].ExerciseId), "weekly goal beside a daily one flagged");
    }

    /// <summary>
    /// The story's own case (review): a weekly goal in a second plan of another subject next to a plan with a daily goal. The
    /// lock counts the child's whole day, so the weekly plan's exercise is not held. Red when the flag is computed per plan
    /// (the weekly-only plan alone would hold its exercise) instead of over all plans (<c>day.Positions</c>).
    /// </summary>
    [Fact]
    public async Task Wochenplan_Neben_Tagesplan_Haelt_Nicht()
    {
        var s = await SetupAsync(GoalCadence.Daily);
        var father = await TestApi.AdultAsync(factory);
        var weeklyExercise = await TestApi.CreateVocabExerciseAsync(father);
        var otherSubject = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Wochenfach") }));
        var (weeklyPlan, _) = TestApi.SeedLeitnerPosition(factory, weeklyExercise, (int)TestStage.FreeText,
            childId: s.ChildId, cadence: GoalCadence.Weekly);
        using (var scope = factory.Services.CreateScope())
        {
            // One active plan per subject (B-539): the second plan is the child's plan of another subject.
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.StudyPlans.Single(p => p.Id == weeklyPlan).SubjectId = otherSubject;
            db.SaveChanges();
        }
        Assert.NotEqual(s.PlanId, weeklyPlan);

        var bonus = await LockedBonusAsync(s);
        Assert.True(OwnGoalOpen(bonus, s.Positions[0].ExerciseId), "open daily goal not flagged");
        Assert.False(OwnGoalOpen(bonus, weeklyExercise), "weekly goal of another plan beside a daily one flagged");
    }

    /// <summary>
    /// AK 4: with weekly goals only, they are the reward goals - an open one holds its exercise. Red when only daily goals
    /// can be flagged.
    /// </summary>
    [Fact]
    public async Task Nur_Wochenziel_Haelt()
    {
        var s = await SetupAsync(GoalCadence.Weekly);

        Assert.True(OwnGoalOpen(await LockedBonusAsync(s), s.Positions[0].ExerciseId), "open weekly-only goal not flagged");
    }
}
