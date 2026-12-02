namespace Pugling.Api.Tests;

/// <summary>
/// B-625: a word-list entry with several forms or meanings is typed one part per field. One decomposition
/// (<see cref="AnswerVariants.Parts"/>) feeds the card's masks and the grading; the grading assigns fields to parts in any
/// order, each part hit at most once.
/// </summary>
public class EingabefeldJeTeilTests
{
    private readonly AnswerGrader _grader = new();

    private static ContentItem Entry(string answer, bool separable = true) =>
        new(0, "q", answer, [answer], MeaningsSeparable: separable);

    // A card that shows one field per part, as PositionPlayService.FieldParts decides for a writing stage.
    private TypedGrade Grade(string given, ContentItem item, bool accentLenient = false) =>
        _grader.GradeTyped(given, item, item.TypedParts(), accentLenient);

    // AK 1/4/8, decisions 5, 6, 8: how many fields an entry gets, and which.
    [Theory]
    [InlineData("quel / quelle / quels / quelles", new[] { "quel", "quelle", "quels", "quelles" })]
    [InlineData("quel, quelle, quels, quelles", new[] { "quel", "quelle", "quels", "quelles" })]
    [InlineData("sévère / sévère", new[] { "sévère" })]
    [InlineData("connaître qn / qc", new[] { "connaître qn / qc" })]
    [InlineData("imaginer qn/qc", new[] { "imaginer qn/qc" })]
    [InlineData("(to) turn left/right", new[] { "(to) turn left", "(to) turn right" })]
    [InlineData("(to) turn sth. up/down", new[] { "(to) turn sth. up", "(to) turn sth. down" })]
    [InlineData("(to) stay (at/with)", new[] { "(to) stay (at/with)" })]
    [InlineData("un mono / une mono", new[] { "un mono", "une mono" })]
    [InlineData("la maison", new[] { "la maison" })]
    [InlineData("Ja, bitte.", new[] { "Ja, bitte." })]
    public void Teile_Eines_Eintrags(string entry, string[] parts) =>
        Assert.Equal(parts, AnswerVariants.Parts(entry));

    // AK 5: a card that is no word-list entry (a sentence) is never split.
    [Fact]
    public void Satz_Bleibt_Ein_Feld() =>
        Assert.Single(Entry("quel / quelle", separable: false).TypedParts());

    // Risk 4: "qc" alone no longer counts as a meaning of "connaître qn / qc".
    [Fact]
    public void Platzhalter_Allein_Ist_Keine_Bedeutung()
    {
        Assert.False(_grader.Matches("qc", Entry("connaître qn / qc")));
        Assert.True(_grader.Matches("connaître", Entry("connaître qn / qc")));
    }

    // AK 2/3, decisions 1, 3, 4: all parts, any order, each once; half from two of four, one of four is wrong.
    [Theory]
    [InlineData("quels / quel / quelles / quelle", true, false, 4)]
    [InlineData("quel / quelle / quels / quelle", false, true, 3)]
    [InlineData("quel / quel / quel / quel", false, false, 1)]
    [InlineData("quel / quelle /  / ", false, true, 2)]
    [InlineData("quel /  /  / ", false, false, 1)]
    public void Zuordnung_In_Beliebiger_Reihenfolge(string given, bool correct, bool half, int hits)
    {
        var grade = Grade(given, Entry("quel / quelle / quels / quelles"));
        Assert.Equal(correct, grade.Correct);
        Assert.Equal(half, grade.AtLeastHalf);
        Assert.Equal(hits, grade.Hits);
        Assert.Equal(4, grade.Fields!.Count);
    }

    // Risk 2: a field fitting two parts must not take the only part another field fits - the matching is maximal, not
    // greedy. "a (b)" accepts "a" and "a b", "a" accepts only "a": greedy would give field 1 the first part and leave
    // field 2 without one.
    [Fact]
    public void Zuordnung_Ist_Maximal_Nicht_Gierig()
    {
        var grade = Grade("a / a b", Entry("a (b) / a"));
        Assert.True(grade.Correct);
        Assert.Equal([true, true], grade.Fields);
    }

