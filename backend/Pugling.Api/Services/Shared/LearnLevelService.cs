using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The learn level's weights and curve (B-1156, decisions 2 and 4) - the one place that turns counts into experience
/// points and points into a level. Pure, so the curve's edges are tested without a database.
/// </summary>
public static class LearnLevel
{
    /// <summary>A graded correct answer: due, once a day, the typed rule - the same filter the coins and missions use.</summary>
    public const int XpPerCorrectAnswer = 1;

    /// <summary>A met goal of a position, once per position and period.</summary>
    public const int XpPerGoalMet = 10;

    /// <summary>A passed position test (after a confirmed correction, B-768).</summary>
    public const int XpPerTestPassed = 25;

    /// <summary>
    /// The triangular step: level n starts at <c>Step·n·(n−1)/2</c> XP - level 2 at 100, 3 at 300, 4 at 600. The same
    /// shape as the tower game's hero level, so early levels come quickly and later ones slower.
    /// </summary>
    public const int Step = 100;

    /// <summary>Experience points from the three counts.</summary>
    public static int XpOf(int correctAnswers, int goalsMet, int testsPassed) =>
        correctAnswers * XpPerCorrectAnswer + goalsMet * XpPerGoalMet + testsPassed * XpPerTestPassed;

    /// <summary>The XP at which <paramref name="level"/> begins (level 1 at 0).</summary>
    public static int StartOf(int level) => Step * level * (level - 1) / 2;

    /// <summary>
    /// The level for <paramref name="xp"/>, the points collected inside it and the points the level spans in all. The
    /// level follows from the sum alone, so it cannot fall while the sum only grows.
    /// </summary>
    public static (int Level, int XpIntoLevel, int XpForNextLevel) Of(int xp)
    {
        var level = 1;
        while (StartOf(level + 1) <= xp) level++;
        return (level, xp - StartOf(level), StartOf(level + 1) - StartOf(level));
    }
}

/// <summary>
/// Reads a child's learn level (B-1156). Read-only: the level is derived from the history on every read and books
/// nothing - a level-up brings a celebration, no coins (decision 5). The graded answers and passed tests come from
/// <see cref="MetricsService"/>, the same count the missions and the award ladder pay on, so there is no second
/// version of the grading rule. With that rule come its readings: a supervisor's catch-up round or test (B-542) counts for
/// the child as it does for coins and missions. The planner cutoff day (B-737) deletes the rows the counts come from, so it
/// first stores the total in <see cref="Models.Child.LearnXpCarried"/> (B-1880); the level adds that floor and never falls.
/// </summary>
public class LearnLevelService(PuglingDbContext db, MetricsService metrics)
{
    /// <summary>The learn level of <paramref name="childId"/> over the child's whole history.</summary>
    public async Task<LearnLevelResponse> ForChildAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var correct = await metrics.ValueAsync(childId, ProgressMetric.CorrectReviews, null, null, today, ct);
        var tests = await metrics.ValueAsync(childId, ProgressMetric.TestsPassed, null, null, today, ct);
        var goals = await db.PositionGoalRewards.AsNoTracking()
            .CountAsync(r => r.PlanPosition!.StudyPlan!.ChildId == childId, ct);

        var carried = await db.Children.AsNoTracking().Where(c => c.Id == childId).Select(c => c.LearnXpCarried).FirstOrDefaultAsync(ct);
        var xp = carried + LearnLevel.XpOf(correct, goals, tests);
        var (level, into, span) = LearnLevel.Of(xp);
        return new LearnLevelResponse(childId, xp, level, into, span, correct, goals, tests, carried);
    }
}
