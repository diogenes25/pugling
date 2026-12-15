using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// Cross-child daily dashboard for the supervisor: summarizes, per child, the status of a day across
/// all active study plans (daily goals met?, coins earned, practiced at all?) – answers "who
/// achieved/missed what today or yesterday". Builds on the plan-wide daily rollup of
/// <see cref="PositionProgressService"/>.
/// </summary>
public class ChildrenDashboardService(PuglingDbContext db, PositionProgressService progress, WalletService wallet,
    DutyCalendar calendar)
{
    // ChildDay/Dashboard live in the contract project (Pugling.Contracts.Supervisor).

    /// <summary>Builds the daily overview for all of the supervisor's children on the given day.</summary>
    public async Task<Dashboard> BuildAsync(int supervisorId, DateOnly date, CancellationToken ct = default)
    {
        var children = await ChildrenOfAsync(supervisorId, ct);

        var rows = new List<ChildDay>(children.Count);
        foreach (var child in children)
        {
            // The child's one day view (B-606): only plans active and running on that day count, and the obligation is
            // met when there is a goal AND every goal of every such plan is met.
            var day = await progress.ComputeChildDayAsync(child.Id, date, ct);
            // Earned coins from the ledger, not the plans' goal bonus (B-954): answers earn coins before any goal is met.
            var coins = (await wallet.EarnedCoinsByDayAsync(child.Id, date, date, ct)).GetValueOrDefault(date);
            var answers = await CountAnswersAsync(child.Id, date, ct);
            // B-777: an answer is practice even when no goal is met. Coins are not: a chest opened or an objective
            // settled at login books earned coins without any learning that day (B-954).
            rows.Add(new ChildDay(child.Id, child.Name, day.Plans.Count, day.GoalsTotal, day.GoalsMet, coins,
                day.DutyDone, day.GoalsMet > 0 || answers > 0, answers,
                day.DailyGoalsTotal, day.DailyGoalsMet, day.WeeklyGoalsTotal, day.WeeklyGoalsMet,
                await progress.MadeGoodOfDayAsync(child.Id, date, ct), await progress.ShieldCoveredDayAsync(child.Id, date, ct)));
        }

        return new Dashboard(date, rows);
    }

    /// <summary>The supervisor's children by name, as the daily overview and the at-a-glance view list them.</summary>
    public async Task<List<(int Id, string Name)>> ChildrenOfAsync(int supervisorId, CancellationToken ct) =>
        [.. (await db.Children.AsNoTracking()
            .Where(c => c.SupervisorLinks.Any(l => l.SupervisorId == supervisorId))
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync(ct)).Select(c => (c.Id, c.Name))];

    /// <summary>
    /// One child's day as the at-a-glance view reads it (B-1635), with the goals due today apart from this week's (B-1640):
    /// the weekly part is <c>GoalsTotal - DailyTotal</c>, so both parts always add up to the whole. The open prices per part are
    /// the child's own day view's (B-592): what is still due tonight, and what this week's open goals cost on Sunday night.
    /// </summary>
    public readonly record struct GlanceDay(int GoalsTotal, int GoalsMet, bool DutyDone, int Answers, int DailyTotal, int DailyMet,
        int DailyPenaltyOpen, int WeeklyPenaltyOpen)
    {
        /// <summary>This week's goals: every goal with a cadence that is not due daily.</summary>
        public int WeeklyTotal => GoalsTotal - DailyTotal;

        /// <summary>This week's goals met so far.</summary>
        public int WeeklyMet => GoalsMet - DailyMet;
    }

    /// <summary>
    /// The goal figures of <see cref="PositionProgressService.ComputeChildDayAsync"/> - the same plans (active and running on
    /// <paramref name="date"/>), the same duty rule - counted by the lean rollup, plus the day's answers. The glance shows
    /// counts only; the full day view with pools and due cards cost it half its time (B-1635).
    /// </summary>
    public async Task<GlanceDay> GlanceDayAsync(int childId, DateOnly date, CancellationToken ct)
    {
        var plans = await db.StudyPlans.AsNoTracking().Where(PositionProgressService.ActiveAndRunning(childId, date)).ToListAsync(ct);
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        int total = 0, met = 0, dailyTotal = 0, dailyMet = 0, dailyPenalty = 0, weeklyPenalty = 0;
        foreach (var plan in plans)
        {
            var d = await progress.DayGoalsAsync(plan, await progress.LoadPositionsAsync(plan.Id, ct), date, dutyDays, ct);
            total += d.GoalsTotal;
            met += d.GoalsMet;
            dailyTotal += d.DailyTotal;
            dailyMet += d.DailyMet;
            dailyPenalty += d.DailyPenaltyOpen;
            weeklyPenalty += d.WeeklyPenaltyOpen;
        }
        return new GlanceDay(total, met, total > 0 && met == total, await CountAnswersAsync(childId, date, ct), dailyTotal, dailyMet,
            dailyPenalty, weeklyPenalty);
    }

    /// <summary>
    /// Answers the child gave on <paramref name="date"/> across all of its plans (B-770): one <see cref="Models.ReviewEvent"/>
    /// per practice card and one <see cref="Models.TestItemResult"/> per test answer. Not <see cref="Models.ItemReviewEvent"/>:
    /// a vocabulary test answer writes one of those next to its TestItemResult (counted twice), and non-vocabulary
    /// practice writes none (missing). Not derived from points either - bonus points are no work done.
    /// <para>
    /// A test row counts only once answered: the start pre-creates one row per question, so an abandoned test would
    /// otherwise count in full. A supervisor's test attempt (preview, catch-up) is not the child's work. Known limits:
    /// a self-assessed "not known" test answer leaves no trace and is missed, a supervisor's practice session cannot be
    /// told apart (no actor column), and bonus training is plan-independent and not counted.
    /// </para>
    /// </summary>
    private async Task<int> CountAnswersAsync(int childId, DateOnly date, CancellationToken ct)
    {
        var practice = await db.ReviewEvents.AsNoTracking()
            .CountAsync(e => e.PracticeSession!.Day == date && e.PracticeSession.StudyPlan!.ChildId == childId, ct);
        var tests = await db.TestAttempts.AsNoTracking()
            .Where(a => a.Day == date && a.StudyPlan!.ChildId == childId && !a.BySupervisor)
            .SumAsync(a => a.Results.Count(r => r.GivenAnswer != null || r.WasCorrect), ct);
        return practice + tests;
    }

    /// <summary>Longest range one timeline request may cover (B-39, decision 9): the cost grows with days × plans × children.</summary>
    public const int MaxRangeDays = 92;

    /// <summary>
    /// The timeline of the supervisor's children (B-39): per child the days from <paramref name="from"/> to
    /// <paramref name="to"/>, computed with the same per-plan rollup as <see cref="BuildAsync"/> and summed per day, week
    /// (Monday to Sunday) or calendar month. Pages over the children, ordered by name; the total is the number of children.
    /// <para>
    /// Unlike the daily overview it also reads plans switched off since (B-558, the fairness rule of B-606 decision 6):
    /// an active plan counts in full; an inactive one adds its met goals, its goals total only on days it
    /// met a goal or booked a goal bonus, and its duty only when met - its open duty never makes a day open.
    /// </para>
    /// </summary>
    public async Task<(IReadOnlyList<ChildTimeline> Rows, int Total)> TimelineAsync(int supervisorId, DateOnly from, DateOnly to,
        OverviewGranularity granularity, int? childId, int skip, int take, CancellationToken ct)
    {
        var query = db.Children.AsNoTracking()
            .Where(c => c.SupervisorLinks.Any(l => l.SupervisorId == supervisorId))
            .Where(c => childId == null || c.Id == childId)
            .OrderBy(c => c.Name).ThenBy(c => c.Id);
        var total = await query.CountAsync(ct);
        var children = await query.Skip(Math.Max(skip, 0)).Take(take).Select(c => new { c.Id, c.Name }).ToListAsync(ct);

        var rows = new List<ChildTimeline>(children.Count);
        foreach (var child in children)
        {
            var days = await ChildDaysAsync(child.Id, from, to, ct);
            var periods = days
                .GroupBy(d => PeriodKey(granularity, d.Day))
                .Select(g => new ChildPeriod(g.First().Day, g.Last().Day, g.Sum(d => d.GoalsTotal), g.Sum(d => d.GoalsMet),
                    g.Sum(d => d.Coins), g.Any(d => d.DutyDone is not null) && g.All(d => d.DutyDone != false)))
                .ToList();
            rows.Add(new ChildTimeline(child.Id, child.Name, periods));
        }
        return (rows, total);
    }

    /// <summary>One learning day of a child as the timeline counts it; <c>DutyDone</c> is null on a day without duty.</summary>
    public readonly record struct DayState(DateOnly Day, int GoalsTotal, int GoalsMet, int Coins, bool? DutyDone);

    /// <summary>
    /// The child's days from <paramref name="from"/> to <paramref name="to"/>, counted with the timeline's fairness rule
    /// (B-558/B-606): every plan running in the range, also one switched off since, where a plan off on a day counts in the
    /// child's favour. The timeline and the at-a-glance view read the same days, so they cannot disagree about a missed duty.
    /// </summary>
    public async Task<List<DayState>> ChildDaysAsync(int childId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var plans = await db.StudyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.StartDate <= to && (p.EndDate == null || p.EndDate >= from))
            .ToListAsync(ct);
        // Positions and booked goal points once for the whole range, not per day: the counts per plan and day come from the
        // lean rollup, which shares its rules with the day view (B-1635).
        var positionsOf = new Dictionary<int, List<PlanPosition>>(plans.Count);
        foreach (var plan in plans) positionsOf[plan.Id] = await progress.LoadPositionsAsync(plan.Id, ct);
        var pointsByDay = await progress.PointsAwardedByDayAsync([.. plans.Select(p => p.Id)], from, to, ct);
        // Earned coins come from the ledger and belong to the child's day, whatever became of its plans (B-954).
        var coinsByDay = await wallet.EarnedCoinsByDayAsync(childId, from, to, ct);
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var days = new List<DayState>();
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            int goalsTotal = 0, goalsMet = 0;
            var duties = new List<PositionProgressService.PlanDutyState>();
            foreach (var plan in plans.Where(p => p.StartDate <= day && (p.EndDate == null || p.EndDate >= day)))
            {
                var d = await progress.DayGoalsAsync(plan, positionsOf[plan.Id], day, dutyDays, ct);
                goalsMet += d.GoalsMet;
                var active = PositionProgressService.ActiveOn(plan, day);
                // An inactive plan's goals only enter the total on a day it was used (a goal met or its goal bonus
                // booked), or a draft would read "0 of n".
                if (active || d.GoalsMet > 0 || pointsByDay.GetValueOrDefault((plan.Id, day)) > 0) goalsTotal += d.GoalsTotal;
                duties.Add(new(active, d.GoalsTotal > 0, d.DutyDone));
            }
            // null = no duty that day: such a day neither fulfils nor breaks a period's duty - also a Sunday or a
            // paused day (B-731), whatever its plans asked.
            days.Add(new DayState(day, goalsTotal, goalsMet, coinsByDay.GetValueOrDefault(day),
                dutyDays.IsDutyDay(day) ? PositionProgressService.TimelineDutyDone(duties) : null));
        }
        return days;
    }

    // The first day of the period a day belongs to - on the learning-day calendar like all day logic (B-730), the week from Monday like the weekly goals.
    private static DateOnly PeriodKey(OverviewGranularity granularity, DateOnly day) => granularity switch
    {
        OverviewGranularity.Week => PositionProgressService.WeekMonday(day),
        OverviewGranularity.Month => new DateOnly(day.Year, day.Month, 1),
        _ => day,
    };
}
