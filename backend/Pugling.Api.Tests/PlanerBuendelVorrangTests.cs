namespace Pugling.Api.Tests;

/// <summary>
/// B-1449: the preparation bundle of a class test in its window goes before the daily work - always in the plan, first in the
/// order, never cut by the ceiling of tasks; the other tasks are shortened instead. The pure function, without a database; the
/// window itself is read over the real data in <see cref="TagesplanerTests"/>. Each case names the change that turns it red.
/// </summary>
public class PlanerBuendelVorrangTests
{
    private static readonly DateOnly Exam = new(2026, 12, 10);

    private static PlannerCandidate C(int id, int order, int newAvailable = 0, int due = 0, bool bundle = false,
        int? introduced = null) =>
        new(id, ExerciseId: 100 + id, $"Übung {id}", 1, order, due, newAvailable, 0, 0, false, 4, 3,
            bundle ? Exam : null, bundle ? 5 : 0, Introduced: introduced, PrepBundle: bundle);

    private static int[] Ids(PlannerResult r) => [.. r.Tasks.Select(t => t.Candidate.PositionId)];

    /// <summary>
    /// AK 1: a bundle position without due reviews and without new words is still in the plan. Red if the bundle mark is
    /// ignored (nothing makes the position needed, the floor of 1 is already met by the review).
    /// </summary>
    [Fact]
    public void Buendel_Position_ohne_Wiederholung_und_ohne_neue_Woerter_steht_im_Plan()
    {
        var r = DailyPlanRules.Compose([C(1, 1, due: 3), C(2, 2, bundle: true)], new PlannerLimits(1, 5, 0, 4), tempo: null);

        Assert.Contains(2, Ids(r));
    }

    /// <summary>
    /// AK 2 and 3 (the mandatory test of the story): two daily positions with due reviews and one bundle position at a ceiling of
    /// two - the bundle stays and comes first, the daily work is cut to one task. Red without the rule: the ranking puts due
    /// reviews first, so the ceiling cuts the bundle position.
    /// </summary>
    [Fact]
    public void Voller_Deckel_kuerzt_die_Tagesuebung_nicht_das_Buendel()
    {
        var r = DailyPlanRules.Compose([C(1, 1, due: 5), C(2, 2, due: 4), C(3, 3, bundle: true)],
            new PlannerLimits(1, 2, 0, 4), tempo: null);

        Assert.Equal([3, 1], Ids(r));
        Assert.Contains(r.Warnings, w => w == "1 weitere Aufgaben fielen über den Deckel von 2.");
        Assert.StartsWith("Vorbereitung auf die Klassenarbeit – geht vor", r.Tasks[0].Reason);
    }

    /// <summary>
    /// AK 4: a bundle of three at a ceiling of two stands whole, the daily work falls out, and the plan says why. Red if the
    /// ceiling cuts the bundle (two tasks) or the warning is missing.
    /// </summary>
    [Fact]
    public void Buendel_ueber_dem_Deckel_steht_ganz_im_Plan_mit_Warnung()
    {
        var r = DailyPlanRules.Compose([C(1, 1, due: 5), C(2, 2, bundle: true), C(3, 3, bundle: true), C(4, 4, bundle: true)],
            new PlannerLimits(1, 2, 0, 4), tempo: null);

        Assert.Equal([2, 3, 4], Ids(r));
        Assert.Contains(r.Warnings, w => w.StartsWith("Die Vorbereitung auf die Klassenarbeit braucht allein 3 Aufgaben", StringComparison.Ordinal));
        Assert.Contains(r.Warnings, w => w == "1 weitere Aufgaben fielen über den Deckel von 2.");
    }

    /// <summary>
    /// AK 4, the other side: a bundle that fits leaves no bundle warning. Red if the warning is written whenever a ceiling cuts.
    /// </summary>
    [Fact]
    public void Buendel_im_Deckel_meldet_keine_Buendel_Warnung()
    {
        var r = DailyPlanRules.Compose([C(1, 1, due: 5), C(2, 2, due: 4), C(3, 3, bundle: true)],
            new PlannerLimits(1, 2, 0, 4), tempo: null);

        Assert.DoesNotContain(r.Warnings, w => w.StartsWith("Die Vorbereitung", StringComparison.Ordinal));
    }

    /// <summary>
    /// AK 6: a cold bundle position (it introduces its cards, has met none and gets no new word, the word ceiling being spent)
    /// stays out like before - a task without material would be a penalty without a chance. Red if the bundle mark lets it in.
    /// </summary>
    [Fact]
    public void Kalte_Buendel_Position_ohne_Woerter_bleibt_draussen()
    {
        var r = DailyPlanRules.Compose([C(1, 1, newAvailable: 4, introduced: 2), C(2, 2, newAvailable: 5, bundle: true, introduced: 0)],
            new PlannerLimits(1, 5, 0, 0), tempo: null);

        Assert.DoesNotContain(2, Ids(r));
    }

    /// <summary>
    /// Risk 2: the bundle does not lift the word ceiling - the father's WordsMax holds. Red if bundle positions get words past it.
    /// </summary>
    [Fact]
    public void Buendel_hebt_den_Wortdeckel_nicht()
    {
        // Each needs 4 words a day (20 in 5 learning days), 8 together; the ceiling is 3.
        var r = DailyPlanRules.Compose([C(1, 1, newAvailable: 20, bundle: true, introduced: 1), C(2, 2, newAvailable: 20, bundle: true, introduced: 1)],
            new PlannerLimits(1, 5, 0, 3), tempo: null);

        Assert.Equal(3, r.NewWordsBudget);
        Assert.Equal(3, r.Tasks.Sum(t => t.NewWords));
    }

    /// <summary>
    /// Review of B-1449: three fresh bundle positions need 2 words a day each, the word ceiling is 4 - the third gets none and
    /// drops out as unplayable. Its place under the ceiling of 3 goes back to the daily position with due reviews, and no
    /// warning claims a cut that did not happen. Red if the drop leaves the place empty (two tasks, "1 weitere Aufgaben fielen").
    /// </summary>
    [Fact]
    public void Kalte_Buendel_Position_gibt_ihren_Platz_an_die_Tagesuebung_zurueck()
    {
        var r = DailyPlanRules.Compose([C(1, 1, due: 3), C(2, 2, newAvailable: 10, bundle: true, introduced: 0),
                C(3, 3, newAvailable: 10, bundle: true, introduced: 0), C(4, 4, newAvailable: 10, bundle: true, introduced: 0)],
            new PlannerLimits(1, 3, 0, 4), tempo: null);

        Assert.Equal([2, 3, 1], Ids(r));
        Assert.DoesNotContain(r.Warnings, w => w.Contains("über den Deckel", StringComparison.Ordinal));
        Assert.Contains(r.Warnings, w => w.StartsWith("1 Position ohne bekannte Wörter", StringComparison.Ordinal));
    }
}
