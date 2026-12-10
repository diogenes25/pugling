using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1635: the look back over past days (timeline, at-a-glance) counts goals with a lean rollup instead of the full day
/// view. Both must agree on every plan and day - the day view stays the yardstick, the lean path only leaves out what the
/// child sees (pool, due cards, open progress).
/// </summary>
public class SchlankeTagesrechnungTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    // Monday 2 March to Sunday 15 March 2026: two weeks, two Sundays, a weekly period met in the first week only.
    private static readonly DateOnly From = new(2026, 3, 2);
    private static readonly DateOnly To = new(2026, 3, 15);
    private static readonly DateOnly Start = new(2026, 3, 1);
    private static readonly DateOnly RemediationDone = new(2026, 3, 4);
    private static readonly DateOnly TaskDay = new(2026, 3, 5);
    private static readonly DateOnly DutyEnds = new(2026, 3, 6);

    private sealed record Scenario(int ChildId, int ActivePlan, int InactivePlan, int Daily, int Remediation);

    /// <summary>
    /// One child, two plans. The active one: a daily goal (met on three days), a weekly goal (met in both weeks), a
    /// remediation done on 4 March, a position whose daily duty ends on 6 March and a free one. The inactive one: a daily
    /// goal met on 5 March, and a goal bonus booked on 10 March without a met goal.
    /// </summary>
    private async Task<Scenario> SeedAsync()
    {
        var pin = "8" + Random.Shared.Next(100, 999);
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Schlank"), pin });
        res.EnsureSuccessStatusCode();
        var adultId = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var father = await TestApi.AdultAsync(factory, adultId, pin);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = "Lena", pin = "5" + Random.Shared.Next(100, 999) }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);

        var (activePlan, daily) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var (_, weekly) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId, cadence: GoalCadence.Weekly);
        var (_, remediation) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId, cadence: GoalCadence.UntilDone);
        var (_, ending) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId, cadence: GoalCadence.None);
        var (_, free) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId, cadence: GoalCadence.None);
        var (inactivePlan, inactiveDaily) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        int[] moved = [weekly, remediation, ending, free];
        // All five positions in one plan: the counts must add up across positions, not only per plan.
        for (var i = 0; i < moved.Length; i++)
        {
            var id = moved[i];
            var order = i + 2;
            await db.PlanPositions.Where(p => p.Id == id)
                .ExecuteUpdateAsync(u => u.SetProperty(p => p.StudyPlanId, activePlan).SetProperty(p => p.Order, order));
        }
        int[] planIds = [activePlan, inactivePlan];
        await db.StudyPlans.Where(p => planIds.Contains(p.Id)).ExecuteUpdateAsync(u => u
            .SetProperty(p => p.StartDate, Start).SetProperty(p => p.EndDate, (DateOnly?)null).SetProperty(p => p.ActivatedAt, Start));
        await db.StudyPlans.Where(p => p.Id == inactivePlan).ExecuteUpdateAsync(u => u.SetProperty(p => p.Active, false));
        int[] all = [daily, weekly, remediation, ending, free, inactiveDaily];
        await db.PlanPositions.Where(p => all.Contains(p.Id)).ExecuteUpdateAsync(u => u
            .SetProperty(p => p.CreatedAt, Start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).SetProperty(p => p.DutySince, Start));
        await db.PlanPositions.Where(p => p.Id == remediation).ExecuteUpdateAsync(u => u.SetProperty(p => p.CompletedOn, RemediationDone));
        await db.PlanPositions.Where(p => p.Id == ending).ExecuteUpdateAsync(u => u
            .SetProperty(p => p.DutyUntil, DutyEnds).SetProperty(p => p.CadenceUntil, GoalCadence.Daily));

        foreach (var day in new[] { new DateOnly(2026, 3, 3), new DateOnly(2026, 3, 4), new DateOnly(2026, 3, 11) })
            Pass(db, activePlan, daily, day);
        Pass(db, activePlan, weekly, new DateOnly(2026, 3, 4));
        Pass(db, activePlan, weekly, new DateOnly(2026, 3, 11));
        Pass(db, inactivePlan, inactiveDaily, TaskDay);
        Reward(db, inactiveDaily, TaskDay);
        Reward(db, inactiveDaily, new DateOnly(2026, 3, 10));
        await db.SaveChangesAsync();
        return new Scenario(childId, activePlan, inactivePlan, daily, remediation);
    }

    private static void Pass(PuglingDbContext db, int planId, int positionId, DateOnly day)
    {
        var at = day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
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
    }

    private static void Reward(PuglingDbContext db, int positionId, DateOnly day) =>
        db.PositionGoalRewards.Add(new PositionGoalReward
        {
            PlanPositionId = positionId,
            Cadence = GoalCadence.Daily,
            PeriodStart = day,
            Day = day,
            Points = 20,
            AwardedAt = day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
        });

    /// <summary>
    /// AK 2 at the source: for every plan, day and calendar (plain, with a pause, with a planner task day) the lean counts
    /// equal those of the full day view. The task day lists the finished remediation as a task: the day view leaves it out
    /// (B-636), a task's cadence alone would count it. Red when the lean path drops the day-view filter (task day: 3 goals
    /// instead of 2), counts a free position, or reads a goal as met by another rule.
    /// </summary>
    [Fact]
    public async Task Schlanke_Zaehlung_Gleicht_Der_Tagessicht()
    {
        var s = await SeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
        var plans = await db.StudyPlans.AsNoTracking().Where(p => p.ChildId == s.ChildId).ToListAsync();
        ChildDutyDays[] calendars =
        [
            new(true, []),
            new(true, [new PauseSpan(new DateOnly(2026, 3, 9), new DateOnly(2026, 3, 10))]),
            new(true, [], new EnforcedDuty(null,
                new Dictionary<DateOnly, IReadOnlySet<int>> { [TaskDay] = new HashSet<int> { s.Daily, s.Remediation } }, 2)),
        ];

        var compared = new List<(int Plan, DateOnly Day, int Calendar, int Total, int Met, bool Done)>();
        for (var c = 0; c < calendars.Length; c++)
            foreach (var plan in plans)
            {
                var positions = await progress.LoadPositionsAsync(plan.Id, CancellationToken.None);
                for (var day = From; day <= To; day = day.AddDays(1))
                {
                    var full = await progress.ComputeDayAsync(plan, day, calendars[c], CancellationToken.None);
                    var lean = await progress.DayGoalsAsync(plan, positions, day, calendars[c], CancellationToken.None);
                    // The part due today too (B-1640): a task day turns a weekly position daily, and the glance reads the split.
                    var fullDaily = full.Positions.Where(p => PositionProgressService.IsDailyDuty(p.Cadence)).ToList();
                    var (dailyTotal, dailyMet) = (fullDaily.Count, fullDaily.Count(p => p.GoalMet));
                    Assert.True((full.GoalsTotal, full.GoalsMet, full.DutyDone, dailyTotal, dailyMet)
                        == (lean.GoalsTotal, lean.GoalsMet, lean.DutyDone, lean.DailyTotal, lean.DailyMet),
                        $"plan {plan.Id}, {day:O}, calendar {c}: day view {full.GoalsTotal}/{full.GoalsMet}/{full.DutyDone}" +
                        $" daily {dailyTotal}/{dailyMet}, lean {lean.GoalsTotal}/{lean.GoalsMet}/{lean.DutyDone}" +
                        $" daily {lean.DailyTotal}/{lean.DailyMet}");
                    compared.Add((plan.Id, day, c, full.GoalsTotal, full.GoalsMet, full.DutyDone));
                }
            }

        // The comparison carries weight only if the scenario produced the shapes it is about.
        Assert.Contains(compared, x => x.Plan == s.ActivePlan && x.Total >= 3 && x.Met >= 2);
        Assert.Contains(compared, x => x.Done);
        // Four goals while the remediation and the time-boxed duty run, two once both have ended.
        Assert.Contains(compared, x => x.Calendar == 0 && x.Plan == s.ActivePlan && x.Day == new DateOnly(2026, 3, 3) && x.Total == 4);
        Assert.Contains(compared, x => x.Calendar == 0 && x.Plan == s.ActivePlan && x.Day == new DateOnly(2026, 3, 9) && x.Total == 2);
        Assert.Contains(compared, x => x.Calendar == 2 && x.Day == TaskDay && x.Plan == s.ActivePlan && x.Total == 1);
    }

    /// <summary>
    /// AK 2, today's part of the glance: on every day the lean figures equal the child's day view (the daily overview's
    /// source) - goals, met goals, duty - and only plans active on the day count. Red when the inactive plan is read (its
    /// daily goal adds one on every day), or when the duty rule differs from the day view's.
    /// </summary>
    [Fact]
    public async Task Heutiger_Blick_Gleicht_Dem_Tag_Des_Kindes()
    {
        var s = await SeedAsync();
        using var scope = factory.Services.CreateScope();
        var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
        var dashboard = scope.ServiceProvider.GetRequiredService<ChildrenDashboardService>();

        int done = 0, open = 0;
        for (var day = From; day <= To; day = day.AddDays(1))
        {
            var full = await progress.ComputeChildDayAsync(s.ChildId, day, CancellationToken.None);
            var lean = await dashboard.GlanceDayAsync(s.ChildId, day, CancellationToken.None);
            Assert.True((full.GoalsTotal, full.GoalsMet, full.DutyDone) == (lean.GoalsTotal, lean.GoalsMet, lean.DutyDone),
                $"{day:O}: day view {full.GoalsTotal}/{full.GoalsMet}/{full.DutyDone}, glance {lean.GoalsTotal}/{lean.GoalsMet}/{lean.DutyDone}");
            if (full.DutyDone) done++;
            else if (full.GoalsMet > 0) open++;
        }
        // Both outcomes occur: 11 March is complete (daily and weekly goal met, remediation and time-boxed duty over), 4 March
        // is open with goals met (the remediation still runs). Without both the comparison could not tell the duty rules apart.
        Assert.True(done > 0 && open > 0, $"complete days {done}, open days with a met goal {open}");
    }

    /// <summary>
    /// AK 2/3 at the sink: the days the timeline and the at-a-glance view read are the same as when they were summed from the
    /// full day view, with the child's real calendar - including the inactive plan that only counts on the day it was used
    /// (goal met on 5 March, only a bonus booked on 10 March). Red when the batched goal points are keyed or summed wrongly
    /// (10 March loses the inactive plan's goal), or when positions of one plan reach another.
    /// </summary>
    [Fact]
    public async Task Rueckschau_Gleicht_Der_Summe_Der_Tagessichten()
    {
        var s = await SeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
        var calendar = scope.ServiceProvider.GetRequiredService<DutyCalendar>();
        var dashboard = scope.ServiceProvider.GetRequiredService<ChildrenDashboardService>();

        var days = await dashboard.ChildDaysAsync(s.ChildId, From, To, CancellationToken.None);

        var plans = await db.StudyPlans.AsNoTracking().Where(p => p.ChildId == s.ChildId).ToListAsync();
        var dutyDays = await calendar.ForChildAsync(s.ChildId, CancellationToken.None);
        var expected = new List<(DateOnly, int, int, bool?)>();
        for (var day = From; day <= To; day = day.AddDays(1))
        {
            int total = 0, met = 0;
            var duties = new List<PositionProgressService.PlanDutyState>();
            foreach (var plan in plans)
            {
                var d = await progress.ComputeDayAsync(plan, day, dutyDays, CancellationToken.None);
                met += d.GoalsMet;
                var active = PositionProgressService.ActiveOn(plan, day);
                if (active || d.GoalsMet > 0 || d.PointsAwarded > 0) total += d.GoalsTotal;
                duties.Add(new(active, d.GoalsTotal > 0, d.DutyDone));
            }
            expected.Add((day, total, met, dutyDays.IsDutyDay(day) ? PositionProgressService.TimelineDutyDone(duties) : null));
        }

        Assert.Equal(expected, days.Select(d => (d.Day, d.GoalsTotal, d.GoalsMet, d.DutyDone)).ToList());
        // The inactive plan's goal enters the total on both days it was used, and only there.
        var withInactive = days.Single(d => d.Day == new DateOnly(2026, 3, 10)).GoalsTotal;
        var withoutInactive = days.Single(d => d.Day == new DateOnly(2026, 3, 12)).GoalsTotal;
        Assert.Equal(withoutInactive + 1, withInactive);
    }
}
