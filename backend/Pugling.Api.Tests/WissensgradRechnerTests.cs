using Pugling.Api.Models;
using Answer = Pugling.Api.Services.Shared.KnowledgeCalculator.Answer;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1158: the knowledge grade of a word as a pure function of its answers. Each case names the change that turns it red;
/// the weights are one table in <see cref="KnowledgeCalculator"/>, the order of the stages is the decision (typed beats picked
/// beats self-assessed beats seen).
/// </summary>
public class WissensgradRechnerTests
{
    private static Answer Hit(TestStage stage, bool counted = true) =>
        new((int)stage, ItemReviewSource.Practice, true, counted, null, false);

    private static Answer Miss(TestStage stage, bool counted = true, AnswerErrorKind? kind = AnswerErrorKind.WrongWord,
        bool accentSlip = false, ItemReviewSource source = ItemReviewSource.Practice) =>
        new((int)stage, source, false, counted, kind, accentSlip);

    private static Answer GameHit(bool counted = true) => new(0, ItemReviewSource.Game, true, counted, null, false);

    /// <summary>One case per stage: red when the weight of that very stage is changed or the stage falls through to 0.</summary>
    [Theory]
    [InlineData(TestStage.ShowBoth, 10)]
    [InlineData(TestStage.SelfAssess, 25)]
    [InlineData(TestStage.MultipleChoice, 40)]
    [InlineData(TestStage.LetterBoxes, 60)]
    [InlineData(TestStage.LetterScramble, 60)]
    [InlineData(TestStage.FreeText, 100)]
    [InlineData(TestStage.Audio, 100)]
    public void Eine_richtige_Antwort_gilt_so_viel_wie_ihre_Stufe(TestStage stage, int expected) =>
        Assert.Equal(expected, KnowledgeCalculator.Grade([Hit(stage)]));

    /// <summary>The decision of the grill round: seen &lt; self-assessed &lt; picked &lt; typed with help &lt; typed freely.</summary>
    [Fact]
    public void Die_Rangfolge_der_Gewichte_ist_gesehen_dann_eingeschaetzt_dann_gewaehlt_dann_getippt()
    {
        Assert.True(KnowledgeCalculator.SeenWeight < KnowledgeCalculator.SelfAssessWeight);
        Assert.True(KnowledgeCalculator.SelfAssessWeight < KnowledgeCalculator.PickWeight);
        Assert.True(KnowledgeCalculator.PickWeight < KnowledgeCalculator.HelpedTypedWeight);
        Assert.True(KnowledgeCalculator.HelpedTypedWeight < KnowledgeCalculator.FreeTypedWeight);
    }

    /// <summary>Red when a miss is graded like a hit of its stage.</summary>
    [Fact]
    public void Eine_Stufe_ohne_Treffer_bringt_nichts() =>
        Assert.Equal(0, KnowledgeCalculator.Grade([Miss(TestStage.FreeText)]));

    /// <summary>Red when a later, weaker hit replaces the stronger value instead of leaving it.</summary>
    [Fact]
    public void Ein_schwaecherer_Treffer_senkt_den_Wert_nie() =>
        Assert.Equal(100, KnowledgeCalculator.Grade([Hit(TestStage.FreeText), Hit(TestStage.SelfAssess)]));

    /// <summary>Red when a miss takes less or more than half.</summary>
    [Fact]
    public void Ein_Fehler_nimmt_die_Haelfte() =>
        Assert.Equal(50, KnowledgeCalculator.Grade([Hit(TestStage.FreeText), Miss(TestStage.FreeText)]));

    /// <summary>Red when the diacritics slip is a full miss, via either of its two marks (the flag or the error kind).</summary>
    [Theory]
    [InlineData(true, AnswerErrorKind.WrongWord)]
    [InlineData(false, AnswerErrorKind.Accent)]
    public void Ein_Akzentfehler_nimmt_nur_ein_Viertel(bool accentSlip, AnswerErrorKind kind) =>
        Assert.Equal(75, KnowledgeCalculator.Grade(
            [Hit(TestStage.FreeText), Miss(TestStage.FreeText, kind: kind, accentSlip: accentSlip)]));

    /// <summary>Anti-farming: red when an answer that did not move the box moves the grade.</summary>
    [Fact]
    public void Eine_nicht_gezaehlte_Antwort_bewegt_nichts()
    {
        Assert.Equal(0, KnowledgeCalculator.Grade([Hit(TestStage.FreeText, counted: false)]));
        Assert.Equal(100, KnowledgeCalculator.Grade(
            [Hit(TestStage.FreeText), Miss(TestStage.FreeText, counted: false)]));
    }

    /// <summary>Decision 4: the first right recall of a learn card counts 60 although it never moves the box. Red when it counts 0.</summary>
    [Fact]
    public void Die_erste_richtige_Lernkarte_gilt_sechzig() =>
        Assert.Equal(60, KnowledgeCalculator.Grade([Hit(TestStage.LearnCard, counted: false)]));

    /// <summary>A wrong recall on the learn card is no evidence: red when it counts as a miss or as a hit.</summary>
    [Fact]
    public void Eine_falsche_Lernkarte_bewegt_nichts() =>
        Assert.Equal(60, KnowledgeCalculator.Grade(
            [Hit(TestStage.LearnCard, counted: false), Miss(TestStage.LearnCard, counted: false)]));

