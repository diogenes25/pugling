using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>B-5101/B-5102: the atoms of an arithmetic drill are its patterns, with the problem of one learning day.</summary>
public class ArithmeticDrillItemsTests
{
    private static readonly ArithmeticDrillExerciseType Drill = new(new ArithmeticProblemGenerator());
    private static readonly DateOnly Monday = new(2026, 12, 14);

    private static string Config(string operations = "0,2", string extra = "") =>
        $$"""{"operations":[{{operations}}],"minOperand":2,"maxOperand":99,"problemCount":5{{extra}}}""";

    // One atom per distinct operation, in the author's list order, repeats dropped. Appending an operation leaves earlier
    // indices alone; red when the atoms are sorted (an appended Addition would take index 0 and inherit the Leitner box of
    // the multiplication) or when the duplicate Addition becomes a second atom.
    [Fact]
    public void Ein_Atom_Je_Rechenart_In_Listenreihenfolge_Anhaengen_Verschiebt_Nichts()
    {
        var items = Drill.ItemsOn(Config("3,0,0,1"), Monday);
        Assert.Equal(3, items.Count);
        Assert.Contains("÷", items[0].Prompt);
        Assert.Contains("+", items[1].Prompt);
        Assert.Contains("−", items[2].Prompt);
        var appended = Drill.ItemsOn(Config("3,0,1,2"), Monday);
        Assert.Equal(items.Select(i => i.Prompt), appended.Take(3).Select(i => i.Prompt));
    }

    // The same day yields the same problems (grading re-derives what was shown), another day other numbers. Red when the
    // seed ignores the day (static numbers) or takes a clock (grading would see other numbers than the card).
    [Fact]
    public void Gleicher_Tag_Gleiche_Zahlen_Anderer_Tag_Andere()
    {
        var today = Drill.ItemsOn(Config(), Monday);
        Assert.Equal(today.Select(i => i.Prompt), Drill.ItemsOn(Config(), Monday).Select(i => i.Prompt));
        var prompts = Enumerable.Range(0, 30).Select(d => Drill.ItemsOn(Config(), Monday.AddDays(d))[1].Prompt).Distinct().Count();
        Assert.True(prompts >= 20, $"30 days gave only {prompts} different multiplications");
    }

    // The atom grades its own number: the stored answer is the product of the shown operands, and the numeric target
    // agrees with it. Red when prompt and answer are generated apart.
    [Fact]
    public void Antwort_Gehoert_Zur_Gezeigten_Aufgabe()
    {
        foreach (var day in Enumerable.Range(0, 20).Select(Monday.AddDays))
        {
            var mul = Drill.ItemsOn(Config(), day)[1];
            var parts = mul.Prompt.Split(" × ");
            Assert.Equal((int.Parse(parts[0]) * int.Parse(parts[1])).ToString(), mul.Answer);
            Assert.Equal(decimal.Parse(mul.Answer), mul.Numeric!.Value);
        }
    }

    // A pinned seed freezes the numbers over days. Red when the config seed is ignored.
    [Fact]
    public void Feste_Saat_Haelt_Die_Zahlen_Ueber_Tage()
    {
        var pinned = Config(extra: ",\"seed\":7");
        Assert.Equal(Drill.ItemsOn(pinned, Monday).Select(i => i.Prompt),
            Drill.ItemsOn(pinned, Monday.AddDays(9)).Select(i => i.Prompt));
    }

    // A config the catalog rejects has no atoms instead of an exception in a play path. Red when ItemsOn throws.
    [Fact]
    public void Ungueltige_Config_Hat_Keine_Atome()
    {
        Assert.Empty(Drill.ItemsOn("""{"operations":[],"minOperand":1,"maxOperand":5,"problemCount":3}""", Monday));
        Assert.Empty(Drill.ItemsOn("""{"operations":[0],"minOperand":9,"maxOperand":5,"problemCount":3}""", Monday));
    }

    // A rounded quotient carries the half-cent leeway of the catalog check, a whole result none. Red when the leeway is
    // dropped (the child typing 3.33 for 10 ÷ 3 would be wrong) or granted to whole results too.
    [Fact]
    public void Gerundeter_Quotient_Traegt_Die_Toleranz_Des_Katalog_Checks()
    {
        var quotients = Enumerable.Range(0, 30)
            .Select(d => Drill.ItemsOn(Config("3", ",\"divisionMustBeWhole\":false"), Monday.AddDays(d))[0].Numeric!)
            .ToList();
        Assert.Contains(quotients, n => n.Value != Math.Truncate(n.Value));
        Assert.All(quotients, n => Assert.Equal(n.Value == Math.Truncate(n.Value) ? 0m : 0.005m, n.Tolerance));
    }

    // The paths without a learning day (bonus training, mock exam, warm-up) must not offer a generated exercise: they would
    // pay for one fixed instance. A quadratic exercise is excluded only once it names patterns. Red when either type slips
    // through (a child could learn the one instance by heart and farm coins) or the fixed equations get excluded too.
    [Fact]
    public void Wege_Ohne_Lerntag_Bieten_Erzeugte_Uebungen_Nicht_An()
    {
        var drill = new Exercise { Type = ExerciseTypeKeys.ArithmeticDrill, ConfigJson = Config() };
        Assert.Null(Pugling.Api.Services.Student.ExtraTrainingService.FixedCheckedStage(drill, Drill));
        var quadratic = new QuadraticEquationExerciseType();
        var fixedOnly = new Exercise { Type = ExerciseTypeKeys.QuadraticEquation, ConfigJson = """{"equations":[{"a":1,"b":-6,"c":8}]}""" };
        var generated = new Exercise { Type = ExerciseTypeKeys.QuadraticEquation, ConfigJson = """{"patterns":[2]}""" };
        Assert.NotNull(Pugling.Api.Services.Student.ExtraTrainingService.FixedCheckedStage(fixedOnly, quadratic));
        Assert.Null(Pugling.Api.Services.Student.ExtraTrainingService.FixedCheckedStage(generated, quadratic));
    }
}
