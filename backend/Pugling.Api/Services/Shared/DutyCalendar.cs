using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Which days owe a duty (B-731): Monday to Saturday, outside the child's pauses. Sunday and a pause neither count for the
/// streak nor break it, and cost no penalty. The one place this rule lives, so the streak, the penalty and the supervisor's
/// timeline cannot disagree about a day. Which day "today" is still comes from <see cref="LearningDay"/> alone.
/// </summary>
public class DutyCalendar(PuglingDbContext db, IOptions<LearningDayOptions> options)
{
    /// <summary>
    /// The child's duty days, with its pauses and the tasks of its enforced daily plans (B-1036) loaded once - never one query
    /// per day inside a loop over days.
    /// </summary>
    public async Task<ChildDutyDays> ForChildAsync(int childId, CancellationToken ct)
    {
        var pauses = await db.ChildPauses.AsNoTracking().Where(p => p.ChildId == childId)
            .Select(p => new PauseSpan(p.From, p.Until)).ToListAsync(ct);
        var child = await db.Children.AsNoTracking().Where(c => c.Id == childId)
            .Select(c => new { c.PlannerMode, c.PlannerSince, c.PenaltyCoinsPerMissedTask }).FirstOrDefaultAsync(ct);
        var enforcedSince = child is { PlannerMode: PlannerMode.Enforced } ? child.PlannerSince : null;
        // The plan's mode is a snapshot: a day planned enforced stays judged by its tasks after the planner is switched back. A task
        // the supervisor struck owes nothing (B-1203); a day whose tasks are all struck is judged like a plan without tasks.
        var plans = await db.DailyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.Mode == PlannerMode.Enforced)
            .Select(p => new
            {
                p.Day,
                Positions = p.Tasks.Where(t => t.PlanPositionId != null && t.StruckAt == null).Select(t => t.PlanPositionId!.Value).ToList(),
            })
            .ToListAsync(ct);
        // A booked day keeps the amount it was charged, whatever the child's amount is now (B-1041).
        var booked = await db.DailyTaskPenalties.AsNoTracking()
            .Where(p => p.DailyTask!.DailyPlan!.ChildId == childId && p.DailyTask.PlanPositionId != null)
            .Select(p => new { p.DailyTask!.DailyPlan!.Day, PositionId = p.DailyTask.PlanPositionId!.Value, p.Points })
            .ToListAsync(ct);
        var homeworkTasks = await db.DailyTasks.AsNoTracking()
            .Where(t => t.HomeworkId != null && t.PlanPositionId != null && t.DailyPlan!.ChildId == childId
                && t.DailyPlan.Mode == PlannerMode.Enforced)
            .Select(t => new { t.DailyPlan!.Day, PositionId = t.PlanPositionId!.Value }).ToListAsync(ct);
        return new(options.Value.SundayFree, pauses,
            new EnforcedDuty(enforcedSince, plans.ToDictionary(p => p.Day, p => (IReadOnlySet<int>)p.Positions.ToHashSet()),
                child?.PenaltyCoinsPerMissedTask ?? 0)
            {
                // No constraint keeps two tasks of a day on one position; the first booking names the price, never an exception.
                HomeworkTasks = homeworkTasks.Select(t => (t.Day, t.PositionId)).ToHashSet(),
                BookedPenalties = booked.GroupBy(b => (b.Day, b.PositionId)).ToDictionary(g => g.Key, g => g.First().Points),
            });
    }
}

/// <summary>
/// The days judged by the day planner's tasks instead of the positions' cadence (B-1036): every day of an enforced plan, and
/// every day since the planner was switched to enforced - a day of that span without a plan holds no task.
/// </summary>
/// <param name="Since">The learning day the child's planner was switched to enforced; <c>null</c> while it is not.</param>
/// <param name="TasksByDay">The positions with a task, per day of an enforced plan.</param>
/// <param name="PenaltyCoins">What a missed task costs the child (B-1037), the amount the day view shows and the settlement books.</param>
public sealed record EnforcedDuty(DateOnly? Since, IReadOnlyDictionary<DateOnly, IReadOnlySet<int>> TasksByDay, int PenaltyCoins)
{
    /// <summary>
    /// The coins booked per missed task (B-1037), by day and position - the price a settled day keeps (B-1041), also after a
    /// justified feedback took it back (the day then shows as met).
    /// </summary>
    public IReadOnlyDictionary<(DateOnly Day, int PositionId), int> BookedPenalties { get; init; } =
        new Dictionary<(DateOnly Day, int PositionId), int>();

    /// <summary>
    /// The tasks that prepare a school homework, by day and position (B-5213): they owe no penalty of their own - the homework's
    /// "not handed in" penalty is the one price - so the views name none.
    /// </summary>
    public IReadOnlySet<(DateOnly Day, int PositionId)> HomeworkTasks { get; init; } = new HashSet<(DateOnly, int)>();

