using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Goal/points engine of the plan-position model (stage 4): decides per <see cref="PlanPosition"/>
/// whether its goal is <em>done</em> in the current period (rule based on the <see cref="ExerciseCheckMode"/>
/// of the referenced exercise), credits the goal points <b>idempotently</b> (<see cref="PositionGoalReward"/>),
/// and rolls up the daily/weekly status of an entire study plan. The position-wide counterpart to the
/// former plan-wide progress service – mandatory goal and points now hang off the exercise, not the plan.
/// </summary>
public class PositionProgressService(PuglingDbContext db, PositionPlayService play, ExerciseTypeRegistry registry,
    TimeProvider time, LearningDay learningDay, DutyCalendar calendar)
{
    /// <summary>Default pass threshold of a plan-position test when the position doesn't set its own.</summary>
    private const int DefaultPassPercent = 80;

    /// <summary>
    /// The score a test of the position must reach to pass: its own threshold, else the default. The one rule for handing
    /// in a test and for correcting it later (B-768).
    /// </summary>
    public static int TestPassPercent(PlanPosition pos) => pos.GoalThreshold is > 0 ? pos.GoalThreshold.Value : DefaultPassPercent;

    /// <summary>
    /// How far back the lazy settlement (<see cref="SettleClosedPeriodsAsync"/>) recalculates at most. In
    /// normal operation the only open period is "yesterday"; the cap only limits catch-up recalculation
    /// after a longer absence, without ever scanning the entire history. Shared with the homework settlement (B-760), so both
    /// sticks reach equally far back.
    /// </summary>
    internal const int MaxSettleLookbackDays = 14;

    // PositionStatus/DayOverview/ProgressDay/ProgressView live in the contract project (Pugling.Contracts.Shared).

    // ---- Periods ---- ----

    /// <summary>The Monday of the week <paramref name="day"/> lies in - the one week start of the app (weekly goals, B-39).</summary>
    public static DateOnly WeekMonday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>Range [from, to] of the period in which the position must meet its goal.</summary>
    private static (DateOnly From, DateOnly To) PeriodRange(GoalCadence cadence, DateOnly day) => cadence switch
    {
        GoalCadence.Weekly => (WeekMonday(day), WeekMonday(day).AddDays(6)),
        _ => (day, day),
    };

    /// <summary>
    /// The last day of the period of <paramref name="cadence"/> around <paramref name="day"/> (B-220): the Sunday of the week
    /// for a weekly goal, the day itself for a daily one. <c>null</c> for "daily, until done", which ends with its last task,
    /// not on a date, and for a free position, which has no period. The child's queue names this as the deadline.
    /// </summary>
    public static DateOnly? PeriodEnd(GoalCadence cadence, DateOnly day) => cadence switch
    {
        GoalCadence.UntilDone or GoalCadence.None => null,
        _ => PeriodRange(cadence, day).To,
    };

    /// <summary>
    /// First day of the period – together with the cadence it is the identity of the period for the
    /// idempotent booking. Same value as <c>PeriodRange(...).From</c>; the separate method exists so that the
    /// booking path does not have to unpack the unused second part of the range.
    /// </summary>
    private static DateOnly PeriodStart(GoalCadence cadence, DateOnly day) =>
        cadence == GoalCadence.Weekly ? WeekMonday(day) : day;

    // Fixed list instead of the de-DE culture: culture data differs between ICU, NLS and invariant mode ("Mo." vs. "Mo").
    private static readonly string[] GermanWeekdays = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"];

    /// <summary>
    /// The missed period as the penalty ledger names it (B-951): "Tagesziel vom Mo 23.11." or "Wochenziel der Woche 16.–22.11.".
    /// The penalty is booked lazily at the next login, so the booking date says when the app noticed, not which day the
    /// child missed - without the period a penalty booked on a still open day reads as "today is already lost".
    /// </summary>
    internal static string MissedPeriodLabel(GoalCadence cadence, DateOnly from, DateOnly to)
    {
        if (cadence != GoalCadence.Weekly)
            return $"Tagesziel vom {GermanWeekdays[(int)from.DayOfWeek]} {from.Day}.{from.Month}.";
        var start = from.Month == to.Month ? $"{from.Day}." : $"{from.Day}.{from.Month}.";
        return $"Wochenziel der Woche {start}–{to.Day}.{to.Month}.";
    }

    /// <summary>
    /// Does the position carry a duty on <paramref name="day"/>? The one rule behind every "is this an obligation" branch
    /// (B-636): a free position never does, and a position "daily, until done" stops after the day its last task was done
    /// - no penalty, no reward and no place in the day's mission from then on, also for days settled only later.
    /// </summary>
    public static bool HasDutyOn(PlanPosition pos, DateOnly day) =>
        DutyCadenceOn(pos, day) is var cadence && cadence != GoalCadence.None
        && !(cadence == GoalCadence.UntilDone && pos.CompletedOn is { } end && day > end);

    /// <summary>
    /// Does the position take part in the day's view at all? A remediation that ended before this day has left the mission
    /// (B-636); on its last day it still shows as met. Shared by <see cref="ComputeDayAsync(StudyPlan, DateOnly, ChildDutyDays, CancellationToken)"/>
    /// and <see cref="DayGoalsAsync"/> so the timeline's counts cannot drift from the day view (B-1635).
    /// </summary>
    internal static bool InDayView(PlanPosition pos, DateOnly day) =>
        pos.Cadence != GoalCadence.UntilDone || HasDutyOn(pos, day);

    /// <summary>
    /// The cadence the position carried on <paramref name="day"/> (B-659): up to <see cref="PlanPosition.DutyUntil"/> the
    /// cadence before the father freed it, after that none - the duty has ended, whatever the position carries today (B-248
    /// shares the span for a duty that ends while its cadence stays). Without a span: the current cadence. Every question about a
    /// day reads this instead of <see cref="PlanPosition.Cadence"/>, so a duty freed later keeps the days the child met
    /// it - streak, missions, timeline, daily box and the goal reward alike. The penalty settlement deliberately does not
    /// (decision 5 of B-659): freeing a duty waives its unsettled periods.
    /// </summary>
    public static GoalCadence DutyCadenceOn(PlanPosition pos, DateOnly day) =>
        pos.DutyUntil is not { } until ? pos.Cadence
        : day <= until ? pos.CadenceUntil ?? pos.Cadence
        : GoalCadence.None;

    /// <summary>
    /// The first day the position carries a duty at all (B-613): the later of its creation day (the learning day of <c>CreatedAt</c>, B-730) and
    /// <see cref="PlanPosition.DutySince"/> - a free position switched to a cadence owes nothing for the days it was free.
    /// The plan's start is not part of it; the callers walk the plan's runtime anyway (<see cref="FirstDueDay"/> adds it).
    /// </summary>
    public DateOnly DutyBegins(PlanPosition pos)
    {
        var created = learningDay.DayOf(pos.CreatedAt);
        return pos.DutySince > created ? pos.DutySince : created;
    }

    /// <summary>
    /// Is the position an obligation on <paramref name="day"/> for streak, missions, timeline and history (B-613)?
    /// <see cref="HasDutyOn"/> from <see cref="DutyBegins"/> on: a duty that did not exist yet cannot have been missed,
    /// and it does not count in the child's favour either. Deliberately not part of <see cref="IsGoalMetAsync"/>, which
    /// also feeds rewards - a reward for such a day goes in the child's favour.
    /// </summary>
    public bool IsObligationOn(PlanPosition pos, DateOnly day) => HasDutyOn(pos, day) && day >= DutyBegins(pos);

    /// <summary>
    /// The cadence of the position's duty on <paramref name="day"/> - the one question "is this the day's duty, and by which
    /// period is it met?" for the day view, the streak and the timeline (B-1036). On a day judged by the day planner's tasks
    /// (<see cref="ChildDutyDays.TaskPositionsOn"/>) the position owes a daily duty exactly when the day's plan holds a task
    /// for it, whatever its own cadence: the old model falls away (B-736, decision 5). Otherwise its own duty
    /// (<see cref="IsObligationOn"/>). <see cref="GoalCadence.None"/> = no duty that day.
    /// </summary>
    public GoalCadence CadenceOn(PlanPosition pos, DateOnly day, ChildDutyDays dutyDays) =>
        dutyDays.TaskPositionsOn(day) is { } tasks ? TaskCadence(pos, day, tasks)
        : IsObligationOn(pos, day) ? DutyCadenceOn(pos, day)
        : GoalCadence.None;

    /// <summary>
    /// A task is met on its day (B-1036): a weekly goal must not count a round from earlier in the week. A remediation keeps its
    /// own day rule (one round through the open tasks), which is a day as well.
    /// </summary>
    private static GoalCadence TaskCadence(PlanPosition pos, DateOnly day, IReadOnlySet<int> tasks) =>
        !tasks.Contains(pos.Id) ? GoalCadence.None : TaskCadence(pos, day);

    private static GoalCadence TaskCadence(PlanPosition pos, DateOnly day) =>
        DutyCadenceOn(pos, day) == GoalCadence.UntilDone ? GoalCadence.UntilDone : GoalCadence.Daily;

    /// <summary>
    /// Was the plan switched on on <paramref name="day"/> (B-613)? Active now and the day not before its last switch-on
    /// (<see cref="StudyPlan.ActivatedAt"/>): on an earlier day the child could not play it, so it counts like an
    /// inactive plan - only in the child's favour.
    /// </summary>
    internal static bool ActiveOn(StudyPlan plan, DateOnly day) => plan.Active && day >= plan.ActivatedAt;

    /// <summary>A duty due every day: daily goals and the daily remediation until it is done (B-636).</summary>
    public static bool IsDailyDuty(GoalCadence cadence) => cadence is GoalCadence.Daily or GoalCadence.UntilDone;

    /// <summary>
    /// The cadences whose booked rows close the same period as <paramref name="cadence"/> (B-666): a daily goal and
    /// "daily, until done" both settle one day, so a row booked under one of them closes that day for the other - the
    /// father switching a running remediation must not charge or reward a settled day twice. Rows keep the cadence they
    /// were booked with (a snapshot); only the existence checks read the family, so the unique index guards one cadence
    /// only - a race needs the switch and the booking in the same instant, which is accepted. A day met without a row (a goal
    /// paying no points books none, by design) is still judged by the rule in force at settlement - accepted as well: it
    /// needs a goal without points, a penalty and a switch before the next settlement. Daily and weekly stay apart: their
    /// periods differ.
    /// </summary>
    private static GoalCadence[] SamePeriodCadences(GoalCadence cadence) =>
        IsDailyDuty(cadence) ? [GoalCadence.Daily, GoalCadence.UntilDone] : [cadence];

    // ---- Done rule per check mode ---- ----

    /// <summary>Check mode of the exercise the position plays (B-848; default <see cref="ExerciseCheckMode.None"/>).</summary>
    private ExerciseCheckMode CheckModeOf(PlanPosition pos, DateOnly day) =>
        PositionPlayService.PlayedExercise(pos, day) is { } ex ? registry.ByKey(ex.Type)?.Manifest.CheckMode ?? ExerciseCheckMode.None : ExerciseCheckMode.None;

    /// <summary>
    /// Is the stage that applies on <paramref name="day"/> a free display stage (B-96)? Such a day has no
    /// question to grade, so the exam rejects it (<c>ApiErrors.StageNotTestable</c>) – which is why every rule
    /// that would otherwise demand a test attempt has to know about it.
    /// </summary>
    /// <remarks>Judged at the stage the test plays (B-598): a learn-card day is tested at its target, never shown only.</remarks>
    public bool IsDisplayOnlyDay(PlanPosition pos, StudyPlan plan, DateOnly day) =>
        PositionPlayService.PlayedExercise(pos, day) is { } ex && registry.ByKey(ex.Type) is { } type
            && type.IsDisplayOnlyStage(PositionPlayService.TestTargetStage(type, pos,
                PositionPlayService.StageForDay(pos, plan, day, type), day));

    /// <summary>
    /// Is the position testable on <paramref name="day"/>? False for content types without a check mode
    /// (nothing to grade) and for a free display stage (<see cref="IsDisplayOnlyDay"/>, B-96/B-114) - the
    /// exam rejects that stage with <c>stage_not_testable</c>, so every client affordance that offers a
    /// test/exam action has to gate on this rather than on the exercise type alone.
    /// </summary>
    public bool IsTestable(PlanPosition pos, StudyPlan plan, DateOnly day) =>
        CheckModeOf(pos, day) != ExerciseCheckMode.None && !IsDisplayOnlyDay(pos, plan, day);

    /// <summary>
    /// How many test attempts the child gets per <b>day</b>. A second chance is pedagogically right, the
    /// fifth is grade farming: without a cap the child can restart until the result is good and silently drop
    /// every bad run (an abandoned attempt writes nothing – see <c>PositionTestsController.Answer</c>).
    ///
    /// Per day and deliberately <em>not</em> per goal period: what the cap defends against is the immediate
    /// restart, and a fresh day is fresh learning rather than farming. Tied to the period, a weekly position
    /// would grant two attempts for the entire week – two Monday failures would lock the child out of its own
    /// duty until Sunday and then fine it (<see cref="PlanPosition.PenaltyCoins"/>) for missing it.
    ///
    /// It also holds for positions without a duty (<see cref="GoalCadence.None"/>): a test always writes item
    /// progress and feeds the metric missions, so unlimited restarts are farming there too.
    ///
    /// Deliberately a constant and not a field on the position: a per-position cap would be a schema change.
    /// If the cap ever needs to be configurable, this is the one place to replace.
    /// </summary>
    public const int MaxTestAttemptsPerDay = 2;

    /// <summary>
    /// The exam attempts still startable for the child on <paramref name="day"/> - the single count behind the
    /// start's cap, the submission's <c>AttemptsRemaining</c> and the practice session's <c>TestAttemptsLeft</c>
    /// (B-522), so the offer on screen and the lock on the server cannot drift apart. An open attempt is resumed
    /// rather than restarted, so it keeps at least one. Supervisor attempts belong to a different actor and are
    /// not counted; the supervisor himself is exempt from the cap and gets <see cref="MaxTestAttemptsPerDay"/>.
    /// </summary>
    public async Task<int> TestAttemptsLeftAsync(int positionId, DateOnly day, bool forSupervisor, CancellationToken ct)
    {
        if (forSupervisor) return MaxTestAttemptsPerDay;
        var childAttempts = db.TestAttempts.Where(t => t.PlanPositionId == positionId && t.Day == day && !t.BySupervisor);
        var left = Math.Max(0, MaxTestAttemptsPerDay - await childAttempts.CountAsync(ct));
        return left == 0 && await childAttempts.AnyAsync(t => t.CompletedAt == null, ct) ? 1 : left;
    }

    /// <summary>
    /// Minimum practice seconds an <b>empty</b> round must carry when the exercise has no content atoms at
    /// all. Deliberately weak – seconds are producible by leaving a tab open – but it is the only evidence
    /// that exists there, and it is strictly more than "a POST happened". See <see cref="IsGoalMetAsync"/>.
    /// </summary>
    private const int MinSecondsForContentlessRound = 60;

    /// <summary>
    /// Has enough of a session's frozen order been played to count the round as done? A content exercise has
    /// no gradable answer, so the only honest measure is how far the round was actually played:
    /// mere presence must not fulfil a duty, and active seconds are producible by leaving a tab open.
    /// <para>
    /// An <b>empty</b> order proves nothing either way – its two very different causes are told apart by
    /// <see cref="IsGoalMetAsync"/>, which alone knows whether the position has a pool.
    /// </para>
    /// </summary>
    private static bool PlayedEnough(PlanPosition pos, int cursor, int total)
    {
        if (total == 0) return false;
        var percent = Math.Clamp(pos.GoalThreshold ?? DefaultPassPercent, 1, 100);
        return cursor >= (int)Math.Ceiling(total * percent / 100.0);
    }

    /// <summary>
    /// Is the position's goal done in its period around <paramref name="day"/>? Pure content/reading
    /// exercises (<see cref="ExerciseCheckMode.None"/>) count as done once a learn session has played
    /// <see cref="PlanPosition.GoalThreshold"/> percent of its frozen order (see <see cref="PlayedEnough"/>);
    /// checkable types (test/catalog check) count as done as soon as a test has been
    /// passed within the period (with <see cref="PlanPosition.RequireTypedTest"/> only a graded attempt counts).
    /// <para>
    /// A <b>free display stage</b> (B-96) is measured by the played round as well, even on a checkable type:
    /// the exam refuses that stage, so demanding a test attempt would make the obligation unmeetable and book
    /// a penalty for a duty the product itself blocks. It is a fallback, not a replacement – a period whose
    /// evaluated day carries a real stage keeps requiring the test.
    /// </para>
    /// </summary>
    public Task<bool> IsGoalMetAsync(PlanPosition pos, StudyPlan plan, DateOnly day, CancellationToken ct = default) =>
        IsGoalMetInAsync(pos, plan, day, DutyCadenceOn(pos, day), ct);

    /// <summary>
    /// <see cref="IsGoalMetAsync(PlanPosition, StudyPlan, DateOnly, CancellationToken)"/> in the period of
    /// <paramref name="cadence"/> - the cadence <see cref="CadenceOn"/> gave for that day, which on a day judged by tasks is not
    /// the position's own (B-1036).
    /// </summary>
    private async Task<bool> IsGoalMetInAsync(PlanPosition pos, StudyPlan plan, DateOnly day, GoalCadence cadence,
        CancellationToken ct)
    {
        if (cadence == GoalCadence.UntilDone) return await RemediationDayMetAsync(pos, day, ct);
        var (from, to) = PeriodRange(cadence, day);
        if (CheckModeOf(pos, day) == ExerciseCheckMode.None || IsDisplayOnlyDay(pos, plan, day))
            return await PlayedRoundMeetsGoalAsync(pos, day, from, to, ct);

        // B-849, decision 4: a passed test of a prerequisite raises the level but meets no goal - only the target does.
        // "Passed" after a confirmed correction (B-768).
        return await db.TestAttempts.Where(TestAttempt.CountsAsPassed).AnyAsync(t =>
            t.PlanPositionId == pos.Id && t.Day >= from && t.Day <= to
            && t.CompletedAt != null && (!pos.RequireTypedTest || t.Graded)
            && (t.BuildLevel == null || t.BuildLevel >= Exercise.BuildLevelTarget), ct)
            || await TowerLevelCredit.MetAsync(db, pos, day, from, to, ct); // B-852
    }

    /// <summary>
    /// Keeps the duty phase of a position the father frees (B-659, closing rule): called on the switch from Daily, Weekly or
    /// a running remediation "daily, until done" (B-820) to <see cref="GoalCadence.None"/>, BEFORE the cadence is
    /// overwritten, because "met?" is judged by the old cadence. A met running period counts to its end (a weekly goal met
    /// on Wednesday keeps Thursday to Sunday), an open one does not count at all - the duty then ends the day before the
    /// period begins. A remediation's period is one day; its end after the last task stays with <c>CompletedOn</c>, which
    /// <see cref="HasDutyOn"/> reads beside the span. Only one earlier phase is kept; the switch back to a duty clears it
    /// (decision 3).
    /// </summary>
    public async Task CloseDutyAsync(PlanPosition pos, StudyPlan plan, DateOnly today, CancellationToken ct)
    {
        if (pos.Cadence is not (GoalCadence.Daily or GoalCadence.Weekly or GoalCadence.UntilDone)) return;
        // A duty that ended earlier while its cadence stayed (B-752) keeps that end: closing it again would stretch the
        // span up to today and turn the dutiless days in between into missed ones.
        if (pos.DutyUntil is { } ended && ended < today) return;
        var (from, to) = PeriodRange(pos.Cadence, today);
        pos.DutyUntil = await IsGoalMetAsync(pos, plan, today, ct) ? to : from.AddDays(-1);
        // An ended remediation counts as met from its end on; the span stops there, or the day view - which reads the
        // span, not CompletedOn - would bring the ended duty back as a met one and unlock the chest without play.
        if (pos.Cadence == GoalCadence.UntilDone && pos.CompletedOn is { } end && end < pos.DutyUntil)
            pos.DutyUntil = end;
        pos.CadenceUntil = pos.Cadence;
    }

    /// <summary>
    /// The day's duty of a remediation "daily, until done" (B-636, decision 5 of B-632): one round played through all the
    /// tasks it brought meets it, even with tasks still open - the threshold and the test do not apply, the round is the
    /// duty. From the day the last task was done on, the duty is met by definition.
    /// </summary>
    private async Task<bool> RemediationDayMetAsync(PlanPosition pos, DateOnly day, CancellationToken ct)
    {
        if (pos.CompletedOn is { } end && day >= end) return true;
        var rounds = await db.PracticeSessions.AsNoTracking()
            .Where(s => s.PlanPositionId == pos.Id && s.Day == day && s.Mode == PlayMode.Lern)
            .Select(s => new { s.Cursor, s.Order })
            .ToListAsync(ct);
        return rounds.Any(r => r.Order.Count > 0 && r.Cursor >= r.Order.Count);
    }

    /// <summary>
    /// Did a learn round in [<paramref name="from"/>,<paramref name="to"/>] carry the position's goal?
    /// <para>
    /// An <b>empty</b> frozen order has two causes that look identical on the session but mean the opposite:
    /// either the position has a pool and Leitner simply had nothing due (nothing to play → done), or the
    /// exercise carries no content atoms at all (an essay, a text without questions). Only the pool tells
    /// them apart – and without that distinction the second case would let any duty be discharged by opening
    /// and closing a round, which is exactly the presence this rule exists to reject.
    /// </para>
    /// </summary>
    private async Task<bool> PlayedRoundMeetsGoalAsync(PlanPosition pos, DateOnly day, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        // Only real learning sessions count towards the goal - info sessions (free practice without
        // feedback) do not. The set is filtered in the DB; the comparison cursor↔Order.Count then runs in
        // memory, because `Order` is a JSON column - `s.Order.Count` is not translatable and would silently
        // force client-side evaluation over ALL sessions.
        var rounds = await db.PracticeSessions.AsNoTracking()
            .Where(s => s.PlanPositionId == pos.Id && s.Day >= from && s.Day <= to && s.Mode == PlayMode.Lern)
            .Select(s => new { s.Cursor, s.Order, s.ActiveSeconds, s.EndedAt })
            .ToListAsync(ct);
        if (rounds.Any(r => PlayedEnough(pos, r.Cursor, r.Order.Count))) return true;

        var emptyRounds = rounds.Where(r => r.Order.Count == 0).ToList();
        if (emptyRounds.Count == 0) return false;
        // The pool is the only thing that separates "nothing was due" from "there is nothing at all";
        // it is queried here and not above so that the normal, played round costs no extra round-trip.
        var items = await play.ItemsOfAsync(pos, day, ct: ct);
        if (play.PoolSize(pos, day, items.Count) > 0) return true;
        // Contentless exercise: there is no cursor to measure. What is left as evidence is that the child
        // stayed for a while and closed the round on purpose - see MinSecondsForContentlessRound.
        return emptyRounds.Any(r => r.EndedAt != null && r.ActiveSeconds >= MinSecondsForContentlessRound);
    }

    /// <summary>
    /// How far an <b>open</b> goal has come (0…1, never 1): the best learn round of the period, measured against the
    /// part of its order <see cref="PlayedEnough"/> requires. A goal measured by a passed test has no partial state -
    /// a failed attempt is not part of a pass - so it stays 0. Kept apart from <see cref="IsGoalMetAsync"/> so the
    /// rule that books points and penalties does not depend on a display value.
    /// </summary>
    private async Task<double> OpenGoalProgressAsync(PlanPosition pos, StudyPlan plan, DateOnly day, GoalCadence cadence,
        CancellationToken ct)
    {
        var untilDone = cadence == GoalCadence.UntilDone;
        if (!untilDone && CheckModeOf(pos, day) != ExerciseCheckMode.None && !IsDisplayOnlyDay(pos, plan, day)) return 0;
        var (from, to) = PeriodRange(cadence, day);
        var rounds = await db.PracticeSessions.AsNoTracking()
            .Where(s => s.PlanPositionId == pos.Id && s.Day >= from && s.Day <= to && s.Mode == PlayMode.Lern)
            .Select(s => new { s.Cursor, s.Order })
            .ToListAsync(ct);
        // A remediation round is measured against its whole order (B-636), like RemediationDayMetAsync.
        var percent = untilDone ? 100 : Math.Clamp(pos.GoalThreshold ?? DefaultPassPercent, 1, 100);
        var best = rounds.Where(r => r.Order.Count > 0)
            .Select(r => r.Cursor / Math.Ceiling(r.Order.Count * percent / 100.0))
            .DefaultIfEmpty(0).Max();
        // Below 1 on purpose: a full bar must mean "done", and only IsGoalMetAsync decides that.
        return Math.Clamp(best, 0, 0.99);
    }

    // ---- Rollup + points ---- ----

    // Unit and series ride along in the same query: the day rollup reads their names and runs once per day of a
    // history, so a lookup per position would multiply with both.
    internal Task<List<PlanPosition>> LoadPositionsAsync(int planId, CancellationToken ct) =>
        db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.SeriesUnit).ThenInclude(u => u!.Series)
            .ThenInclude(s => s!.Subject)
            // B-848: the child sees unit and pages of the prerequisite it plays.
            .Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites!).ThenInclude(e => e.SeriesUnit)
            .ThenInclude(u => u!.Series)
            .Where(p => p.StudyPlanId == planId)
            .OrderBy(p => p.Order).ThenBy(p => p.Id)
            .ToListAsync(ct);

    /// <summary>
    /// Points this plan has booked from reached plan-position goals on exactly this calendar day.
    /// Deliberately via <see cref="PositionGoalReward.Day"/> (the booking day) rather than
    /// <see cref="PositionGoalReward.PeriodStart"/>: weekly goals carry the week's Monday there; filtering on
    /// that would count the same weekly reward on every day of the week, and the summed-up progress history
    /// would overstate the points by up to 7×. <b>Both fields are therefore needed</b> – the day for the
    /// metrics, the period for idempotency.
    /// </summary>
    private async Task<int> PointsAwardedAsync(int planId, DateOnly day, CancellationToken ct) =>
        await db.PositionGoalRewards
            .Where(r => r.PlanPosition!.StudyPlanId == planId && r.Day == day)
            .SumAsync(r => (int?)r.Points, ct) ?? 0;

    /// <summary>Computes a plan's daily status across its positions (without awarding points).</summary>
    public async Task<DayOverview> ComputeDayAsync(StudyPlan plan, DateOnly day, CancellationToken ct = default) =>
        await ComputeDayAsync(plan, day, await calendar.ForChildAsync(plan.ChildId, ct), ct);

    /// <summary>
    /// Like <see cref="ComputeDayAsync(StudyPlan, DateOnly, CancellationToken)"/>, with the child's duty days loaded once
    /// by a caller that walks many days or plans.
    /// </summary>
    public async Task<DayOverview> ComputeDayAsync(StudyPlan plan, DateOnly day, ChildDutyDays dutyDays, CancellationToken ct)
    {
        var positions = await LoadPositionsAsync(plan.Id, ct);
        var statuses = new List<PositionStatus>(positions.Count);
        // One query for the whole plan: this method runs once per day of a history, a lookup per position would
        // multiply with both. The indices come along because the pool is only known per position below - a shrunk
        // pool must not count words beyond it (B-478).
        var introducedByPosition = (await db.PositionItemProgress.AsNoTracking()
                .Where(p => p.PlanPosition!.StudyPlanId == plan.Id && p.IntroducedAt != null)
                .Select(p => new { p.PlanPositionId, p.ExerciseId, p.ItemIndex, Imprinted = p.ImprintedAt != null })
                .ToListAsync(ct))
            // B-848: counted on the exercise the position plays - a word met on the easier level is new on the target.
            .Where(p => positions.Any(pos => pos.Id == p.PlanPositionId && PositionPlayService.PlayedExerciseId(pos, day) == p.ExerciseId))
            .ToLookup(p => p.PlanPositionId, p => (p.ItemIndex, p.Imprinted));
        var planSubject = await PlanSubjectNameAsync(plan, ct);

        foreach (var pos in positions.Where(p => InDayView(p, day)))
        {
            // B-848: on a build path the child plays, sees and looks up the prerequisite (decision 5).
            var played = PositionPlayService.PlayedExercise(pos, day);
            var type = played is { } ex ? registry.ByKey(ex.Type) : null;
            var manifest = type?.Manifest;
            var checkMode = CheckModeOf(pos, day);
            // B-613: before the position became a duty it is a free position on that day - no open goal, no price. On a day
            // judged by the planner's tasks only a task is a duty (B-1036).
            var cadence = CadenceOn(pos, day, dutyDays);
            var items = await play.ItemsOfAsync(pos, day, ct: ct);
            var poolSize = play.PoolSize(pos, day, items.Count);
            var dueCount = pos.UseLeitner ? (await play.DueItemIndicesAsync(pos, day, ct: ct)).Count : 0;
            var goalMet = cadence == GoalCadence.None || await IsGoalMetInAsync(pos, plan, day, cadence, ct);
            var goalProgress = goalMet ? 1 : await OpenGoalProgressAsync(pos, plan, day, cadence, ct);
            // Testable is about TODAY, not just about the type: on a free display stage (B-96) the exam
            // answers 400, so a client that offered its test button would send the child into a dead end.
            var testable = IsTestable(pos, plan, day);
            // B-5202: asked only where the credit is on, since this runs once per day of a history.
            var (levelsRequired, levelsPassed) = pos.TowerLevelsPerTest > 0
                ? await TowerLevelCredit.ProgressOnAsync(db, pos, day, cadence, ct)
                : (0, 0);

            // B-4300: only a plain vocabulary position nothing of which is introduced yet (PlacementService.SetupAsync). The
            // introduced check is asked of the position on every exercise, as the start endpoint does - the day's lookup above
            // counts the played exercise only - and only for the few positions that pass the cheap conditions.
            var placementOffered = pos.PlacedOn is null && pos.Exercise is { Type: ExerciseTypeKeys.Vocabulary } && pos.CurrentBuildLevel is null
                && !pos.Remediation && items.Count > 0 && PositionPlayService.PlanPlayableForChild(plan, day)
                && !await db.PositionItemProgress.AnyAsync(p => p.PlanPositionId == pos.Id && p.IntroducedAt != null, ct);

            statuses.Add(new PositionStatus(
                pos.Id, played?.Id ?? pos.ExerciseId, played?.Title ?? "", played?.Type.ToString() ?? "",
                manifest?.Renderer ?? "", pos.Order, cadence, checkMode, pos.UseLeitner,
                testable, goalMet, goalProgress, dueCount, poolSize, pos.PointsGoalMet,
                introducedByPosition[pos.Id].Count(p => p.ItemIndex < poolSize),
                PriceOn(pos, cadence, day, dutyDays),
                OwesDutyOn(pos, plan, cadence, day, dutyDays),
                played?.SeriesUnitId ?? 0, played?.SeriesUnit?.Label ?? "",
                played?.SeriesUnit?.Series?.Name ?? "", played?.BookPages,
                plan.Id, plan.Title, planSubject ?? SeriesSubjectNameOf(pos),
                // B-643: the golden ring - imprinted words, or introduced ones where a content needs no learn card.
                introducedByPosition[pos.Id].Count(p => p.ItemIndex < poolSize && (p.Imprinted
                    || type is null || !PositionPlayService.NeedsImprint(type, items[p.ItemIndex]))),
                PositionPlayService.BuildPathOf(pos, day),
                LevelsRequired: levelsRequired, LevelsPassed: levelsPassed,
                // B-4300: only a plain vocabulary position nothing of which is introduced yet (PlacementService.SetupAsync).
                PlacementOffered: placementOffered));
        }

        // The day's obligation = every position with a goal (daily today / weekly this week) done.
        var obligations = statuses.Where(s => s.Cadence != GoalCadence.None).ToList();
        var met = obligations.Count(s => s.GoalMet);
        var dutyDone = obligations.Count > 0 && met == obligations.Count;
        var outstanding = obligations.Where(s => !s.GoalMet).Select(OutstandingLabel).ToList();
        var rewardObligations = RewardObligations(statuses);

        return new DayOverview(day, dutyDone, obligations.Count, met,
            await PointsAwardedAsync(plan.Id, day, ct), outstanding, statuses,
            RewardsUnlockedBy(rewardObligations));
    }

    /// <summary>
    /// The price of the position's open goal on <paramref name="day"/> as the child is shown it - the day view, the child's queue
    /// and the father's "penalty due tonight" (B-592) all read this one rule. A free position is never charged, so it advertises
    /// no price. A task shows the child's amount per missed task, the one the settlement books (B-1037), or on a settled day the
    /// amount it booked (B-1041); the position's own penalty is not charged on such a day. Whether the period owes it at all is
    /// <see cref="OwesDutyOn"/>.
    /// </summary>
    private static int PriceOn(PlanPosition pos, GoalCadence cadence, DateOnly day, ChildDutyDays dutyDays) =>
        cadence == GoalCadence.None ? 0
        : dutyDays.TaskPositionsOn(day) is not null ? dutyDays.TaskPenaltyCoinsOn(day, pos.Id)
        : pos.PenaltyCoins;

    /// <summary>
    /// Does the period of <paramref name="cadence"/> around <paramref name="day"/> owe its duty (B-1022)? The same gates
    /// the settlement applies before it books a penalty - plan due, duty days (Sunday, pause, a week touched by a pause),
    /// the duty's end - so the child is never shown a price that is never charged. One gate stays out on purpose: the
    /// settlement starts at the child's first play in the plan (B-535), yet an unopened plan still shows its price - the
    /// threat is what is meant to open it (decided by the supervisor, B-1024).
    /// </summary>
    private static bool OwesDutyOn(PlanPosition pos, StudyPlan plan, GoalCadence cadence, DateOnly day, ChildDutyDays dutyDays)
    {
        if (cadence == GoalCadence.None) return false;
        var (from, to) = PeriodRange(cadence, day);
        return PlanDueForPeriod(plan, from, to) && dutyDays.OwesDuty(from, to)
            // Mirrors the settlement: a period reaching past the duty's end owes nothing (B-1694, the week a test cuts short).
            && !(pos.DutyUntil is { } until && to > until);
    }

    /// <summary>
    /// The goals the day's rewards (daily box, bonus training) hang on (B-535): the daily goals, or every goal when the
    /// list has none. Weekly goals keep their own penalty at the end of the week; letting them gate the box would lock
    /// it on every day of a week whose hard topic is still open. Without daily goals the old rule stays, or weekly goals
    /// alone would hand out the box for nothing. One list of positions: a plan's for its own overview, or the whole
    /// child's day across all plans (<see cref="ComputeChildDayAsync"/>, B-611).
    /// </summary>
    public static IReadOnlyList<PositionStatus> RewardObligations(IReadOnlyList<PositionStatus> statuses)
    {
        var obligations = statuses.Where(s => s.Cadence != GoalCadence.None).ToList();
        var daily = obligations.Where(s => IsDailyDuty(s.Cadence)).ToList();
        return daily.Count > 0 ? daily : obligations;
    }

    /// <summary>
    /// Met daily goals that open the day's rewards (B-1562, replaces "every daily goal" of B-611; one per plan still counts, <see cref="RewardGoalsMissing"/>): a child stuck on a hard
    /// day still earns the chest with a real share of the work. One chest per day stays the only payout - the goals
    /// themselves pay nothing extra, so meeting them one by one cannot be farmed.
    /// </summary>
    public const int RewardDailyGoalsThreshold = 3;

    // The share of the threshold rule (B-1562): for daily goals the threshold, or all of them on a day with fewer (else such
    // a day could never earn the chest); weekly goals alone keep the old rule "all", they are a week's result and not a day's share.
    private static int ShareNeeded(IReadOnlyList<PositionStatus> rewardGoals) =>
        RewardCadence(rewardGoals) == GoalCadence.Daily
            ? Math.Min(RewardDailyGoalsThreshold, rewardGoals.Count)
            : rewardGoals.Count;

    /// <summary>
    /// How many more of <paramref name="rewardGoals"/> must be met before the rewards open: the gap to the threshold
    /// (B-1562), but at least one met daily goal in every plan that has one (B-611, decision 2026-12-08) - otherwise the
    /// chest would reward the easiest subject while another is not touched at all.
    /// </summary>
    public static int RewardGoalsMissing(IReadOnlyList<PositionStatus> rewardGoals)
    {
        var byShare = Math.Max(0, ShareNeeded(rewardGoals) - rewardGoals.Count(s => s.GoalMet));
        if (RewardCadence(rewardGoals) != GoalCadence.Daily) return byShare;
        var plansUntouched = rewardGoals.GroupBy(s => s.PlanId).Count(g => !g.Any(s => s.GoalMet));
        return Math.Max(byShare, plansUntouched);
    }

    /// <summary>
    /// How many of <paramref name="rewardGoals"/> the rewards need met, read from today's state: the threshold once it
    /// is reached, else the goals met plus <see cref="RewardGoalsMissing"/> - with a plan still untouched that can exceed
    /// the threshold (three met in one subject, one missing in the other: four).
    /// </summary>
    public static int RewardGoalsNeeded(IReadOnlyList<PositionStatus> rewardGoals) =>
        RewardGoalsMissing(rewardGoals) is var missing && missing == 0
            ? ShareNeeded(rewardGoals)
            : rewardGoals.Count(s => s.GoalMet) + missing;

    /// <summary>
    /// Are the day's rewards open (B-1562)? The one place the rule lives: the child's day, a plan's overview and through
    /// them the daily chest and the bonus training read it. A day without reward goals opens nothing.
    /// </summary>
    public static bool RewardsUnlockedBy(IReadOnlyList<PositionStatus> rewardGoals) =>
        rewardGoals.Count > 0 && RewardGoalsMissing(rewardGoals) == 0;

    /// <summary>
    /// The kind of the reward goals (B-612): <see cref="GoalCadence.Daily"/> when they are the daily goals (a remediation
    /// "until done" is one), <see cref="GoalCadence.Weekly"/> when there are only weekly ones, <see cref="GoalCadence.None"/>
    /// without any goal. What the child's screens name as the thing still between it and the chest.
    /// </summary>
    public static GoalCadence RewardCadence(IReadOnlyList<PositionStatus> rewardGoals) =>
        rewardGoals.Any(s => IsDailyDuty(s.Cadence)) ? GoalCadence.Daily
        : rewardGoals.Count > 0 ? GoalCadence.Weekly
        : GoalCadence.None;

    /// <summary>The child-facing line for an open goal, shared by the day's list and the bonus lock.</summary>
    public static string OutstandingLabel(PositionStatus s) =>
        $"{s.ExerciseTitle} ({(s.Cadence == GoalCadence.Weekly ? "Wochenziel" : "Tagesziel")}) offen";

    // The subject a position is filed under is its plan's (B-614): the child's day is grouped the way the father filed
    // the plans, not by how a textbook spells its subject. Callers load the plan differently, so a missing navigation is
    // looked up here - a forgotten Include would otherwise fall back to the series' name without a sound.
    private async Task<string?> PlanSubjectNameAsync(StudyPlan plan, CancellationToken ct) =>
        plan.Subject?.Name
        ?? (plan.SubjectId is { } subjectId
            ? await db.Subjects.AsNoTracking().Where(s => s.Id == subjectId).Select(s => s.Name).FirstOrDefaultAsync(ct)
            : null);

    // Fallback for a plan without a subject (legacy rows, deleted subject): the catalog subject of the exercise's series,
    // else the series' free text.
    private static string SeriesSubjectNameOf(PlanPosition pos) =>
        pos.Exercise?.SeriesUnit?.Series is { } series ? series.Subject?.Name ?? series.SubjectName ?? "" : "";

    // ---- The child's day across all plans (B-606) ---- ----

    /// <summary>
    /// Puts the positions that prepare a still-planned class test first, keeping the server's order within both groups
    /// (B-1563): the rehearsal stands on top of the day, and the child's "next" duty is the first open one of this list.
    /// A position prepares a test when the preparation service (B-752) made it for one that is planned and still ahead, of
    /// its plan's subject, and it still carries its daily duty today (B-1650), or - the bundle was already in the plan, so
    /// B-752 made nothing and lets those positions carry the duty - when it owes a daily duty today and its exercise is in
    /// the bundle of a test of its plan's subject whose window is open
    /// (<see cref="PositionPlayService.ClassTestBundlesInWindowAsync"/>, the same reading as the learn engine's "new
    /// contents first"). Free and weekly positions are not lifted. A day without a class test is returned unchanged.
    /// </summary>
    private async Task<List<PositionStatus>> PreparationFirstAsync(int childId, IReadOnlyList<ChildPlanDay> planDays,
        List<PositionStatus> positions, DateOnly day, CancellationToken ct)
    {
        if (positions.Count == 0) return positions;
        // B-1650: a made position keeps naming its test after its duty closed (window left, subject changed, B-1572); only
        // one that still carries its daily duty today, in its plan's subject, prepares it. Not gated on OwesDuty like the
        // bundle half: the rehearsal on a Sunday before the test stays on top.
        var ids = positions.Where(p => IsDailyDuty(p.Cadence)).Select(p => p.PositionId).ToList();
        var made = (await db.PlanPositions.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.SourceKlassenarbeitId != null)
            .Join(db.Klassenarbeiten, p => p.SourceKlassenarbeitId, k => k.Id,
                (p, k) => new { p.Id, k.Status, k.ScheduledDate, k.SubjectId, PlanSubjectId = p.StudyPlan!.SubjectId })
            .Where(x => x.Status == KlassenarbeitStatus.Planned && x.ScheduledDate > day
                        && x.SubjectId != null && x.SubjectId == x.PlanSubjectId)
            .Select(x => x.Id)
            .ToListAsync(ct)).ToHashSet();

        var bundles = await play.ClassTestBundlesInWindowAsync(childId, day, ct);
        var preparing = new HashSet<int>(made);
        if (bundles.Count > 0)
        {
            var subjectOfPlan = planDays.ToDictionary(p => p.Plan.Id, p => p.Plan.SubjectId);
            var owing = positions.Where(p => p.OwesDuty && IsDailyDuty(p.Cadence)).ToList();
            var owingIds = owing.Select(p => p.PositionId).ToList();
            // The played exercise can be a prerequisite on a build path (B-848); the bundle names the target as well.
            var target = await db.PlanPositions.AsNoTracking().Where(p => owingIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.ExerciseId, ct);
            foreach (var p in owing)
                if (subjectOfPlan.GetValueOrDefault(p.PlanId) is { } subjectId && bundles.TryGetValue(subjectId, out var bundle)
                    && (bundle.Contains(p.ExerciseId) || (target.TryGetValue(p.PositionId, out var t) && bundle.Contains(t))))
                    preparing.Add(p.PositionId);
        }
        return preparing.Count == 0 ? positions : positions.OrderBy(p => preparing.Contains(p.PositionId) ? 0 : 1).ToList();
    }

    /// <summary>
    /// The plans that make up a child's day (B-606): active and running on <paramref name="day"/>. Shared with the
    /// at-a-glance view's lean count (B-1635), so both read the same plans.
    /// </summary>
    internal static System.Linq.Expressions.Expression<Func<StudyPlan, bool>> ActiveAndRunning(int childId, DateOnly day) =>
        p => p.ChildId == childId && p.Active && p.StartDate <= day && (p.EndDate == null || p.EndDate >= day);

    /// <summary>
    /// The child's day across every plan that is active and running on <paramref name="day"/> - the one source for the
    /// day's duty, the reward lock (daily chest, bonus training) and the child-facing day view (B-606, decision 6).
    /// <para>
    /// Duty: every goal of every such plan. Rewards: <see cref="RewardObligations"/> over the child's whole day (B-611) -
    /// the daily goals of all plans as soon as any plan has one, else every goal. Plan borders are the father's filing,
    /// not a reward rule: a plan of weekly goals must not lock the chest on a day whose daily goals are all met. The
    /// reward figures (<see cref="ChildDayRollup.RewardGoalsTotal"/> and siblings, B-612) come from the same list, so no
    /// client recounts them. With a single active plan every figure equals that plan's
    /// <see cref="ComputeDayAsync(StudyPlan, DateOnly, CancellationToken)"/>.
    /// </para>
    /// </summary>
    public async Task<ChildDayRollup> ComputeChildDayAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var plans = await db.StudyPlans.AsNoTracking().Include(p => p.Subject)
            .Where(ActiveAndRunning(childId, day))
            .OrderBy(p => p.StartDate).ThenBy(p => p.Id)
            .ToListAsync(ct);

        var planDays = new List<ChildPlanDay>(plans.Count);
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        foreach (var plan in plans)
            planDays.Add(new ChildPlanDay(plan, await ComputeDayAsync(plan, day, dutyDays, ct)));

        var goalsTotal = planDays.Sum(p => p.Overview.GoalsTotal);
        var goalsMet = planDays.Sum(p => p.Overview.GoalsMet);
        var positions = await PreparationFirstAsync(childId, planDays, planDays.SelectMany(p => p.Overview.Positions).ToList(), day, ct);
        var rewardGoals = RewardObligations(positions);
        var rewardsUnlocked = RewardsUnlockedBy(rewardGoals);
        // Once the threshold is reached nothing stands before the chest any more (B-1562): the bonus lock reads this list.
        var rewardOutstanding = rewardsUnlocked ? [] : rewardGoals.Where(s => !s.GoalMet).Select(OutstandingLabel).ToList();
        // Today and this week apart (B-1636): the sum alone read as "daily goal 0 of 15" to the father while his son saw
        // 0 of 11 today and 0 of 4 this week. Counted here once, so neither side recounts. "This week" is every other goal,
        // so both parts add up to the goals of the day by construction, whatever cadence comes next.
        var daily = positions.Where(s => IsDailyDuty(s.Cadence)).ToList();
        var weekly = positions.Where(s => s.Cadence != GoalCadence.None && !IsDailyDuty(s.Cadence)).ToList();

        return new ChildDayRollup(day, planDays,
            goalsTotal > 0 && goalsMet == goalsTotal, goalsTotal, goalsMet,
            planDays.SelectMany(p => p.Overview.Outstanding).ToList(),
            rewardOutstanding,
            rewardsUnlocked,
            positions,
            rewardGoals.Count, rewardGoals.Count(s => s.GoalMet), RewardCadence(rewardGoals), RewardGoalsNeeded(rewardGoals),
            daily.Count, daily.Count(s => s.GoalMet), weekly.Count, weekly.Count(s => s.GoalMet));
    }

    /// <summary>
    /// The overdue cards of the child's day by position (B-220): for each Leitner position with cards due on the day, how
    /// many of them were due before it. Positions without one are left out. Reads the positions of <paramref name="day"/>, so
    /// the queue judges the same list the day view shows.
    /// <para>
    /// Counted among the cards the learn round plays (<see cref="PositionPlayService.DueItemIndicesAsync"/>), so "overdue"
    /// never names a card the round leaves out (scope, pool). Only learnt cards count - a card never met has no due date of
    /// its own and is new, not late, or every fresh position would read "overdue". A remediation (B-635) is left out: its
    /// round plays the open tasks, not the due cards, so a task solved on Monday and due again on Tuesday is no debt.
    /// </para>
    /// </summary>
    public async Task<IReadOnlyDictionary<int, int>> OverdueCardsAsync(ChildDayRollup day, CancellationToken ct)
    {
        var withDue = day.Positions.Where(s => s.UseLeitner && s.DueCount > 0).Select(s => s.PositionId).ToList();
        if (withDue.Count == 0) return new Dictionary<int, int>();
        // One query over the whole day first: most days have no late card at all, and the start page must not pay a second
        // due-card computation per position for nothing.
        var late = (await db.PositionItemProgress.AsNoTracking()
                .Where(p => withDue.Contains(p.PlanPositionId) && p.IntroducedAt != null && p.DueOn < day.Day)
                .Select(p => new { p.PlanPositionId, p.ExerciseId, p.ItemIndex })
                .ToListAsync(ct))
            .ToLookup(p => p.PlanPositionId);
        if (late.Count == 0) return new Dictionary<int, int>();

        var overdue = new Dictionary<int, int>();
        foreach (var planDay in day.Plans.Where(p => p.Overview.Positions.Any(s => late.Contains(s.PositionId))))
            foreach (var pos in (await LoadPositionsAsync(planDay.Plan.Id, ct)).Where(p => late.Contains(p.Id) && !p.Remediation))
            {
                var played = PositionPlayService.PlayedExerciseId(pos, day.Day);
                var candidates = late[pos.Id].Where(p => p.ExerciseId == played).Select(p => p.ItemIndex).ToHashSet();
                if (candidates.Count == 0) continue;
                var count = (await play.DueItemIndicesAsync(pos, day.Day, ct: ct)).Count(candidates.Contains);
                if (count > 0) overdue[pos.Id] = count;
            }
        return overdue;
    }

    /// <summary>
    /// Is a day complete for the child's streak (B-606, decision 6)? At least one plan with a duty that day met it,
    /// and no plan that was switched on that day (<see cref="ActiveOn"/>) left a duty of that day open. A plan switched off
    /// since, or switched on only later, counts in the child's favour only - the same fairness the penalty applies
    /// (<see cref="PlanDueForPeriod"/>): a chapter change or a switch back on must not break the streak backwards.
    /// </summary>
    private static bool IsCompleteDay(IEnumerable<PlanDutyState> plansOfDay)
    {
        var withDuty = plansOfDay.Where(p => p.HasDuty).ToList();
        return withDuty.Any(p => p.Done) && !withDuty.Any(p => p.Active && !p.Done);
    }

    /// <summary>
    /// The day's duty for the supervisor's timeline (B-558): <see cref="IsCompleteDay"/>, or <c>null</c> when no plan
    /// carries a duty that may count - an open duty of a plan switched off since is no duty of the day, so a never used
    /// draft neither breaks nor fulfils a period.
    /// </summary>
    internal static bool? TimelineDutyDone(IReadOnlyCollection<PlanDutyState> plansOfDay) =>
        plansOfDay.Any(p => p.HasDuty && (p.Active || p.Done)) ? IsCompleteDay(plansOfDay) : null;

    /// <summary>One plan's duty on one day, as far as the streak and the timeline need it.</summary>
    internal readonly record struct PlanDutyState(bool Active, bool HasDuty, bool Done);

    /// <summary>
    /// The duty part of <see cref="ComputeDayAsync(StudyPlan, DateOnly, CancellationToken)"/> alone
    /// (<see cref="DayOverview.DutyDone"/> and whether there is a duty at all), stopping at the first open goal. A streak runs this once per plan and day, so it must not pay for
    /// the pool and due counts the day view shows.
    /// <para>
    /// Not filtered by <see cref="InDayView"/> like the day view (B-1639, decided: the streak counts it): a day planner's task for a
    /// remediation finished before that day is shown as no goal but counts as a met duty here. Only a back-dated
    /// <c>CompletedOn</c> makes that shape, and it favours the child.
    /// </para>
    /// </summary>
    private async Task<PlanDutyState> DutyStateAsync(StudyPlan plan, IReadOnlyList<PlanPosition> positions, DateOnly day,
        ChildDutyDays dutyDays, CancellationToken ct)
    {
        var active = ActiveOn(plan, day);
        var obligations = positions.Select(p => (Pos: p, Cadence: CadenceOn(p, day, dutyDays)))
            .Where(o => o.Cadence != GoalCadence.None).ToList();
        if (obligations.Count == 0) return new PlanDutyState(active, false, false);
        foreach (var (pos, cadence) in obligations)
            if (!await IsGoalMetInAsync(pos, plan, day, cadence, ct))
                return new PlanDutyState(active, true, false);
        return new PlanDutyState(active, true, true);
    }

    /// <summary>
    /// One plan's goal counts on one day, as far as the timeline needs them (B-1635). <c>DailyTotal</c>/<c>DailyMet</c> are the
    /// part due today (<see cref="IsDailyDuty"/>); the rest of <c>GoalsTotal</c>/<c>GoalsMet</c> is this week's (B-1640).
    /// <c>DailyPenaltyOpen</c>/<c>WeeklyPenaltyOpen</c> sum the prices of the open goals that owe their duty, as the child's day
    /// view shows them (<see cref="PriceOn"/>, <see cref="OwesDutyOn"/>; B-592).
    /// </summary>
    internal readonly record struct PlanDayGoals(int GoalsTotal, int GoalsMet, bool DutyDone, int DailyTotal, int DailyMet,
        int DailyPenaltyOpen, int WeeklyPenaltyOpen);

    /// <summary>
    /// The counts of <see cref="ComputeDayAsync(StudyPlan, DateOnly, ChildDutyDays, CancellationToken)"/> alone
    /// (<see cref="DayOverview.GoalsTotal"/>, <see cref="DayOverview.GoalsMet"/>, <see cref="DayOverview.DutyDone"/>), from the
    /// same rules. A look back over a week runs this once per plan and day: the pool, due cards and open progress the day view
    /// shows cost the most and tell the timeline nothing. Unlike <see cref="DutyStateAsync"/> it counts every goal instead of
    /// stopping at the first open one. <paramref name="positions"/> come from <see cref="LoadPositionsAsync"/>, once per plan.
    /// </summary>
    internal async Task<PlanDayGoals> DayGoalsAsync(StudyPlan plan, IReadOnlyList<PlanPosition> positions, DateOnly day,
        ChildDutyDays dutyDays, CancellationToken ct)
    {
        int total = 0, met = 0, dailyTotal = 0, dailyMet = 0, dailyPenalty = 0, weeklyPenalty = 0;
        foreach (var pos in positions.Where(p => InDayView(p, day)))
        {
            var cadence = CadenceOn(pos, day, dutyDays);
            if (cadence == GoalCadence.None) continue;
            var isMet = await IsGoalMetInAsync(pos, plan, day, cadence, ct);
            total++;
            if (isMet) met++;
            var price = !isMet && OwesDutyOn(pos, plan, cadence, day, dutyDays) ? PriceOn(pos, cadence, day, dutyDays) : 0;
            if (!IsDailyDuty(cadence))
            {
                weeklyPenalty += price;
                continue;
            }
            dailyTotal++;
            if (isMet) dailyMet++;
            dailyPenalty += price;
        }
        return new PlanDayGoals(total, met, total > 0 && met == total, dailyTotal, dailyMet, dailyPenalty, weeklyPenalty);
    }

    /// <summary>
    /// <see cref="PointsAwardedAsync"/> for every plan and day of a window in one query (B-1635), keyed by plan and booking day.
    /// </summary>
    internal async Task<Dictionary<(int PlanId, DateOnly Day), int>> PointsAwardedByDayAsync(IReadOnlyCollection<int> planIds,
        DateOnly from, DateOnly to, CancellationToken ct) =>
        (await db.PositionGoalRewards.AsNoTracking()
            .Where(r => planIds.Contains(r.PlanPosition!.StudyPlanId) && r.Day >= from && r.Day <= to)
            .GroupBy(r => new { r.PlanPosition!.StudyPlanId, r.Day })
            .Select(g => new { g.Key.StudyPlanId, g.Key.Day, Points = g.Sum(r => r.Points) })
            .ToListAsync(ct))
        .ToDictionary(x => (x.StudyPlanId, x.Day), x => x.Points);

    /// <summary>
    /// The child's streak (B-606): consecutive complete days (<see cref="IsCompleteDay"/>) up to and including
    /// <paramref name="today"/>, walked backward over all of the child's plans and stopped at the first incomplete day or
    /// after <paramref name="maxDays"/>. Active plans are judged first, so an open active duty stops the day without
    /// reading the inactive ones. A day without duty (Sunday, a pause - <see cref="DutyCalendar"/>, B-731) is stepped over:
    /// it neither counts nor breaks the streak, also when the child learnt on it.
    /// </summary>
    public async Task<int> ChildStreakAsync(int childId, DateOnly today, int maxDays, CancellationToken ct)
    {
        var plans = await db.StudyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.StartDate <= today)
            .OrderByDescending(p => p.Active).ThenBy(p => p.Id)
            .ToListAsync(ct);
        if (plans.Count == 0) return 0;

        var positions = new Dictionary<int, List<PlanPosition>>();
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var firstDay = plans.Min(p => p.StartDate);
        // A day a streak shield covered (B-594) steps over like a pause: it neither counts nor ends the streak.
        var shielded = (await db.StreakShields.AsNoTracking()
            .Where(x => x.ChildId == childId && x.UsedOnDay != null)
            .Select(x => x.UsedOnDay!.Value).ToListAsync(ct)).ToHashSet();
        var streak = 0;
        for (var day = today; streak < maxDays && day >= firstDay; day = day.AddDays(-1))
        {
            // A Sunday, a pause and a day judged by tasks that holds none (no plan made) neither count nor break (B-1036).
            if (!dutyDays.DayOwesDuty(day)) continue;
            var states = new List<PlanDutyState>();
            foreach (var plan in plans.Where(p => p.StartDate <= day && (p.EndDate == null || p.EndDate >= day)))
            {
                if (!positions.TryGetValue(plan.Id, out var list))
                    positions[plan.Id] = list = await LoadPositionsAsync(plan.Id, ct);
                var state = await DutyStateAsync(plan, list, day, dutyDays, ct);
                states.Add(state);
                // An open duty of an active plan already decides the day; an inactive one can only add to it.
                if (state is { Active: true, HasDuty: true, Done: false }) break;
            }
            if (!IsCompleteDay(states))
            {
                if (shielded.Contains(day)) continue;
                break;
            }
            streak++;
        }
        return streak;
    }

    /// <summary>Gem price of a streak shield (B-594); a first guess to be set after a gem measurement.</summary>
    public const int StreakShieldGemPrice = 15;

    /// <summary>
    /// Lets a ready streak shield (B-594) cover the last duty day before <paramref name="today"/> when that day was missed
    /// while a streak ran into it. Idempotent: a covered day is never covered twice, and without a running streak the shield
    /// is kept. Lazy like the penalties (there is no scheduler): the child's day view calls it before counting the streak.
    /// Returns the covered day, or <c>null</c> when nothing was covered.
    /// </summary>
    public async Task<DateOnly?> ConsumeStreakShieldAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var shield = await db.StreakShields.Where(x => x.ChildId == childId && x.UsedOnDay == null)
            .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (shield is null) return null;

        var dutyDays = await calendar.ForChildAsync(childId, ct);
        DateOnly? missed = null;
        for (var d = today.AddDays(-1); d >= today.AddDays(-7); d = d.AddDays(-1))
            if (dutyDays.DayOwesDuty(d)) { missed = d; break; }
        if (missed is not { } day) return null;

        // Complete day: nothing to cover. Otherwise a streak must have run into it - a shield is no use on an empty record.
        if (await ChildStreakAsync(childId, day, 1, ct) > 0) return null;
        if (await ChildStreakAsync(childId, day.AddDays(-1), 1, ct) == 0) return null;
        if (await db.StreakShields.AnyAsync(x => x.ChildId == childId && x.UsedOnDay == day, ct)) return null;

        shield.UsedOnDay = day;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return null; }
        return day;
    }

    /// <summary>
    /// Every complete day (<see cref="IsCompleteDay"/>) of the child up to and including <paramref name="until"/>, over
    /// the whole runtime of all its plans - the day count and streak behind missions and achievements.
    /// </summary>
    public async Task<IReadOnlySet<DateOnly>> CompleteChildDaysAsync(int childId, DateOnly until, CancellationToken ct)
    {
        var plans = await db.StudyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.StartDate <= until)
            .ToListAsync(ct);

        var byDay = new Dictionary<DateOnly, List<PlanDutyState>>();
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        foreach (var plan in plans)
        {
            var positions = await LoadPositionsAsync(plan.Id, ct);
            for (var d = plan.StartDate; (plan.EndDate is null || d <= plan.EndDate) && d <= until; d = d.AddDays(1))
            {
                if (!byDay.TryGetValue(d, out var states)) byDay[d] = states = [];
                states.Add(await DutyStateAsync(plan, positions, d, dutyDays, ct));
            }
        }
        return byDay.Where(kv => IsCompleteDay(kv.Value)).Select(kv => kv.Key).ToHashSet();
    }

    /// <summary>
    /// Evaluates the day and credits the goal points once for every position with a reached goal
    /// (idempotent per period via <see cref="PositionGoalReward"/>). Returns nothing: the hand-in path never reads a day
    /// view here, and whoever needs one afterwards calls <see cref="ComputeDayAsync(StudyPlan, DateOnly, CancellationToken)"/> (B-609).
    /// <para>
    /// The existence check below is only the fast pre-check; the <b>guarantee</b> lives in the unique index on
    /// <c>(PlanPositionId, Cadence, PeriodStart)</c> - per cadence only, see <see cref="SamePeriodCadences"/>. Exactly as with the penalty
    /// (<see cref="SettleClosedPeriodsAsync"/>), the concurrent loser must not break on this.
    /// </para>
    /// </summary>
    public async Task EvaluateAndAwardAsync(StudyPlan plan, DateOnly day, CancellationToken ct = default)
    {
        var positions = await LoadPositionsAsync(plan.Id, ct);
        var now = time.GetUtcNow().UtcDateTime;
        var dutyDays = await calendar.ForChildAsync(plan.ChildId, ct);
        foreach (var pos in positions) await AddGoalRewardIfDueAsync(pos, plan, day, now, dutyDays, ct);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two simultaneous goal completions of the same period (a double tap on "submit", two open tabs, a
            // React StrictMode double call) both pass the existence check and the loser runs into the unique
            // index. Nothing is open in domain terms: the reward is there, it is once per period, and the amount
            // is the same - the conflict here always means "already booked". Rethrowing would only turn a
            // successful completion into a 500. Detach it so that a later SaveChanges of the same request does
            // not stumble over it again; whatever reads the day afterwards reads it fresh from the database.
            db.ChangeTracker.Clear();
        }
        await StampDoneTasksAsync(plan, positions, day, ct);
    }

    /// <summary>
    /// Stamps <see cref="DailyTask.DoneAt"/> on the day's tasks of this plan whose goal is met (B-1037) - the same rule the day view
    /// and the streak read for a task. Every mode: a shadow plan shows the supervisor which tasks the child met. A stamp is never
    /// taken back; the settlement reads it before it judges the goal again.
    /// </summary>
    private async Task StampDoneTasksAsync(StudyPlan plan, IReadOnlyList<PlanPosition> positions, DateOnly day, CancellationToken ct)
    {
        var ids = positions.Select(p => p.Id).ToList();
        var open = await db.DailyTasks
            .Where(t => t.DailyPlan!.ChildId == plan.ChildId && t.DailyPlan.Day == day && t.DoneAt == null && t.StruckAt == null
                && t.PlanPositionId != null && ids.Contains(t.PlanPositionId.Value))
            .ToListAsync(ct);
        if (open.Count == 0) return;
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var task in open)
        {
            var pos = positions.First(p => p.Id == task.PlanPositionId);
            if (await IsGoalMetInAsync(pos, plan, day, TaskCadence(pos, day), ct)) task.DoneAt = now;
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Adds the goal reward of the position's period around <paramref name="day"/> when the goal is met there and the
    /// period is not paid yet - unsaved; the caller saves and handles the unique index (see
    /// <see cref="EvaluateAndAwardAsync"/>). Also the path a confirmed correction books a missing reward through (B-768).
    /// </summary>
    /// <returns>Whether a reward was added.</returns>
    public async Task<bool> AddGoalRewardIfDueAsync(PlanPosition pos, StudyPlan plan, DateOnly day, DateTime now,
        CancellationToken ct) =>
        await AddGoalRewardIfDueAsync(pos, plan, day, now, await calendar.ForChildAsync(plan.ChildId, ct), ct);

    private async Task<bool> AddGoalRewardIfDueAsync(PlanPosition pos, StudyPlan plan, DateOnly day, DateTime now,
        ChildDutyDays dutyDays, CancellationToken ct)
    {
        // The cadence of that day, not today's (B-659): a weekly goal freed after it paid must find its own week's row. On a
        // day judged by the planner's tasks only a task pays, as a daily goal (B-680, decision 6). Not CadenceOn: a reward
        // before the duty began goes in the child's favour (B-613).
        var cadence = dutyDays.TaskPositionsOn(day) is { } tasks ? TaskCadence(pos, day, tasks)
            : HasDutyOn(pos, day) ? DutyCadenceOn(pos, day)
            : GoalCadence.None;
        if (cadence == GoalCadence.None || pos.PointsGoalMet <= 0 || !await IsGoalMetInAsync(pos, plan, day, cadence, ct))
            return false;
        var periodStart = PeriodStart(cadence, day);
        // B-1039, decision 2: a week touched by a day judged by tasks pays no goal by the position - its task days paid as daily
        // goals already, and the round of such a day would pay the week a second time after switching back. Symmetric to the
        // penalty, which skips such a week too (SettleClosedPeriodsAsync).
        if (dutyDays.TaskPositionsOn(day) is null && cadence == GoalCadence.Weekly
            && dutyDays.JudgedByTasks(periodStart, periodStart.AddDays(6)))
            return false;
        var samePeriod = SamePeriodCadences(cadence);
        if (await db.PositionGoalRewards.AnyAsync(r => r.PlanPositionId == pos.Id
                && samePeriod.Contains(r.Cadence) && r.PeriodStart == periodStart, ct))
            return false;

        db.PositionGoalRewards.Add(new PositionGoalReward
        {
            PlanPositionId = pos.Id,
            Cadence = cadence,
            PeriodStart = periodStart,
            Day = day,
            Points = pos.PointsGoalMet,
            AwardedAt = now,
        });
        db.ChildPointsEntries.Add(new ChildPointsEntry
        {
            ChildId = plan.ChildId,
            Kind = PointKind.Goal,
            Amount = pos.PointsGoalMet,
            Reason = $"[{plan.Title} · {pos.Exercise?.Title}] {(cadence == GoalCadence.Weekly ? "Wochenziel" : "Tagesziel")} erreicht",
            CreatedAt = now,
        });
        return true;
    }

    /// <summary>
    /// The penalty booked for the position's task on <paramref name="day"/> and not taken back yet, or <c>null</c> (B-1037) - the
    /// task counterpart of <see cref="OpenPenaltyAroundAsync"/>.
    /// </summary>
    public Task<DailyTaskPenalty?> OpenTaskPenaltyAsync(int positionId, DateOnly day, CancellationToken ct) =>
        db.DailyTaskPenalties.Include(p => p.DailyTask).FirstOrDefaultAsync(p => p.RefundedAt == null && p.DailyTask!.PlanPositionId == positionId
            && p.DailyTask.DailyPlan!.Day == day, ct);

    /// <summary>Is the position's task met on <paramref name="day"/> - the rule the settlement charges by (B-1037)?</summary>
    public Task<bool> IsTaskMetAsync(PlanPosition pos, StudyPlan plan, DateOnly day, CancellationToken ct) =>
        IsGoalMetInAsync(pos, plan, day, TaskCadence(pos, day), ct);

    /// <summary>
    /// The penalty booked for the position's period around <paramref name="day"/> and not taken back yet, whatever the
    /// cadence was when it was booked (a daily row for the day, a weekly row for its week), or <c>null</c> (B-768).
    /// </summary>
    public Task<PositionGoalPenalty?> OpenPenaltyAroundAsync(int positionId, DateOnly day, CancellationToken ct)
    {
        var monday = WeekMonday(day);
        return db.PositionGoalPenalties.FirstOrDefaultAsync(p => p.PlanPositionId == positionId && p.RefundedAt == null
            && (p.Cadence == GoalCadence.Weekly ? p.PeriodStart == monday : p.PeriodStart == day), ct);
    }

    /// <summary>
    /// Finishes a remediation once its last task is done (B-636): stamps <see cref="PlanPosition.CompletedOn"/> and, on a
    /// position "daily, until done", books the <see cref="PlanPosition.CompletionBonus"/> exactly once. Called after the
    /// answer that marked a task done was saved, so the count reads the task just finished. The unique index on
    /// <see cref="PositionCompletionBonus"/> is the guarantee for the bonus; the null check on <c>CompletedOn</c> is only the
    /// fast path. Without a bonus two racing answers both stamp the same day, which is harmless. The end is final: tasks
    /// added to the pool later do not reopen the duty (the father assigns a new position for them).
    /// </summary>
    /// <returns>The coins booked now (0 = not finished yet, already finished, or no bonus).</returns>
    public async Task<int> CompleteRemediationIfDoneAsync(PlanPosition pos, StudyPlan plan, DateOnly day,
        CancellationToken ct)
    {
        if (!pos.Remediation || pos.CompletedOn is not null || await LastTaskDoneOnAsync(pos, day, ct) is null) return 0;

        pos.CompletedOn = day;
        var bonus = pos.Cadence == GoalCadence.UntilDone ? pos.CompletionBonus : 0;
        if (bonus > 0)
        {
            var now = time.GetUtcNow().UtcDateTime;
            db.PositionCompletionBonuses.Add(new PositionCompletionBonus
            {
                PlanPositionId = pos.Id,
                Day = day,
                Points = bonus,
                AwardedAt = now,
            });
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = plan.ChildId,
                Kind = PointKind.RemediationBonus,
                Amount = bonus,
                Reason = $"[{plan.Title} · {pos.Exercise?.Title}] Nacharbeit geschafft",
                CreatedAt = now,
            });
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two final answers raced and the loser hit the unique index: the bonus is booked once already.
            db.ChangeTracker.Clear();
            return 0;
        }
        return bonus;
    }

    /// <summary>
    /// The day the last remediation task was done, or <c>null</c> while one is open (or the pool is empty) - the one
    /// count behind the finish of an answer and the stamp of a switch.
    /// </summary>
    private async Task<DateOnly?> LastTaskDoneOnAsync(PlanPosition pos, DateOnly day, CancellationToken ct)
    {
        var total = play.PoolSize(pos, day, (await play.ItemsOfAsync(pos, day, ct: ct)).Count);
        if (total == 0) return null;
        var exerciseId = PositionPlayService.PlayedExerciseId(pos, day);
        var doneDays = await db.PositionItemProgress.AsNoTracking()
            .Where(p => p.PlanPositionId == pos.Id && p.ExerciseId == exerciseId && p.RemediationDoneAt != null
                && p.ItemIndex < total)
            .Select(p => p.RemediationDoneAt!.Value)
            .ToListAsync(ct);
        return doneDays.Count < total ? null : doneDays.Max();
    }

    /// <summary>
    /// Stamps the end of a remediation "daily, until done" whose tasks are all done without an answer having finished it
    /// (B-636): done before the switch to "until done", or the pool shrank past the last open task. No answer is left to
    /// finish it, so without the stamp the duty would charge its penalty forever. No bonus - neither the father's switch nor
    /// a shrunk pool is the child's achievement. Does not save; the caller's save carries it.
    /// </summary>
    public async Task StampFinishedRemediationAsync(PlanPosition pos, DateOnly day, CancellationToken ct)
    {
        if (pos is { Remediation: true, Cadence: GoalCadence.UntilDone, CompletedOn: null })
            pos.CompletedOn = await LastTaskDoneOnAsync(pos, day, ct);
    }

    // ---- Penalty for not learning (lazy settlement) ---- ----

    /// <summary>Was the plan due in the period [<paramref name="from"/>,<paramref name="to"/>]? (fairness).</summary>
    /// <remarks>
    /// Overlap variant of the anti-cheating rule <c>PlanPlayableForChild</c>: no penalty if the plan is
    /// inactive or the period doesn't fall within its runtime at all. This avoids punishing days on which
    /// the supervisor had the plan turned off, or which fell outside the date window where learning wasn't allowed at all.
    /// A plan switched back on (B-613) owes only periods that lie wholly after the switch (<see cref="StudyPlan.ActivatedAt"/>):
    /// the child could not play it before. A plan on since its start keeps the overlap rule, so its first partial week
    /// stays due as before.
    /// </remarks>
    internal static bool PlanDueForPeriod(StudyPlan plan, DateOnly from, DateOnly to) =>
        plan.Active && (plan.ActivatedAt <= plan.StartDate || from >= plan.ActivatedAt)
        && (plan.EndDate is null || from <= plan.EndDate) && to >= plan.StartDate;

    /// <summary>
    /// All already <b>closed</b> periods of a cadence within the window [<paramref name="windowStart"/>, today).
    /// <c>From</c> is at the same time the period start of the booking – the very value that
    /// <see cref="PeriodStart"/> returns for a day <i>inside</i> the period.
    /// </summary>
    private static IEnumerable<(DateOnly From, DateOnly To)> ClosedPeriods(
        GoalCadence cadence, DateOnly windowStart, DateOnly today)
    {
        if (cadence == GoalCadence.Weekly)
        {
            // Only fully closed weeks (Sunday < today); the start is the week's Monday as with the reward.
            for (var monday = WeekMonday(windowStart); monday.AddDays(6) < today; monday = monday.AddDays(7))
                yield return (monday, monday.AddDays(6));
        }
        else
        {
            for (var d = windowStart; d < today; d = d.AddDays(1))
                yield return (d, d);
        }
    }

    /// <summary>
    /// The day the position becomes due for the first time: <c>max(</c><see cref="DutyBegins"/><c>, plan.StartDate)</c>
    /// (B-432, B-613). CreatedAt is stored in UTC; its day is the learning day it falls on (B-730).
    /// </summary>
    private DateOnly FirstDueDay(PlanPosition pos, StudyPlan plan)
    {
        var begins = DutyBegins(pos);
        return begins > plan.StartDate ? begins : plan.StartDate;
    }

    /// <summary>
    /// Is the missed <paramref name="day"/> the position's introduction day, and did the child introduce that day's
    /// portion (B-432)? On that day every item is new: the child meets them in round 1 and would have to pass a test about
    /// words seen minutes ago. Doing what the day sensibly asks - introducing - must not cost coins.
    /// <para>
    /// The rule only spares the penalty; it does NOT count as goal met (no reward, no daily box, the overview keeps the
    /// goal open), which is why it lives here and not in <see cref="IsGoalMetAsync"/>: introducing deliberately earns
    /// nothing. The introduction day is the first day the position owes anything: its first due day,
    /// <c>max(learning day of CreatedAt, plan.StartDate)</c>, or the child's first play day in the plan when that is later
    /// (B-535 - before it nothing is settled, so a fixed earlier day would never be spared) - moved on to the first duty
    /// day from there (B-1021): a Sunday or a paused day is never settled, so an exception resting on it would be lost, and
    /// the portion counts what was introduced from the first due day up to the introduction day, so words met on the free
    /// Sunday still count. Both are fixed once reached, so skipping cannot push the exception to tomorrow. Daily cadence
    /// only - a weekly goal leaves days to practise. The portion is the whole pool, or <c>min(dose, pool)</c> under a daily dose (whose positions
    /// introduce every day, hence the fixed day). A position without an introducible pool keeps the old rule. Already
    /// booked penalties stay: this check only runs for periods not yet settled.
    /// </para>
    /// </summary>
    private async Task<bool> IsIntroductionDaySparedAsync(PlanPosition pos, StudyPlan plan, DateOnly firstPlay,
        DateOnly day, ChildDutyDays dutyDays, CancellationToken ct)
    {
        if (pos.Cadence != GoalCadence.Daily) return false;
        var firstDue = FirstDueDay(pos, plan);
        var introductionDay = firstPlay > firstDue ? firstPlay : firstDue;
        // Bounded by the settled day: past it the answer is "not this day" anyway, however long a pause runs.
        while (introductionDay < day && !dutyDays.IsDutyDay(introductionDay)) introductionDay = introductionDay.AddDays(1);
        if (day != introductionDay) return false;

        var pool = play.PoolSize(pos, day, (await play.ItemsOfAsync(pos, day, ct: ct)).Count);
        if (pool == 0) return false;
        // The stored dose: this old settlement never judges a day of an enforced task (B-1036), so no task dose applies.
        var portion = PositionPlayService.DoseInForce(pos, registry, day, taskNewWords: null) is { } dose ? Math.Min(dose, pool) : pool;
        var exerciseId = PositionPlayService.PlayedExerciseId(pos, day);
        var introduced = await db.PositionItemProgress.CountAsync(
            p => p.PlanPositionId == pos.Id && p.ExerciseId == exerciseId
                && p.IntroducedAt >= firstDue && p.IntroducedAt <= introductionDay, ct);
        return introduced >= portion;
    }

    /// <summary>
    /// Recalculates all <b>closed</b> mandatory periods for a child and books the coin penalty
    /// (<see cref="PlanPosition.PenaltyCoins"/>) once for every period <b>missed</b> (goal not reached),
    /// as a negative <see cref="PointKind.GoalPenalty"/> ledger entry. The "penalty" against not learning.
    /// It runs lazily at login and the shop purchase, and for an enforced child also from the day
    /// planner's timer (B-1037); it is
    /// <b>idempotent</b> via the unique index (<see cref="PositionGoalPenalty"/>) and the existence
    /// checks – triggering it multiple times doesn't double it. Debt is allowed: the coin balance may go
    /// negative (no clamp).
    /// </summary>
    /// <returns>Sum of the coins deducted in this run (0 = nothing due).</returns>
    public async Task<int> SettleClosedPeriodsAsync(int childId, DateOnly today, CancellationToken ct = default)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is null) return 0;
        var now = time.GetUtcNow().UtcDateTime;
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var appliedCoins = await AddMissedTaskPenaltiesAsync(child, today, dutyDays, now, ct);
        var changed = appliedCoins > 0;

        // Only punishable positions: a real obligation (daily/weekly) with a penalty set, from the child's plans. The raw
        // cadence on purpose, not DutyCadenceOn (decision 5 of B-659): freeing a duty waives its unsettled periods.
        var positions = await db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites)
            .Include(p => p.StudyPlan)
            .Where(p => p.StudyPlan!.ChildId == childId && p.Cadence != GoalCadence.None && p.PenaltyCoins > 0)
            .ToListAsync(ct);

        var lookbackFloor = today.AddDays(-MaxSettleLookbackDays);
        var firstPlayDays = await FirstPlayDaysAsync(positions.Select(p => p.StudyPlanId).Distinct().ToList(), ct);

        foreach (var pos in positions)
        {
            var plan = pos.StudyPlan!;
            // B-535: the penalty starts with the child's first play in this plan - a plan set up days before the child
            // ever opens it must not greet the child with a batch of deductions. From then on every position counts,
            // also one never opened, or skipping a position would be the way out of its duty.
            if (!firstPlayDays.TryGetValue(plan.Id, out var firstPlay)) continue;
            // B-432: a position owes nothing for days before it existed - settlement starts at its first due day.
            // Penalties already booked for such days stay (no retroactive rewrite of the ledger).
            var firstDue = FirstDueDay(pos, plan);
            var windowStart = new[] { firstDue, firstPlay, lookbackFloor }.Max();

            var cadence = pos.Cadence;
            var samePeriod = SamePeriodCadences(cadence);
            foreach (var (from, to) in ClosedPeriods(cadence, windowStart, today))
            {
                if (!PlanDueForPeriod(plan, from, to)) continue;
                // A day judged by the planner's tasks is settled per task, not per position (B-1036, B-1037): no parallel model. A
                // week touching such a day owes nothing by the position - like a week touched by a pause (B-731).
                if (dutyDays.JudgedByTasks(from, to)) continue;
                // B-731: Sunday and a pause owe nothing; a week owes its goal unless a pause touches it.
                if (!dutyDays.OwesDuty(from, to)) continue;
                // A duty with an end while its cadence stays (B-752: the preparation before a class test ends the day before
                // the test) owes nothing after that end - also for days settled only later. A freed duty never gets here.
                // A period the end cuts short owes nothing either (B-1694 decision 2): the week of a weekly goal whose test
                // falls on its Wednesday costs no penalty, like a switch back mid-week (B-1039).
                if (pos.DutyUntil is { } until && to > until) continue;
                // Goal rewarded (reached) in the period, or already punished - also under the other daily cadence
                // (B-666)? → nothing to catch up on.
                if (await db.PositionGoalRewards.AnyAsync(r => r.PlanPositionId == pos.Id
                        && samePeriod.Contains(r.Cadence) && r.PeriodStart == from, ct)) continue;
                if (await db.PositionGoalPenalties.AnyAsync(r => r.PlanPositionId == pos.Id
                        && samePeriod.Contains(r.Cadence) && r.PeriodStart == from, ct)) continue;
                // Safeguard against a race with the reward path (PointsGoalMet == 0 books no reward, yet the
                // goal can still be met): punish only when the period was actually missed.
                if (await IsGoalMetAsync(pos, plan, to, ct)) continue;
                // Spared, not met: no penalty, but no reward either - the reward path never sees this rule (B-432).
                if (await IsIntroductionDaySparedAsync(pos, plan, firstPlay, from, dutyDays, ct)) continue;

                db.PositionGoalPenalties.Add(new PositionGoalPenalty
                {
                    PlanPositionId = pos.Id,
                    Cadence = cadence,
                    PeriodStart = from,
                    Day = to,
                    Points = pos.PenaltyCoins,
                    AppliedAt = now,
                });
                db.ChildPointsEntries.Add(new ChildPointsEntry
                {
                    ChildId = childId,
                    Kind = PointKind.GoalPenalty,
                    Amount = -pos.PenaltyCoins,
                    Reason = $"[{plan.Title} · {pos.Exercise?.Title}] {MissedPeriodLabel(cadence, from, to)} gerissen",
                    CreatedAt = now,
                });
                appliedCoins += pos.PenaltyCoins;
                changed = true;
            }
        }

        if (!changed) return 0;

        // Wallet invariant: every debiting path bumps the serialization point of the shared balance, so that a
        // purchase/penalty running in parallel cannot bypass the funds check twice.
        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A parallel settlement hit the unique index or the child concurrency token - benign: the penalty is
            // already there (or is picked up idempotently on the next run). Do not rethrow as an error.
            db.ChangeTracker.Clear();
            return 0;
        }
        return appliedCoins;
    }

    /// <summary>
    /// Make-good (B-594): a child that meets the <b>whole duty of today</b> gets half (rounded down, per penalty) of the penalties
    /// booked for <b>yesterday</b> back, once per penalty (<c>MadeGoodAt</c>). Nothing is caught up for an old day - the lever hangs
    /// on today's own learning, so "foreign days only the father" stays true - and only the day right before counts, so a run of
    /// penalties cannot be cleared at once. A penalty already taken back in full (<c>RefundedAt</c>) is left alone. Booked as a
    /// positive <see cref="PointKind.GoalPenalty"/> entry, which is no earned coin; credits need no funds check, the stamp is bumped anyway.
    /// </summary>
    /// <param name="childId">The child.</param>
    /// <param name="today">The child's learning day.</param>
    /// <param name="dutyDone">Today's duty is met and there was a goal (<c>ChildDay.DutyDone</c> with <c>GoalsTotal &gt; 0</c>).</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The coins given back today so far - also by an earlier call of the same day, so the child still sees them.</returns>
    public async Task<int> MakeGoodAsync(int childId, DateOnly today, bool dutyDone, CancellationToken ct)
    {
        if (dutyDone)
        {
            var yesterday = today.AddDays(-1);
            var now = time.GetUtcNow().UtcDateTime;
            var positionRows = await db.PositionGoalPenalties.Include(p => p.PlanPosition).ThenInclude(p => p!.Exercise)
                .Where(p => p.PlanPosition!.StudyPlan!.ChildId == childId && p.Day == yesterday && p.RefundedAt == null
                    && p.MadeGoodAt == null && p.Points >= 2)
                .ToListAsync(ct);
            var taskRows = await db.DailyTaskPenalties.Include(p => p.DailyTask)
                .Where(p => p.DailyTask!.DailyPlan!.ChildId == childId && p.DailyTask.DailyPlan.Day == yesterday && p.RefundedAt == null
                    && p.MadeGoodAt == null && p.Points >= 2)
                .ToListAsync(ct);
            if (positionRows.Count + taskRows.Count > 0)
            {
                foreach (var row in positionRows)
                {
                    row.MadeGoodAt = now;
                    db.ChildPointsEntries.Add(MakeGoodEntry(childId, row.Points / 2, row.PlanPosition?.Exercise?.Title ?? "", now));
                }
                foreach (var row in taskRows)
                {
                    row.MadeGoodAt = now;
                    db.ChildPointsEntries.Add(MakeGoodEntry(childId, row.Points / 2, row.DailyTask?.ExerciseTitle ?? "", now));
                }
                // The shared wallet's serialization point: a credit does not need it, but a parallel purchase must read the new balance.
                var child = await db.Children.FirstAsync(c => c.Id == childId, ct);
                child.ConcurrencyStamp = Guid.NewGuid();
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (DbUpdateException)
                {
                    // A parallel read made it good first - benign, the rows carry the mark.
                    db.ChangeTracker.Clear();
                }
            }
        }

        return await MadeGoodOfDayAsync(childId, today, ct);
    }

    /// <summary>The day a streak shield covered within the week before <paramref name="day"/> (B-594), for the father's overview; null when none did.</summary>
    public async Task<DateOnly?> ShieldCoveredDayAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var from = day.AddDays(-7);
        return await db.StreakShields.AsNoTracking()
            .Where(s => s.ChildId == childId && s.UsedOnDay >= from && s.UsedOnDay < day)
            .OrderByDescending(s => s.UsedOnDay).Select(s => s.UsedOnDay).FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// What was credited back on a learning day (B-594), read from the marks of the penalty rows - no booking. The child's day view and the
    /// father's overview share it, so both read one number.
    /// </summary>
    public async Task<int> MadeGoodOfDayAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var dayStart = learningDay.StartUtc(day);
        var dayEnd = learningDay.StartUtc(day.AddDays(1));
        var madeToday = await db.PositionGoalPenalties.AsNoTracking()
            .Where(p => p.PlanPosition!.StudyPlan!.ChildId == childId && p.MadeGoodAt >= dayStart && p.MadeGoodAt < dayEnd)
            .Select(p => p.Points / 2).ToListAsync(ct);
        var madeTaskToday = await db.DailyTaskPenalties.AsNoTracking()
            .Where(p => p.DailyTask!.DailyPlan!.ChildId == childId && p.MadeGoodAt >= dayStart && p.MadeGoodAt < dayEnd)
            .Select(p => p.Points / 2).ToListAsync(ct);
        return madeToday.Sum() + madeTaskToday.Sum();
    }

    private static ChildPointsEntry MakeGoodEntry(int childId, int amount, string title, DateTime now) => new()
    {
        ChildId = childId,
        Kind = PointKind.GoalPenalty,
        Amount = amount,
        Reason = $"[{title}] Wiedergutmachung: halber Malus zurück, weil der Tag danach geschafft ist",
        CreatedAt = now,
    };

    /// <summary>
    /// Adds - unsaved - a penalty for every task of an enforced plan left open at the end of its day (B-1037): the child's amount per
    /// missed task, once per task (<see cref="DailyTaskPenalty"/>, unique). Only closed days of the look-back, only a day that still
    /// owes a duty (a pause entered afterwards frees it), only a task not struck by the supervisor (B-1203), only a task the child could play - its position still there and its plan
    /// switched on that day. A day without a plan has no task to miss (B-644, decision 19). The caller bumps the stamp and saves.
    /// </summary>
    /// <returns>The coins added.</returns>
    private async Task<int> AddMissedTaskPenaltiesAsync(Child child, DateOnly today, ChildDutyDays dutyDays, DateTime now,
        CancellationToken ct)
    {
        if (dutyDays.TaskPenaltyCoins <= 0) return 0;
        var floor = today.AddDays(-MaxSettleLookbackDays);
        var tasks = await db.DailyTasks
            .Include(t => t.DailyPlan)
            .Include(t => t.PlanPosition).ThenInclude(p => p!.StudyPlan)
            .Include(t => t.PlanPosition).ThenInclude(p => p!.Exercise).ThenInclude(e => e!.Prerequisites)
            .Where(t => t.DailyPlan!.ChildId == child.Id && t.DailyPlan.Mode == PlannerMode.Enforced
                && t.DailyPlan.Day >= floor && t.DailyPlan.Day < today && t.DoneAt == null && t.StruckAt == null && t.PlanPositionId != null
                // A homework task owes no penalty of its own (B-5213): the homework's penalty on its due day is the price.
                && t.HomeworkId == null && !db.DailyTaskPenalties.Any(p => p.DailyTaskId == t.Id))
            .ToListAsync(ct);
        var coins = 0;
        foreach (var task in tasks)
        {
            var day = task.DailyPlan!.Day;
            var pos = task.PlanPosition!;
            var plan = pos.StudyPlan!;
            if (!dutyDays.DayOwesDuty(day) || !PlanDueForPeriod(plan, day, day)) continue;
            // The stamp may be missing where a path met the goal without booking it; the rule decides, as for a position.
            if (await IsGoalMetInAsync(pos, plan, day, TaskCadence(pos, day), ct)) continue;
            db.DailyTaskPenalties.Add(new DailyTaskPenalty { DailyTaskId = task.Id, Points = dutyDays.TaskPenaltyCoins, AppliedAt = now });
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = child.Id,
                Kind = PointKind.GoalPenalty,
                Amount = -dutyDays.TaskPenaltyCoins,
                Reason = $"[Tagesplan · {task.ExerciseTitle}] {MissedPeriodLabel(GoalCadence.Daily, day, day)} verpasst",
                CreatedAt = now,
            });
            coins += dutyDays.TaskPenaltyCoins;
        }
        return coins;
    }

    /// <summary>
    /// The first day the child itself played each plan (B-535): its first own answer the server attributes to an atom
    /// (<see cref="PositionItemProgress.IntroducedAt"/>, stamped only for the child, B-433) or its first own test. Opening
    /// a round without answering, or only missing in a set-graded list (a miss credits no atom), does not start it.
    /// Supervisor previews and catch-up rounds do not count - otherwise the father's check would start the child's
    /// penalty clock. Plans the child never played are absent.
    /// </summary>
    public async Task<Dictionary<int, DateOnly>> FirstPlayDaysAsync(IReadOnlyCollection<int> planIds, CancellationToken ct)
    {
        var introduced = await db.PositionItemProgress.AsNoTracking()
            .Where(p => planIds.Contains(p.PlanPosition!.StudyPlanId) && p.IntroducedAt != null)
            .GroupBy(p => p.PlanPosition!.StudyPlanId)
            .Select(g => new { PlanId = g.Key, Day = g.Min(p => p.IntroducedAt!.Value) })
            .ToListAsync(ct);
        var tested = await db.TestAttempts.AsNoTracking()
            .Where(t => planIds.Contains(t.StudyPlanId) && !t.BySupervisor)
            .GroupBy(t => t.StudyPlanId)
            .Select(g => new { PlanId = g.Key, Day = g.Min(t => t.Day) })
            .ToListAsync(ct);

        var first = new Dictionary<int, DateOnly>();
        foreach (var (planId, day) in introduced.Select(x => (x.PlanId, x.Day)).Concat(tested.Select(x => (x.PlanId, x.Day))))
            if (!first.TryGetValue(planId, out var known) || day < known) first[planId] = day;
        return first;
    }

    /// <summary>Day-by-day status across the runtime up to today (for the supervisor evaluation view).</summary>
    public async Task<IReadOnlyList<ProgressDay>> ProgressAsync(StudyPlan plan, DateOnly until,
        CancellationToken ct = default)
    {
        var days = new List<ProgressDay>();
        var dutyDays = await calendar.ForChildAsync(plan.ChildId, ct);
        for (var d = plan.StartDate; (plan.EndDate is null || d <= plan.EndDate) && d <= until; d = d.AddDays(1))
        {
            var o = await ComputeDayAsync(plan, d, dutyDays, ct);
            days.Add(new ProgressDay(d, o.DutyDone, o.GoalsTotal, o.GoalsMet, o.PointsAwarded));
        }
        return days;
    }

    /// <summary>
    /// How far back <see cref="StreakBoundedAsync(int, DateOnly, CancellationToken)"/> counts at most. The daily reward box's escalation
    /// tiers (B-105) cap at 30 days, so a streak at or beyond this bound already sits in the highest tier -
    /// counting further would cost EF round-trips without ever changing the reward. Same reasoning as
    /// <see cref="MaxSettleLookbackDays"/> for the equally full-runtime-shaped penalty settlement.
    /// </summary>
    private const int MaxStreakLookbackDays = 45;

    /// <summary>
    /// The child's streak (<see cref="ChildStreakAsync"/>) for the write path (the daily box), counted back at most
    /// <see cref="MaxStreakLookbackDays"/> days - beyond that bound the exact value doesn't change the reward.
    /// </summary>
    public Task<int> StreakBoundedAsync(int childId, DateOnly today, CancellationToken ct) =>
        ChildStreakAsync(childId, today, MaxStreakLookbackDays, ct);

    /// <summary>
    /// Processed history for the supervisor evaluation view: the key figures (<see cref="ProgressView.DaysComplete"/>
    /// / <see cref="ProgressView.TotalPoints"/>) always relate to the plan's <b>entire</b> runtime, while
    /// <see cref="ProgressView.CurrentStreak"/> is the child's streak over all plans (B-606); the filter (<paramref name="from"/>/<paramref name="to"/>/<paramref name="dutyDone"/>)
    /// and sort (<paramref name="sort"/>: <c>day</c>/<c>-day</c>/<c>points</c>/<c>-points</c>) affect only
    /// the returned <see cref="ProgressView.Days"/>. The controller layers its HTTP-side paging on top of this.
    /// </summary>
    public async Task<ProgressView> ProgressViewAsync(StudyPlan plan, DateOnly today,
        DateOnly? from, DateOnly? to, bool? dutyDone, string? sort, CancellationToken ct = default)
    {
        // An open plan (no end date, B-735) is read up to today: its length so far is the days it has run.
        var runUntil = plan.EndDate ?? today;
        var days = await ProgressAsync(plan, runUntil, ct);
        var totalDays = Math.Max(0, runUntil.DayNumber - plan.StartDate.DayNumber + 1);

        IEnumerable<ProgressDay> filtered = days;
        if (from is not null) filtered = filtered.Where(d => d.Day >= from);
        if (to is not null) filtered = filtered.Where(d => d.Day <= to);
        if (dutyDone is not null) filtered = filtered.Where(d => d.DutyDone == dutyDone);

        filtered = sort switch
        {
            "-day" => filtered.OrderByDescending(d => d.Day),
            "points" => filtered.OrderBy(d => d.PointsAwarded).ThenBy(d => d.Day),
            "-points" => filtered.OrderByDescending(d => d.PointsAwarded).ThenBy(d => d.Day),
            _ => filtered.OrderBy(d => d.Day),
        };

        // The streak belongs to the child, not to this plan (B-606, decision 7) - the same value as overview and today.
        var streak = await ChildStreakAsync(plan.ChildId, today, int.MaxValue, ct);
        return new ProgressView(days.Count(d => d.DutyDone), totalDays, days.Sum(d => d.PointsAwarded),
            streak, filtered.ToList());
    }

}
