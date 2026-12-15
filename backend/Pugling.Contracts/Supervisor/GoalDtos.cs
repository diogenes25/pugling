namespace Pugling.Contracts.Supervisor;

// Contract of the goal tier above the learning state: **objectives** (the OKR core) - a dated bracket over
// several milestones (KeyResults), evaluated live from the aggregated learning state on every request; no penalty.
// The second tier (`LearnGoal`) is gone: structurally it was the same as a single KeyResult, only without
// the bracket and without the reward log (see docs/lernziele-objectives-plan.md).

/// <summary>Evaluated key result of an objective.</summary>
public record KeyResultResponse(int Id, int ObjectiveId, int SubjectId, int? SeriesUnitId, int? ExerciseId,
    KeyResultScope Scope, KeyResultMetric Metric, int TargetValue, int CurrentValue, int ProgressPercent,
    GoalStatus Status, string? Title);

/// <summary>Evaluated objective incl. key results and roll-up.</summary>
public record ObjectiveResponse(int Id, int ChildId, string Title, string? Motivation, ObjectiveKind Kind,
    DateOnly? Start, DateOnly? DueDate, bool Active, int RewardOnComplete, int RewardPerKeyResult,
    int AchievedCount, int TotalCount, int ProgressPercent, GoalStatus Status, bool Rewarded,
    IReadOnlyList<KeyResultResponse> KeyResults, DateTime CreatedAt);

/// <summary>Creation of a key result (scope + metric + target value + optional title).</summary>
public record CreateKeyResultRequest(int SubjectId, int? SeriesUnitId, int? ExerciseId,
    KeyResultMetric Metric, int TargetValue, string? Title);

/// <summary>Creation of an objective; key results can be supplied inline.</summary>
public record CreateObjectiveRequest(string Title, string? Motivation, ObjectiveKind Kind,
    DateOnly? Start, DateOnly? DueDate, int RewardOnComplete, int RewardPerKeyResult,
    IReadOnlyList<CreateKeyResultRequest>? KeyResults);

/// <summary>Partial update of an objective: only the fields that are set change.</summary>
public record UpdateObjectiveRequest(string? Title, string? Motivation, ObjectiveKind? Kind,
    DateOnly? Start, DateOnly? DueDate, bool? Active, int? RewardOnComplete, int? RewardPerKeyResult);

/// <summary>Partial update of a key result: metric/target value/title (scope stays fixed).</summary>
public record UpdateKeyResultRequest(KeyResultMetric? Metric, int? TargetValue, string? Title);

/// <summary>
/// Daily state of a child, aggregated across its active study plans. <c>AnswersToday</c> counts the answers the child
/// gave that day across all of its plans (practice cards plus test answers) - how much was done, independent of
/// coins (B-770). <c>CoinsToday</c> is what the child earned that learning day: the positive ledger entries of the
/// earned coin kinds, the number the child reads as its week - no gems, fines, purchases or gifts (B-954).
/// <c>Practiced</c> is true once <c>AnswersToday</c> is above 0 or a goal was met that day (B-777) - not on coins alone:
/// a chest opened that morning earns coins without learning.
/// <c>DailyGoalsTotal</c>/<c>DailyGoalsMet</c> are the goals due today (daily and "daily until done"),
/// <c>WeeklyGoalsTotal</c>/<c>WeeklyGoalsMet</c> those due this week; together they make up <c>GoalsTotal</c>/<c>GoalsMet</c>.
/// The same split as the child's <c>TodayResponse</c>, so father and child read the same figures (B-1636).
/// <c>MadeGoodCoins</c> (B-594) is what a met duty gave back of the day before's penalties that day - not part of <c>CoinsToday</c>;
/// <c>ShieldCoveredDay</c> is the day a streak shield covered within the week before, null when none did.
/// </summary>
public record ChildDay(int ChildId, string Name, int ActivePlans, int GoalsTotal, int GoalsMet,
    int CoinsToday, bool DutyDone, bool Practiced, int AnswersToday,
    int DailyGoalsTotal, int DailyGoalsMet, int WeeklyGoalsTotal, int WeeklyGoalsMet, int MadeGoodCoins, DateOnly? ShieldCoveredDay);

/// <summary>The daily overview across all children of a supervisor.</summary>
public record Dashboard(DateOnly Date, IReadOnlyList<ChildDay> Children);

/// <summary>How the timeline of the children overview groups its days (B-39). Display only - no goal period.</summary>
public enum OverviewGranularity
{
    /// <summary>Every day on its own.</summary>
    Day,
    /// <summary>Monday to Sunday, the week of the weekly goals.</summary>
    Week,
    /// <summary>The calendar month.</summary>
    Month,
}

/// <summary>
/// One period of a child's timeline (B-39): the sum of its days within the requested range, all learning days, counted like the
/// daily overview - per day, the goals of every cadence of the plans that run that day (a weekly goal counts on each of
/// its days). A plan that is switched off now only counts in the child's favour (B-558): its met goals always,
/// its goals total only on days it was used (a goal met or a goal bonus booked), its duty only when met - a never used draft
/// never shows as missed. <paramref name="Start"/>/<paramref name="End"/> are the first and last day of the period
/// that lie in the range. <paramref name="DutyDone"/> means: on every day of the period that had a goal, the duty was done
/// - and there was at least one such day. <paramref name="Coins"/> is the sum of the child's earned coins on those days
/// (as <c>ChildDay.CoinsToday</c>), independent of any plan (B-954).
/// </summary>
public record ChildPeriod(DateOnly Start, DateOnly End, int GoalsTotal, int GoalsMet, int Coins, bool DutyDone);

/// <summary>A child with its periods in the requested range, oldest first.</summary>
public record ChildTimeline(int ChildId, string Name, IReadOnlyList<ChildPeriod> Periods);

/// <summary>The supervisor's children over a range of at most 92 days, grouped by <paramref name="Granularity"/> (B-39).</summary>
public record ChildrenOverview(DateOnly From, DateOnly To, OverviewGranularity Granularity, IReadOnlyList<ChildTimeline> Children);
