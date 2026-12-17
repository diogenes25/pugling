using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>B-5103: patterns of quadratic equations, drawn backwards from smooth solutions, one Leitner atom each.</summary>
public class QuadraticEquationGeneratorTests
{
    private static readonly QuadraticEquationExerciseType Type = new();
    private static readonly DateOnly Monday = new(2026, 12, 14);
    private static readonly QuadraticPattern[] All = Enum.GetValues<QuadraticPattern>();

    private static IEnumerable<QuadraticEquation> Draws(QuadraticPattern pattern, int count = 500) =>
        Enumerable.Range(0, count).Select(seed => QuadraticEquationGenerator.Generate(pattern, new Random(seed)));

    // Every draw is an equation the author could have saved, with a set the child can name (distinct solutions, tolerance
    // narrower than half their distance). Red when a pattern can draw a double root, a=0 or too-close solutions.
    [Fact]
    public void Jede_Ziehung_Besteht_Die_Validierung()
    {
        foreach (var pattern in All)
            foreach (var e in Draws(pattern))
                Assert.Null(QuadraticEquationExerciseType.Validate(new QuadraticEquationConfig { Equations = [e] }));
    }

    // The shapes the patterns name. Red when a generator drifts into another pattern (a "Vieta" with a zero root is
    // MissingAbsolute, a "NoSolution" with a real root teaches the wrong answer).
    [Fact]
    public void Muster_Haben_Ihre_Gestalt()
    {
        Assert.All(Draws(QuadraticPattern.PureSquare), e =>
        {
            var s = QuadraticEquationSolver.Solve(e.A, e.B, e.C);
            Assert.Equal(2, s.Count);
            Assert.Equal(-s[0], s[1]);
            Assert.Equal(0m, e.B);
        });
        Assert.All(Draws(QuadraticPattern.MissingAbsolute), e =>
        {
            Assert.Equal(0m, e.C);
            Assert.Contains(0m, QuadraticEquationSolver.Solve(e.A, e.B, e.C));
        });
        Assert.All(Draws(QuadraticPattern.Vieta), e =>
        {
            var s = QuadraticEquationSolver.Solve(e.A, e.B, e.C);
            Assert.Equal(2, s.Count);
            Assert.All(s, x => Assert.True(x != 0 && x == Math.Truncate(x)));
        });
        Assert.Contains(Draws(QuadraticPattern.PqFormula), e => e.B != Math.Truncate(e.B) || e.C != Math.Truncate(e.C));
        Assert.All(Draws(QuadraticPattern.PqFormula), e => Assert.Equal(2, QuadraticEquationSolver.Solve(e.A, e.B, e.C).Count));
        Assert.All(Draws(QuadraticPattern.NoSolution), e => Assert.Empty(QuadraticEquationSolver.Solve(e.A, e.B, e.C)));
    }

    // Fixed equations keep their indices, patterns follow in pattern order, repeated patterns count once - and a
    // pattern's atom answers "keine Lösung" for the empty set. Red when generated atoms go before fixed ones (every
    // existing box would move) or are sorted (an appended pattern would take a middle index).
    [Fact]
    public void Feste_Gleichungen_Zuerst_Dann_Die_Muster_In_Listenreihenfolge()
    {
        var config = """{"equations":[{"a":1,"b":-6,"c":8,"tolerance":0.01}],"patterns":[4,0,4,2]}""";
        var items = Type.ItemsOn(config, Monday);
        Assert.Equal(4, items.Count);
        Assert.Equal([0, 1, 2, 3], items.Select(i => i.Index));
        Assert.Equal("2;4", items[0].Answer);
        Assert.Equal("keine Lösung", items[1].Answer);
        Assert.Equal(items[2].Equation, QuadraticEquationGenerator.Generate(QuadraticPattern.PureSquare,
            new Random(DailySeed.Of("quadratic", Monday, nameof(QuadraticPattern.PureSquare)))));
    }

    // Same day, same equations (grading re-derives the card); another day, other numbers. Red when the day is not in the seed.
    [Fact]
    public void Gleicher_Tag_Gleiche_Gleichung_Anderer_Tag_Andere()
    {
        const string config = """{"patterns":[2]}""";
        Assert.Equal(Type.ItemsOn(config, Monday)[0].Prompt, Type.ItemsOn(config, Monday)[0].Prompt);
        var distinct = Enumerable.Range(0, 30).Select(d => Type.ItemsOn(config, Monday.AddDays(d))[0].Prompt).Distinct().Count();
        Assert.True(distinct >= 15, $"30 days gave only {distinct} different equations");
    }

    // The choice stage works off the atom's own equation, also a generated one that no config index names. Red when the
    // options are looked up by index in config.Equations (no card, or another equation's options).
    [Fact]
    public void Auswahlstufe_Arbeitet_Mit_Der_Erzeugten_Gleichung()
    {
        const string config = """{"patterns":[2]}""";
        var items = Type.ItemsOn(config, Monday);
        var options = Type.Choices(config, items, items[0], (int)QuadraticEquationStage.Distractors);
        Assert.NotNull(options);
        Assert.Contains(items[0].Answer, options);
        Assert.True(options.Count >= 2);
    }

    // A config with neither equations nor patterns is refused; patterns alone are enough. Red when the old "equations
    // required" rule stays, or when an empty exercise passes.
    [Fact]
    public void Muster_Allein_Genuegen_Leer_Ist_Verboten()
    {
        Assert.NotNull(QuadraticEquationExerciseType.Validate(new QuadraticEquationConfig()));
        Assert.Null(QuadraticEquationExerciseType.Validate(new QuadraticEquationConfig { Patterns = [QuadraticPattern.Vieta] }));
        Assert.NotNull(QuadraticEquationExerciseType.Validate(new QuadraticEquationConfig { Patterns = [(QuadraticPattern)99] }));
    }
}
