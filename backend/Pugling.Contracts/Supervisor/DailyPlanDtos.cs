namespace Pugling.Contracts.Supervisor;

// Contract of the day planner (B-734): the daily plan the planner composes for a child, read by the supervisor only.

/// <summary>
/// Whether the day planner runs for a child (B-734). <c>Off</c>: no daily plans are made. <c>Shadow</c>: a plan is made every
/// learning day and shown to the supervisor, but it has no effect - no duty, no penalty, nothing in the child's app.
/// <c>Enforced</c>: the plan's tasks are the day's duty (B-1036); not settable through the API before the cutoff-day reset (B-737).
/// </summary>
public enum PlannerMode
{
    /// <summary>The planner makes no plans for the child.</summary>
    Off,
    /// <summary>The planner makes daily plans the supervisor sees; they cost and pay nothing.</summary>
    Shadow,
    /// <summary>The day's tasks are the child's duty: streak, chest and goal points follow them, not the positions' cadence.</summary>
    Enforced,
}

/// <summary>
/// One daily plan of a child (B-734): composed once at the first access from 6 a.m. on its learning day and frozen since - a
/// later read returns the same tasks, however the child's progress changed.
/// </summary>
/// <param name="Day">The learning day the plan is for.</param>
/// <param name="CreatedAt">When the plan was composed (UTC).</param>
/// <param name="Mode">The planner mode the plan was composed in; a <c>Shadow</c> plan has no effect.</param>
/// <param name="NewWordsBudget">New words the planner allowed for the day: the child's tempo, held between the supervisor's
/// floor and ceiling.</param>
/// <param name="Warnings">What kept the plan from meeting a limit, e.g. fewer positions than the floor of tasks.</param>
/// <param name="Tasks">The day's tasks in the order the planner ranked them.</param>
/// <param name="Bonus">The one optional bonus round the planner suggests (B-1205); <c>null</c> when nothing fell over the ceiling.
/// It is no task: no duty, no penalty.</param>
public record DailyPlanResponse(DateOnly Day, DateTime CreatedAt, PlannerMode Mode, int NewWordsBudget,
    IReadOnlyList<string> Warnings, IReadOnlyList<DailyTaskResponse> Tasks, DailyPlanBonus? Bonus = null);

/// <summary>The bonus round of a daily plan (B-1205): a position over the day's ceiling, suggested without any cost.</summary>
/// <param name="PlanPositionId">The position to play.</param>
/// <param name="ExerciseTitle">Its exercise's title when the plan was composed.</param>
/// <param name="Reason">Why the planner suggests it, in words the child reads.</param>
public record DailyPlanBonus(int PlanPositionId, string ExerciseTitle, string Reason);

/// <summary>One task of a daily plan: a position of an active plan with what the planner asks of it and why.</summary>
/// <param name="PlanPositionId">The position the task plays; <c>null</c> when the position was deleted since.</param>
/// <param name="ExerciseId">The exercise the position played when the plan was composed.</param>
/// <param name="ExerciseTitle">Its title at that time.</param>
/// <param name="SubjectId">The subject of the task (plan subject, else the exercise's series subject).</param>
/// <param name="SubjectName">The subject's name, empty without a subject.</param>
/// <param name="Order">Rank in the plan, from 1.</param>
/// <param name="DueReviews">Words due for review at the position; they do not count against the new-word ceiling.</param>
/// <param name="NewWords">New words the task introduces.</param>
/// <param name="Stage">The stage the planner suggests, one easier after a failure the day before; <c>null</c> = the
/// position's own stage.</param>
/// <param name="Reason">Why the task is in the plan, built from the inputs (due reviews, yesterday's errors, tempo).</param>
/// <param name="Id">The task, for striking it (B-1203).</param>
/// <param name="StruckAt">When the supervisor struck the task (UTC); <c>null</c> = in force. A struck task owes nothing.</param>
/// <param name="Strikable">Whether the supervisor may strike it now: a task of today's enforced plan, not struck, and not started - no
/// answer, session, test or tower run of the child at its position today and its goal not met.</param>
/// <param name="AddedByAdultId">The adult who added the task by hand (B-1204); <c>null</c> = the planner set it.</param>
/// <param name="AddedByName">That adult's name; <c>null</c> for a planner task.</param>
/// <param name="AddedByYou">Whether the reading supervisor added it - the view says "von dir" instead of the name.</param>
public record DailyTaskResponse(int? PlanPositionId, int ExerciseId, string ExerciseTitle, int? SubjectId, string SubjectName,
    int Order, int DueReviews, int NewWords, int? Stage, string Reason, int Id, DateTime? StruckAt, bool Strikable,
    int? AddedByAdultId, string? AddedByName, bool AddedByYou);

/// <summary>A task the supervisor adds to the child's plan of today by hand (B-1204).</summary>
/// <param name="PlanPositionId">The position: one of the child's active plans that owes a duty today.</param>
public record AddDailyTaskDto(int PlanPositionId);

/// <summary>
/// What the supervisor may add to the child's enforced plan of today (B-1204), with what each position would ask, and what a late
/// addition costs: an added task left open at the end of the day costs the penalty like every enforced task.
/// </summary>
/// <param name="Day">Today's learning day.</param>
/// <param name="NewWordsLeft">New words the day's ceiling leaves after the tasks in force; an added task takes at most these.</param>
/// <param name="ConfirmLate">From 6 p.m. German time the view asks before adding (decision 7).</param>
/// <param name="HoursLeft">Whole hours left until the day ends (German time), rounded up.</param>
/// <param name="PenaltyCoins">Coins an added task left open costs at the end of the day; 0 = no penalty.</param>
/// <param name="Positions">The positions owing a duty today, in the plans' order.</param>
public record DailyTaskCandidatesResponse(DateOnly Day, int NewWordsLeft, bool ConfirmLate, int HoursLeft, int PenaltyCoins,
    IReadOnlyList<DailyTaskCandidateResponse> Positions);

/// <summary>One position the supervisor may add as a task today, with the dose the planner would give it.</summary>
/// <param name="PlanPositionId">The position.</param>
/// <param name="ExerciseId">The exercise it plays today.</param>
/// <param name="ExerciseTitle">Its title.</param>
/// <param name="SubjectId">The subject (plan subject, else the series subject).</param>
/// <param name="SubjectName">The subject's name, empty without a subject.</param>
/// <param name="DueReviews">Words due for review today; they always come with the task.</param>
/// <param name="NewWords">New words the task would introduce: the planner's dose within what the ceiling leaves.</param>
/// <param name="Selectable">Whether adding it now succeeds.</param>
/// <param name="Blocked">Why not, as the error code adding it would answer: <c>task_exists_for_position</c> (a task in force on
/// the position today) or <c>task_has_nothing_to_do</c> (a cold position, no new word left); <c>null</c> when selectable.</param>
public record DailyTaskCandidateResponse(int PlanPositionId, int ExerciseId, string ExerciseTitle, int? SubjectId,
    string SubjectName, int DueReviews, int NewWords, bool Selectable, string? Blocked);
