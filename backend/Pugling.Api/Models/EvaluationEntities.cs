namespace Pugling.Api.Models;

/// <summary>
/// What a child learnt on one closed day in one subject (B-733): counts from the answers, the introduced words, the practice
/// time and the day's daily duties. Written once when the day is evaluated, so a later rule change or a corrected answer does
/// not rewrite the history the supervisor has already read. Only evidence for the day written after it was stored - a
/// supervisor's catch-up (B-1028) - computes it again. A day the child neither practised nor owed a
/// duty has no row - the supervisor's curve shows a gap there, not a zero.
/// </summary>
public class DailyEvaluation
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>The learning day (German time, <c>LearningDay</c>).</summary>
    public DateOnly Day { get; set; }
    /// <summary>The subject: the exercise's series subject, else the plan's; <c>null</c> where neither has one.</summary>
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    /// <summary>Words introduced to the child at a position this day (the position's introduction stamp, as in the day view).</summary>
    public int NewWords { get; set; }
    /// <summary>Right answers that moved a word into the top box.</summary>
    public int ConsolidatedWords { get; set; }
    /// <summary>Wrong answers that dropped a word from above box 1.</summary>
    public int FellBackWords { get; set; }
    public int CorrectAnswers { get; set; }
    public int WrongAnswers { get; set; }
    /// <summary>Sum of the practice sessions' active seconds.</summary>
    public int PracticedSeconds { get; set; }
    /// <summary>Wrong typed answers per error kind (enum name → count); empty before the kinds were stored (B-732).</summary>
    public Dictionary<string, int> ErrorKinds { get; set; } = new();
    /// <summary>Daily duties owed this day and met.</summary>
    public int DutiesMet { get; set; }
    /// <summary>Daily duties owed this day and left open.</summary>
    public int DutiesMissed { get; set; }
    /// <summary>
    /// Tasks of the day's plan in this subject as the planner made them (B-1203), shadow plans included; <c>null</c> = no task in
    /// this subject that day.
    /// </summary>
    public int? TasksPlanned { get; set; }
    /// <summary>Of <see cref="TasksPlanned"/>, the tasks the supervisor struck (B-1203); <c>null</c> = no task in this subject that day.</summary>
    public int? TasksStruck { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Marks a closed day of a child as evaluated (B-733), also when it produced no <see cref="DailyEvaluation"/> row (a Sunday,
/// a pause, a day before the first plan). Without the mark such a day would be recomputed on every read; with it a closed
/// day is computed exactly once.
/// </summary>
public class EvaluatedDay
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public DateOnly Day { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// A streak shield bought with gems (B-594 stage B). It is ready while <see cref="UsedOnDay"/> is empty; the first missed duty
/// day of a running streak consumes it, and the streak count then steps over that day instead of ending there (the penalty of
/// the day stays). At most one ready shield per child and one bought per week - the purchase endpoint enforces both.
/// </summary>
public class StreakShield
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public DateTime BoughtAt { get; set; }
    /// <summary>The missed day the shield covered; <c>null</c> while it is still ready.</summary>
    public DateOnly? UsedOnDay { get; set; }
}

/// <summary>
/// A few sentences about one evaluated day of a child (B-739), written by the AI creator on the supervisor's account and shown
/// beside the day's figures, never instead of them. Its own row per child and day rather than a column of the per-subject
/// <see cref="DailyEvaluation"/>: a day has several subject rows, and a reopened day (B-1028) deletes and rewrites those rows,
/// which would take the text along. The child never reads it.
/// </summary>
public class DailySummary
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public DateOnly Day { get; set; }
    public string Text { get; set; } = "";
    /// <summary>When the text was last written; a second run for the same day replaces it.</summary>
    public DateTime WrittenAt { get; set; } = DateTime.UtcNow;
}