    // AK 8 with B-626: "turn left" and "turn right" right, only "turn left" half.
    [Fact]
    public void Schraegstrich_Ohne_Leerzeichen_Verlangt_Beide()
    {
        var item = Entry("(to) turn left/right");
        Assert.True(Grade("turn left / turn right", item).Correct);
        var one = Grade("turn left / ", item);
        Assert.False(one.Correct);
        Assert.True(one.AtLeastHalf);
    }

    // AK 5: one part grades as before - a single meaning of a one-part entry still counts.
    [Fact]
    public void Ein_Teil_Wertet_Wie_Bisher()
    {
        var grade = Grade("be home to", Entry("(to) be home to sth."));
        Assert.True(grade.Correct);
        Assert.Null(grade.Fields);
    }

    // The whole entry typed into one line still counts - split like the entry.
    [Fact]
    public void Ganzer_Eintrag_In_Einer_Zeile_Zaehlt() =>
        Assert.True(Grade("quel, quelle, quels, quelles", Entry("quel / quelle / quels / quelles")).Correct);

    // Decision 1: one meaning of a split entry is no longer enough on a writing stage.
    [Fact]
    public void Eine_Bedeutung_Genuegt_Nicht_Mehr() =>
        Assert.False(Grade("quel", Entry("quel / quelle / quels / quelles")).Correct);

    [Fact]
    public void Felder_Werden_Mit_Schraegstrich_Verbunden()
    {
        Assert.Equal("quel / quelle", AnswerGrader.Joined("ignored", ["quel ", " quelle"]));
        Assert.Equal("", AnswerGrader.Joined("ignored", ["", " "]));
        Assert.Equal("quel", AnswerGrader.Joined("quel", null));
    }

    // Review finding B2: more filled fields than the entry has parts are guesses - right only as the whole entry, never
    // half. Red when GradeTyped lets surplus fields hit (five fields → right) or count toward the half.
    [Theory]
    [InlineData("quel / quelle / quels / quelles / quoi")]
    [InlineData("quel, quelle, quels, quelles, quoi")]
    [InlineData("quel / quelle / x / y / z")]
    public void Mehr_Felder_Als_Teile_Zaehlen_Nicht(string given)
    {
        var grade = Grade(given, Entry("quel / quelle / quels / quelles"));
        Assert.False(grade.Correct);
        Assert.False(grade.AtLeastHalf);
    }

    // Review finding B4: a part carrying a slot pair ("connaître qn / qc") stays one field when the joined answer is split
    // again - two fields, two verdicts. Red when the split cuts "qc" off as a third field.
    [Fact]
    public void Platzhalter_Stueck_Bleibt_Im_Feld()
    {
        var grade = Grade("connaître qn / qc / imaginer qn/qc", Entry("connaître qn / qc, imaginer qn/qc"));
        Assert.True(grade.Correct);
        Assert.Equal([true, true], grade.Fields);
    }

    // Review finding B4: a card without fields (a choice) gets no verdict per field. Red when GradeTyped splits anyway.
    [Fact]
    public void Ohne_Felder_Kein_Ergebnis_Je_Feld()
    {
        var grade = _grader.GradeTyped("quel / quelle / quels / quelles", Entry("quel / quelle / quels / quelles"), null, false);
        Assert.True(grade.Correct);
        Assert.Null(grade.Fields);
    }

    // B-1460: on a lenient position a field wrong only in its accents counts toward the half, never toward right; off the
    // lenient position it is wrong. Red when the accent fit is missing (lenient 0 of 2 → not half) or counts as a hit.
    [Theory]
    [InlineData("des que / aussitot que", true, false, true)]
    [InlineData("dès que / aussitot que", true, false, true)]
    [InlineData("des que / aussitot que", false, false, false)]
    [InlineData("dès que / aussitôt que", true, true, false)]
    [InlineData("des que / ", true, false, true)]
    public void Akzent_Je_Feld_Zaehlt_Nur_Zur_Haelfte(string given, bool lenient, bool correct, bool half)
    {
        var grade = Grade(given, Entry("dès que, aussitôt que"), lenient);
        Assert.Equal(correct, grade.Correct);
        Assert.Equal(half, grade.AtLeastHalf);
    }
}