    /// <summary>
    /// Once per word: red when a repeated learn card lifts the grade again. The sequence takes the grade down to 30 by a typed
    /// hit and two misses; a second learn-card hit would lift it back to 60.
    /// </summary>
    [Fact]
    public void Die_Lernkarte_zaehlt_nur_einmal_je_Wort() =>
        Assert.Equal(30, KnowledgeCalculator.Grade(
        [
            Hit(TestStage.FreeText),
            Miss(TestStage.FreeText),
            Hit(TestStage.LearnCard, counted: false),
            Miss(TestStage.FreeText),
            Hit(TestStage.LearnCard, counted: false),
        ]));

    /// <summary>Decision 6: the tower game alone never lifts a word past a pick. Red when it is weighted as typed.</summary>
    [Fact]
    public void Das_Turmspiel_allein_hebt_ein_Wort_nie_ueber_vierzig() =>
        Assert.Equal(40, KnowledgeCalculator.Grade([GameHit(), GameHit(), GameHit()]));

    /// <summary>The tower game's day lock rides on <c>CountedForMastery</c>: red when a locked repeat counts.</summary>
    [Fact]
    public void Ein_gesperrter_Spieltreffer_zaehlt_nicht() =>
        Assert.Equal(0, KnowledgeCalculator.Grade([GameHit(counted: false)]));

    /// <summary>A tower miss costs like any miss. Red when the game's misses are ignored.</summary>
    [Fact]
    public void Ein_Spielfehler_zieht_ab() =>
        Assert.Equal(50, KnowledgeCalculator.Grade(
            [Hit(TestStage.FreeText), Miss(TestStage.MultipleChoice, source: ItemReviewSource.Game)]));

    private static readonly DateTime Last = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Box 3 is due after four days (the default ladder): red when the decay starts before the due date.</summary>
    [Fact]
    public void Vor_der_Faelligkeit_geht_nichts_verloren() =>
        Assert.Equal(100, KnowledgeCalculator.Decayed(100, box: 3, Last, Last.AddDays(4)));

    /// <summary>Half an interval late loses a quarter, one interval late the half: red when the loss is not even over one interval.</summary>
    [Fact]
    public void Nach_der_Faelligkeit_faellt_der_Wert_gleichmaessig()
    {
        Assert.Equal(75, KnowledgeCalculator.Decayed(100, box: 3, Last, Last.AddDays(6)));
        Assert.Equal(50, KnowledgeCalculator.Decayed(100, box: 3, Last, Last.AddDays(8)));
    }

    /// <summary>Decision 3: never below half. Red when the cap is removed or lifted.</summary>
    [Fact]
    public void Der_Verlust_hat_einen_Deckel_bei_der_Haelfte() =>
        Assert.Equal(50, KnowledgeCalculator.Decayed(100, box: 3, Last, Last.AddDays(400)));

    /// <summary>The interval is the box's own: a higher box waits longer. Red when every box shares one interval.</summary>
    [Fact]
    public void Ein_hoeherer_Kasten_wartet_laenger() =>
        Assert.True(KnowledgeCalculator.Decayed(100, box: 5, Last, Last.AddDays(8))
            > KnowledgeCalculator.Decayed(100, box: 2, Last, Last.AddDays(8)));

    /// <summary>
    /// A miss cuts what the pause left of the grade: box 2 moved to box 3 (due after four days), eight days later half is
    /// gone. Red if the miss cut the grade of long ago instead - 50 for a plain miss, 75 for a slip, neither below the 50
    /// the list showed before the wrong answer.
    /// </summary>
    [Theory]
    [InlineData(false, 25)]
    [InlineData(true, 37)]
    public void Ein_Fehler_nach_langer_Pause_trifft_den_verblassten_Wert(bool accentSlip, int expected)
    {
        var hit = new Answer((int)TestStage.FreeText, ItemReviewSource.Practice, true, true, null, false, Last, BoxBefore: 2);
        var miss = new Answer((int)TestStage.FreeText, ItemReviewSource.Practice, false, true, AnswerErrorKind.WrongWord, accentSlip,
            Last.AddDays(8), BoxBefore: 3);

        Assert.Equal(expected, KnowledgeCalculator.Grade([hit, miss]));
    }

    /// <summary>
    /// B-1493: a partly right miss of several fields cuts the grade to three quarters like an accent slip, not to half. Red
    /// when the calculator ignores <c>PartlyRight</c> (50 instead of 75).
    /// </summary>
    [Fact]
    public void Eine_Teilantwort_Kostet_Nur_Ein_Viertel()
    {
        var hit = new Answer((int)TestStage.FreeText, ItemReviewSource.Practice, true, true, null, false, Last, BoxBefore: 2);
        var half = new Answer((int)TestStage.FreeText, ItemReviewSource.Practice, false, true, AnswerErrorKind.WrongWord, false,
            Last.AddDays(1), BoxBefore: 3, PartlyRight: true);

        Assert.Equal(75, KnowledgeCalculator.Grade([hit, half]));
    }

    /// <summary>A miss before the word is due again loses nothing to the pause: red if the decay started at once.</summary>
    [Fact]
    public void Ein_Fehler_vor_der_Faelligkeit_nimmt_nur_die_Haelfte()
    {
        var hit = new Answer((int)TestStage.FreeText, ItemReviewSource.Practice, true, true, null, false, Last, BoxBefore: 2);
        var miss = new Answer((int)TestStage.FreeText, ItemReviewSource.Practice, false, true, AnswerErrorKind.WrongWord, false,
            Last.AddDays(3), BoxBefore: 3);

        Assert.Equal(50, KnowledgeCalculator.Grade([hit, miss]));
    }
}