    /// <summary>No enforced day at all: every day is judged by the positions.</summary>
    public static readonly EnforcedDuty None = new(null, new Dictionary<DateOnly, IReadOnlySet<int>>(), 0);
}

/// <summary>One pause, both days included.</summary>
public readonly record struct PauseSpan(DateOnly From, DateOnly Until);

/// <summary>The duty days of one child: a value to ask per day, loaded by <see cref="DutyCalendar.ForChildAsync"/>.</summary>
/// <param name="sundayFree">Sunday owes nothing (decision 1); off only where a test suite must not depend on the weekday.</param>
/// <param name="pauses">The child's pauses.</param>
/// <param name="enforced">The days judged by the planner's tasks (B-1036); <c>null</c> = none.</param>
public sealed class ChildDutyDays(bool sundayFree, IReadOnlyList<PauseSpan> pauses, EnforcedDuty? enforced = null)
{
    private static readonly IReadOnlySet<int> NoTasks = new HashSet<int>();
    private readonly EnforcedDuty enforced = enforced ?? EnforcedDuty.None;

    /// <summary>
    /// The positions holding a task on <paramref name="day"/> when the day is judged by the day planner's tasks (B-1036), an
    /// empty set on such a day without a plan; <c>null</c> on a day judged by the positions' own cadence.
    /// </summary>
    public IReadOnlySet<int>? TaskPositionsOn(DateOnly day) =>
        enforced.TasksByDay.TryGetValue(day, out var tasks) ? tasks
        : enforced.Since is { } since && since <= day ? NoTasks
        : null;

    /// <summary>What a missed task costs the child (B-1037); 0 = no penalty.</summary>
    public int TaskPenaltyCoins => enforced.PenaltyCoins;

    /// <summary>
    /// The price of the task of <paramref name="positionId"/> on <paramref name="day"/>: what the settlement booked for it, else
    /// the child's amount now (B-1041) - so the day view and the ledger never name two different amounts for one missed task.
    /// </summary>
    public int TaskPenaltyCoinsOn(DateOnly day, int positionId) =>
        enforced.BookedPenalties.TryGetValue((day, positionId), out var booked) ? booked
        : enforced.HomeworkTasks.Contains((day, positionId)) ? 0
        : enforced.PenaltyCoins;

    /// <summary>Is any day of [<paramref name="from"/>, <paramref name="to"/>] judged by the planner's tasks?</summary>
    public bool JudgedByTasks(DateOnly from, DateOnly to)
    {
        for (var d = from; d <= to; d = d.AddDays(1))
            if (TaskPositionsOn(d) is not null) return true;
        return false;
    }

    /// <summary>
    /// Does <paramref name="day"/> owe the child's duty for streak and timeline: a learning day (<see cref="IsDutyDay"/>), and on
    /// a day judged by tasks one that holds a task - a day the server made no plan counts like a pause (B-644, decision 19).
    /// The planner itself asks <see cref="IsDutyDay"/>, or it would never plan a day it has not planned yet.
    /// </summary>
    public bool DayOwesDuty(DateOnly day) => IsDutyDay(day) && TaskPositionsOn(day) is not { Count: 0 };

    /// <summary>Is <paramref name="day"/> inside one of the child's pauses?</summary>
    public bool InPause(DateOnly day) => pauses.Any(p => p.From <= day && day <= p.Until);

    /// <summary>Does <paramref name="day"/> owe a duty: Monday to Saturday, outside every pause?</summary>
    public bool IsDutyDay(DateOnly day) => IsWeekday(day) && !InPause(day);

    /// <summary>
    /// Does the period [<paramref name="from"/>, <paramref name="to"/>] owe its duty: it holds a weekday and touches no
    /// pause. A single day is <see cref="IsDutyDay"/>. A week touched by a pause owes nothing (stand-in decision, B-731):
    /// its goal is one total that a sick day already cut short, and only the supervisor sets a pause, so the child cannot
    /// use it to escape. Sunday alone frees nothing - every week has one.
    /// </summary>
    public bool OwesDuty(DateOnly from, DateOnly to)
    {
        if (pauses.Any(p => p.From <= to && from <= p.Until)) return false;
        for (var d = from; d <= to; d = d.AddDays(1))
            if (IsWeekday(d)) return true;
        return false;
    }

    /// <summary>Is <paramref name="day"/> a learning weekday (Monday to Saturday, or every day while Sunday is not free), pauses aside?</summary>
    public bool IsWeekday(DateOnly day) => !sundayFree || day.DayOfWeek != DayOfWeek.Sunday;
}
