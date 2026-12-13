namespace Pugling.Contracts.Student;

// Contract of the catalog-hierarchical progress view (subject → series unit → exercise → item), derived from
// the child's study plans. It complements the flat vocabulary view in ProgressDtos.cs; both views
// deliberately share the item DTO (identical shape). Plus the child's view on missions/awards.
//
// The position-bound report used to live here too and moved to Pugling.Contracts.Supervisor: it names the
// solution of every item, so it is not child-readable and the tier folder has to say so.

/// <summary>Aggregated learning progress across a set of vocabulary items (same shape at every level).</summary>
public record MasteryRollup(
    int TotalItems, int IntroducedItems, int MasteredItems, int WeakItems,
    int AvgMasteryPercent, int SeenCount, int CorrectCount, int CorrectPercent, DateTime? LastActivityAt);

/// <summary>Progress of a subject. <paramref name="Active"/> = contains ≥1 exercise currently assigned (via an active plan).</summary>
public record SubjectProgressResponse(int SubjectId, string Name, int SeriesUnitCount, int ExerciseCount, bool Active, MasteryRollup Progress);

/// <summary>Progress of a series unit. <paramref name="Active"/> = contains ≥1 exercise currently assigned.</summary>
public record SeriesUnitProgressResponse(int SeriesUnitId, string Name, int OrderIndex, int ExerciseCount, bool Active, MasteryRollup Progress);

/// <summary>Progress of a single vocabulary exercise. <paramref name="Active"/> = currently assigned via an active plan.</summary>
public record ExerciseProgressResponse(int ExerciseId, string Title, int OrderIndex, bool Active, MasteryRollup Progress);

/// <summary>
/// Status of a mission from the child's perspective: target, current value, completed?
/// <paramref name="DaysLeft"/> (B-528) counts the days after today until the period ends on the UTC calendar - 0 on
/// its last day, <c>null</c> for a one-off mission, which has no period. The server computes it because the day
/// boundary is UTC; a client counting on its local clock would say "today only" on the wrong side of midnight.
/// </summary>
public record MissionStatus(int Id, string Title, ProgressMetric Metric, MissionPeriod Period,
    int Target, int Current, bool Completed, int RewardPoints, int? DaysLeft);

/// <summary>Status of an award from the child's perspective: threshold, current value, earned?</summary>
public record AchievementStatus(int Id, string Title, string? Icon, ProgressMetric Metric,
    int Threshold, int Current, bool Earned, DateTime? EarnedAt, int RewardPoints);

/// <summary>
/// One rung of the system-wide award ladder (B-221). <paramref name="Earned"/> is true once the child reached the
/// threshold - also before the write seam booked it, then with <paramref name="EarnedAt"/> still <c>null</c>.
/// A rung stays earned when the metric falls again: the streak rungs compare the longest streak ever reached, so a
/// broken streak keeps them although <c>Current</c> drops to 0.
/// </summary>
public record AchievementLadderRung(int Threshold, bool Earned, DateTime? EarnedAt);

/// <summary>
/// The award ladder of one metric from the child's perspective (B-221): the live value, the number of earned rungs
/// (<paramref name="Level"/>, 0..rung count) and the next threshold (<c>null</c> once every rung is earned). The
/// ladder is the same for every child; rungs pay no points.
/// </summary>
public record AchievementLadderStatus(ProgressMetric Metric, int Current, int Level, int? NextThreshold,
    IReadOnlyList<AchievementLadderRung> Rungs);

/// <summary>
/// The child's learn level (B-1156): one number that grows with every graded learning step. Derived on
/// read from the child's history, nothing is booked. <paramref name="Xp"/> is the total,
/// <paramref name="XpIntoLevel"/> what the child has collected inside the current level and
/// <paramref name="XpForNextLevel"/> how many points the current level spans in all. The three counts show where the
/// points came from: graded correct answers, met goals and passed tests. Kept apart from the tower game's hero level.
/// <paramref name="CarriedXp"/> is the part of <paramref name="Xp"/> earned before the planner cutoff day (B-737, B-1880):
/// the cutoff deletes the history the three counts come from, so it carries the total over and the level never falls.
/// The counts cover the time since the cutoff only.
/// </summary>
public record LearnLevelResponse(int ChildId, int Xp, int Level, int XpIntoLevel, int XpForNextLevel,
    int CorrectAnswers, int GoalsMet, int TestsPassed, int CarriedXp);
