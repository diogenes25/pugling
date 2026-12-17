using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-594 (make-good): meeting the whole duty of today gives half of yesterday's penalties back, once per penalty, and nothing
/// for an older day. Each case names the change that turns it red.
/// </summary>
public class WiedergutmachungTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private List<ChildPointsEntry> Credits(int childId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.ChildPointsEntries.AsNoTracking().Where(e => e.ChildId == childId && e.Kind == PointKind.GoalPenalty && e.Amount > 0).ToList();
    }

    /// <summary>
    /// Penalties booked yesterday (5 coins) and the day before (4): while today's duty is open nothing comes back; once it is
    /// met, 2 coins (half of 5) come back and nothing for the older 4; a second read books nothing more and
    /// still names the 2. Red if the half is the whole (5), if the day cut is lost (adds 2 for the old row), if the mark is not set
    /// (a second read books again), if an open duty already pays, or if the response forgets the sum after the first read.
    /// </summary>
    [Fact]
    public async Task Pflicht_Von_Heute_Gibt_Die_Haelfte_Des_Vortags_Malus_Einmal_Zurueck()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Gutmach-Kind"), pin = "9543" }));
        var child = await TestApi.ChildAsync(factory, childId, "9543");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var todayUrl = $"/api/v1/student/children/{childId}/today";
        var today = await child.GetFromJsonAsync<JsonElement>(todayUrl);
        var day = DateOnly.Parse(today.GetProperty("day").GetString()!);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            void Penalty(DateOnly on, int points) => db.PositionGoalPenalties.Add(new PositionGoalPenalty
            {
                PlanPositionId = positionId,
                Cadence = GoalCadence.Daily,
                PeriodStart = on,
                Day = on,
                Points = points,
            });
            Penalty(day.AddDays(-1), 5);
            Penalty(day.AddDays(-2), 4);
            db.SaveChanges();
        }

        // Duty open: nothing back.
        var open = await child.GetFromJsonAsync<JsonElement>(todayUrl);
        Assert.Equal(0, open.GetProperty("madeGoodCoins").GetInt32());
        Assert.Empty(Credits(childId));

        // Pass the position test: today's duty is met.
        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        await child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new
        {
            answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } },
        });

        var met = await child.GetFromJsonAsync<JsonElement>(todayUrl);
        JsonAssert.True(met, "dutyDone");
        Assert.Equal(2, met.GetProperty("madeGoodCoins").GetInt32());
        var credits = Credits(childId);
        Assert.Equal([2], credits.Select(c => c.Amount));

        // A second read: the same sum, no second booking.
        var again = await child.GetFromJsonAsync<JsonElement>(todayUrl);
        Assert.Equal(2, again.GetProperty("madeGoodCoins").GetInt32());
        Assert.Single(Credits(childId));

        using var check = factory.Services.CreateScope();
        var rows = await check.ServiceProvider.GetRequiredService<PuglingDbContext>().PositionGoalPenalties.AsNoTracking()
            .Where(p => p.PlanPositionId == positionId).OrderByDescending(p => p.Points).ToListAsync();
        Assert.Equal([5, 4], rows.Select(r => r.Points));
        Assert.Equal([true, false], rows.Select(r => r.MadeGoodAt != null));
    }

    /// <summary>
    /// A plan-task penalty of yesterday (7 coins) gives back 3 once the duty is met; one already marked is not paid again, and a
    /// mark that lies after today (from another learning day) does not count into today's sum. Red if the task table is not
    /// read for the mark (the marked row pays again: 6 not 3) or if the sum has no upper day bound (the future mark adds 3).
    /// </summary>
    [Fact]
    public async Task Tagesplan_Strafe_Zahlt_Einmal_Und_Eine_Fremde_Marke_Zaehlt_Nicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Gutmach-Task"), pin = "9547" }));
        var child = await TestApi.ChildAsync(factory, childId, "9547");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var todayUrl = $"/api/v1/student/children/{childId}/today";
        var day = DateOnly.Parse((await child.GetFromJsonAsync<JsonElement>(todayUrl)).GetProperty("day").GetString()!);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var plan = new DailyPlan { ChildId = childId, Day = day.AddDays(-1), CreatedAt = DateTime.UtcNow };
            DailyTask Task(int order) => new() { DailyPlan = plan, ExerciseId = exerciseId, ExerciseTitle = "Aufgabe", Order = order };
            db.DailyTaskPenalties.Add(new DailyTaskPenalty { DailyTask = Task(1), Points = 7, AppliedAt = DateTime.UtcNow });
            // Yesterday's penalty already given back (marked): must not pay a second time.
            db.DailyTaskPenalties.Add(new DailyTaskPenalty
            {
                DailyTask = Task(2),
                Points = 5,
                AppliedAt = DateTime.UtcNow,
                MadeGoodAt = DateTime.UtcNow.AddDays(-1),
            });
            // A position penalty whose mark lies after today: not part of today's sum.
            db.PositionGoalPenalties.Add(new PositionGoalPenalty
            {
                PlanPositionId = positionId,
                Cadence = GoalCadence.Daily,
                PeriodStart = day.AddDays(-5),
                Day = day.AddDays(-5),
                Points = 8,
                MadeGoodAt = DateTime.UtcNow.AddDays(3),
            });
            db.SaveChanges();
        }

        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        await child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new
        {
            answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } },
        });
        var met = await child.GetFromJsonAsync<JsonElement>(todayUrl);
        Assert.Equal(3, met.GetProperty("madeGoodCoins").GetInt32());
        Assert.Equal([3], Credits(childId).Select(c => c.Amount));
    }
}
