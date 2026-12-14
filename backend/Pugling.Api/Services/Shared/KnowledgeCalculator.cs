using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The knowledge grade of a store word (B-1158): how <i>valuable</i> a child's knowledge of it is, next to
/// <see cref="ItemProgress.MasteryPercent"/>, which only says how far up the Leitner ladder the word stands. A pure function
/// of the recorded answers (<see cref="ItemReviewEvent"/>), so it also holds for the history that existed before the grade did,
/// and it needs no column. The mastery stays as it is: goals, missions, class-test reports and the weak filter hang on it.
/// </summary>
public static class KnowledgeCalculator
{
    /// <summary>One recorded answer, reduced to what the grade reads.</summary>
    /// <param name="StageValue">The stage the answer was given on (<see cref="TestStage"/>; 0 for the tower game).</param>
    /// <param name="Source">Practice, test or tower game.</param>
    /// <param name="WasCorrect">Whether the answer was right.</param>
    /// <param name="CountedForMastery">Whether the answer moved the Leitner box (anti-farming): a repeat within a session or a
    /// second hit of the same word in the tower game on one day did not.</param>
    /// <param name="ErrorKind">Why a typed miss was wrong; <c>null</c> for a hit and for what was not typed.</param>
    /// <param name="AccentSlip">A miss that was right but for its diacritics.</param>
    /// <param name="At">When the answer was given.</param>
    /// <param name="PartlyRight">A miss of a card of several fields with at least half of its parts right (B-1493).</param>
    /// <param name="BoxBefore">The item's box before the answer, set exactly when the answer moved it; with <paramref name="At"/>
    /// it is the clock a later miss reads the pause from. <c>null</c> for an answer that moved no box and for rows from before
    /// the box was recorded - those start no clock.</param>
    public readonly record struct Answer(int StageValue, ItemReviewSource Source, bool WasCorrect, bool CountedForMastery,
        AnswerErrorKind? ErrorKind, bool AccentSlip, DateTime At = default, int? BoxBefore = null, bool PartlyRight = false);

    /// <summary>Weight of a hit that was only seen (shown with its translation).</summary>
    public const int SeenWeight = 10;
    /// <summary>Weight of a hit the child claimed in a self-assessment.</summary>
    public const int SelfAssessWeight = 25;
    /// <summary>Weight of a pick among options - from the multiple-choice stage and from the tower game alike.</summary>
    public const int PickWeight = 40;
    /// <summary>Weight of a typed answer with help (letter boxes, scrambled letters) and of the first recall of a learn card.</summary>
    public const int HelpedTypedWeight = 60;
    /// <summary>Weight of an answer typed freely and of a dictation: the word came from memory alone.</summary>
    public const int FreeTypedWeight = 100;

    /// <summary>The most a word loses by waiting: half of its grade, so a once-known word never falls back to nothing.</summary>
    public const int MaxDecayPercent = 50;

    /// <summary>
    /// The weight a right answer of this stage carries; 0 for a stage that is no evidence (unknown value). A tower assignment
    /// is a pick; a word written in the game's tower upgrade (B-1159) carries its typing stage and weighs like it does in
    /// practice, so the game is capped at the pick only where it lets the child pick.
    /// </summary>
    public static int WeightOf(int stageValue, ItemReviewSource source) =>
        source == ItemReviewSource.Game && stageValue == TowerGameService.AssignStage
            ? PickWeight
            : (TestStage)stageValue switch
            {
                TestStage.ShowBoth => SeenWeight,
                TestStage.SelfAssess => SelfAssessWeight,
                TestStage.MultipleChoice => PickWeight,
                TestStage.LetterBoxes or TestStage.LetterScramble or TestStage.LearnCard => HelpedTypedWeight,
                TestStage.FreeText or TestStage.Audio => FreeTypedWeight,
                _ => 0,
            };

    private static bool IsLearnCard(in Answer a) => a.Source != ItemReviewSource.Game && a.StageValue == (int)TestStage.LearnCard;

