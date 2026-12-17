namespace Pugling.Api.Tests;

/// <summary>
/// B-5213: the stuff of a school homework in its window is a task that goes before the daily work and is never cut by the
/// ceiling, like a class test's bundle. The pure function; the window and the penalty are read over real data in
/// <see cref="TagesplanerTests"/> and <see cref="TagespflichtScharfTests"/>.
/// </summary>
public class PlanerHausaufgabeTests
{
    private static readonly DateOnly Due = new(2026, 12, 1);

    private static PlannerCandidate C(int id, int order, int due = 0, bool homework = false) =>
        new(id, ExerciseId: 100 + id, $"Übung {id}", 1, order, due, 0, 0, 0, false, 4, 3,
            HomeworkId: homework ? 7 : null, HomeworkDueOn: homework ? Due : null);

    /// <summary>
    /// A homework position without due reviews or new words is in the plan, first, and a ceiling of two cuts the daily work.
    /// Red if the homework is not read as a priority (ranked by due reviews, cut by the ceiling: [1, 2]).
    /// </summary>
    [Fact]
    public void Hausaufgabe_steht_vorn_und_wird_nie_vom_Deckel_geschnitten()
    {
        var r = DailyPlanRules.Compose([C(1, 1, due: 5), C(2, 2, due: 4), C(3, 3, homework: true)], new PlannerLimits(1, 2, 0, 4), null);

        Assert.Equal([3, 1], r.Tasks.Select(t => t.Candidate.PositionId));
        Assert.Equal("Hausaufgabe fällig am 01.12.", r.Tasks[0].Reason);
    }

    /// <summary>
    /// The child's reason keeps the homework line. Red if the child's version of a reason drops unknown parts.
    /// </summary>
    [Fact]
    public void Kindgrund_nennt_die_Faelligkeit()
    {
        Assert.Equal("Hausaufgabe fällig am 01.12.", DailyPlanRules.ChildReason("Hausaufgabe fällig am 01.12."));
    }
}
