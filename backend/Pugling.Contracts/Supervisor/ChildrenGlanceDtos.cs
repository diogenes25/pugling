namespace Pugling.Contracts.Supervisor;

// The supervisor's one look per child on the phone: is the child on track, does it do its homework, when is the next
// class test. Counts only - the detail stays on the pages behind each line.

/// <summary>How the child kept its daily duty over the last seven days before today.</summary>
public enum GlanceTrack
{
    /// <summary>No duty day in the window and no goal today: there is nothing to keep.</summary>
    NoDuty,
    /// <summary>Every duty day in the window was met.</summary>
    OnTrack,
    /// <summary>Exactly one duty day in the window was missed.</summary>
    Slipping,
    /// <summary>Two or more duty days in the window were missed.</summary>
    Behind,
}

/// <summary>
/// The daily duty at a glance. <c>Track</c> judges only finished days, today-7 to yesterday, so a morning look does not
/// read as a miss; today stands next to it in <c>GoalsMetToday</c>/<c>GoalsTotalToday</c>/<c>DutyDoneToday</c>.
/// A day without duty (Sunday, a pause) neither counts as met nor as missed. The duty is all or nothing, so
/// <c>GoalsMetLastWeek</c> of <c>GoalsTotalLastWeek</c> (the same days, summed as the timeline sums them) shows how far a
/// missed week fell short. <c>GoalsTotalToday</c> counts every goal of the day, weekly ones included; split into the goals
/// due today (<c>DailyGoals…Today</c>: daily and "daily until done") and this week's (<c>WeeklyGoals…Today</c>) it reads
/// like <see cref="ChildDay"/> and the child's <c>today</c> (B-1640), and both parts add up to it.
/// <para>
/// <c>PenaltyCoinsToday</c> (B-592) is what the open daily duties still cost tonight: the sum of the prices the child sees on
/// its own start page (the penalty of a position that owes its duty, or a task's amount under an enforced planner), so the
/// father learns it while there is still time. <c>PenaltyCoinsThisWeek</c> is the same for this week's open goals, given from
/// Friday on only (null before), when a weekend is all that is left to catch up. On a day without duty (Sunday, a pause) both
/// are empty (0 and null). Showing them changes nothing about what is booked.
/// </para>
/// </summary>
public record GlanceDuty(GlanceTrack Track, int DutyDaysLastWeek, int MissedDaysLastWeek, int GoalsMetLastWeek,
    int GoalsTotalLastWeek, int GoalsTotalToday, int GoalsMetToday, bool DutyDoneToday, int AnswersToday,
    int DailyGoalsTotalToday, int DailyGoalsMetToday, int WeeklyGoalsTotalToday, int WeeklyGoalsMetToday,
    int PenaltyCoinsToday, int? PenaltyCoinsThisWeek);

/// <summary>How the last duty day before today ended (B-748).</summary>
public enum GlanceDayOutcome
{
    /// <summary>The day owed its duty and the duty was met.</summary>
    Done,
    /// <summary>The day owed its duty and it was missed.</summary>
    Missed,
    /// <summary>The day owed nothing: a pause, no plan, or a planner day without a task. Never shown as a miss.</summary>
    Pause,
}

/// <summary>
/// The last learning weekday before today and how it ended (B-748): yesterday, or Saturday on a Monday when Sunday is free.
/// Judged on the same days as <see cref="GlanceDuty.Track"/>, so the line and the track never disagree about a day.
/// </summary>
public record GlanceLastDay(DateOnly Date, GlanceDayOutcome Outcome);

/// <summary>
/// The child's current grade level (1 best … 6) in the subject that matters on the card (B-748): the subject of the next
/// class test, else the subject with the most duty positions in today's active plans. The same level the supervisor reads
/// per subject in the child's hub.
/// </summary>
public record GlanceLevel(int SubjectId, string SubjectName, int Level);

/// <summary>The expected outcome of a class test as a light (B-748): no percentage, since no model behind it is calibrated.</summary>
public enum GlanceOutlook
{
    /// <summary>Expected grade 1 to 3.</summary>
    Good,
    /// <summary>Expected grade 4.</summary>
    Shaky,
    /// <summary>Expected grade 5 or 6.</summary>
    AtRisk,
}

/// <summary>Where an expected grade comes from, named on the card so the father can weigh it.</summary>
public enum GlanceGradeSource
{
    /// <summary>The child's current grade level in the test's subject.</summary>
    SubjectLevel,
}

/// <summary>
/// The child's homework at a glance. <c>Open</c>: due today or later and nothing handed in (or given back for rework).
/// <c>DoneToday</c>: due today and accepted or confirmed. <c>Missed</c>: due in the last seven days before today and missed
/// by the penalty's rule - nothing handed in by the end of the due day, set before it, not in a pause; a hand-in on time
/// that was given back later is not missed, a late one is. <c>AwaitingReview</c>: handed in and waiting for a supervisor,
/// whatever its due day; such a homework counts there only.
/// </summary>
public record GlanceHomework(int Open, int DoneToday, int Missed, int AwaitingReview);

/// <summary>
/// The next planned class test, dated today or later: <c>DaysUntil</c> is 0 on the day itself. <c>SecureItems</c> of
/// <c>TotalItems</c> are the bundle's words the child is already sure of (as in the child's readiness view); both are null
/// when the bundle holds no vocabulary. <c>ExpectedGrade</c> with its <c>Outlook</c> and <c>ExpectedGradeSource</c> (B-748) is
/// the child's current grade level in the test's subject; all three are null without a subject or a measured level.
/// </summary>
public record GlanceClassTest(int Id, string Title, string? SubjectName, DateOnly ScheduledDate, int DaysUntil,
    int? TotalItems, int? SecureItems, int? ExpectedGrade, GlanceOutlook? Outlook, GlanceGradeSource? ExpectedGradeSource);

/// <summary>
/// One child at a glance. <c>NextClassTest</c> is null when none is planned. <c>UngradedClassTests</c> counts tests that are
/// over but carry no grade yet: planned ones whose day has passed and written ones without a grade. <c>LastDutyDay</c> answers
/// "did it work on the last day that counted?", <c>Level</c> "where does it stand?" - null without a measured level (B-748).
/// </summary>
public record ChildGlance(int ChildId, string Name, GlanceDuty Duty, GlanceHomework Homework, GlanceClassTest? NextClassTest,
    int UngradedClassTests, GlanceLastDay LastDutyDay, GlanceLevel? Level);

/// <summary>All of the supervisor's children at a glance on <c>Date</c>, ordered by name.</summary>
public record ChildrenGlance(DateOnly Date, IReadOnlyList<ChildGlance> Children);