    /// <summary>
    /// Whether <paramref name="next"/> moves the grade, given the answers before it. Hits and misses of a counted answer do; a
    /// learn card does not move the box, but its first right recall is the first evidence that a word sits and counts once
    /// per word (more would let a repeated card farm the grade).
    /// </summary>
    public static bool Moves(IReadOnlyList<Answer> prior, in Answer next)
    {
        if (!IsLearnCard(next)) return next.CountedForMastery;
        if (!next.WasCorrect) return false;
        foreach (var p in prior)
            if (IsLearnCard(p) && p.WasCorrect) return false;
        return true;
    }

    /// <summary>
    /// The grade (0-100) of the answers in the order they were given, without the decay of a pause. A hit lifts the grade to
    /// the weight of its stage, never lowers it; a miss takes half of it (a diacritics slip a quarter). Only a counted answer
    /// moves it (see <see cref="Moves"/>), so the grade farms no easier than the box does.
    /// <para>
    /// A miss cuts what was left of the grade after the pause before it, not the grade of long ago: the answer resets the
    /// clock, so cutting the undecayed value would let a wrong answer after a long pause keep the shown grade or raise it.
    /// A hit needs no such step - it brings the grade back by design (<see cref="Decayed"/>).
    /// </para>
    /// </summary>
    public static int Grade(IReadOnlyList<Answer> answers)
    {
        var value = 0;
        var seen = new List<Answer>(answers.Count);
        (int Box, DateTime At)? clock = null;
        foreach (var a in answers)
        {
            if (Moves(seen, a))
            {
                if (a.WasCorrect) value = Math.Max(value, WeightOf(a.StageValue, a.Source));
                else
                {
                    if (clock is { } c) value = Decayed(value, c.Box, c.At, a.At);
                    value = a.AccentSlip || a.PartlyRight || a.ErrorKind == AnswerErrorKind.Accent ? value * 3 / 4 : value / 2;
                }
            }
            // The same step the item's box takes (ItemProgressService): the word stands where its last moved item stands.
            if (a.BoxBefore is { } before)
                clock = (a.WasCorrect ? Math.Min(ItemProgress.MaxBox, Math.Max(1, before) + 1) : 1, a.At);
            seen.Add(a);
        }
        return value;
    }

    /// <summary>
    /// The grade after a pause: nothing is lost until the word is due again by the default Leitner intervals of its box,
    /// then it falls evenly over one more interval, down to <see cref="MaxDecayPercent"/> lost. A right answer resets the clock
    /// (the answer's own time becomes <paramref name="lastAnswerAt"/>), so one repetition brings the grade back.
    /// </summary>
    public static int Decayed(int grade, int box, DateTime lastAnswerAt, DateTime now)
    {
        var interval = Math.Max(1, PositionPlayService.DefaultIntervalDays(box));
        var overdueDays = (now - lastAnswerAt).TotalDays - interval;
        if (overdueDays <= 0) return grade;
        var lost = Math.Min(1.0, overdueDays / interval) * MaxDecayPercent / 100.0;
        return (int)Math.Round(grade * (1 - lost));
    }

    /// <summary>
    /// The answer of a history row. Since B-732 <see cref="ItemReviewEvent.BoxBefore"/> is set exactly when the answer counted;
    /// rows written before it carry none, so for them the rule of the daily evaluation applies
    /// (<see cref="Services.Supervisor.DailyEvaluationService.Counts"/>: a typed answer outside the learn card). Without it
    /// every word the sons learnt before that day would read 0. <paramref name="legacyUntil"/> is the first instant with a
    /// boxed row of the child (<see cref="KnowledgeService.LegacyUntilAsync"/>); a row not yet saved passes
    /// <see cref="DateTime.MinValue"/>, because it is never old.
    /// </summary>
    public static Answer AnswerOf(ItemReviewEvent e, DateTime legacyUntil) =>
        new(e.StageValue, e.Source, e.WasCorrect,
            Services.Supervisor.DailyEvaluationService.Counts(e.At, e.BoxBefore, e.GivenAnswer, e.StageValue, legacyUntil),
            e.ErrorKind, e.AccentSlip, e.At, e.BoxBefore, e.PartlyRight);
}
