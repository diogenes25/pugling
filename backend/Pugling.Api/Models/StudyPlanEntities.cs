using System.Linq.Expressions;

namespace Pugling.Api.Models;

// Study plan model: a plan is a pure container of referenced catalog exercises (see PlanPosition). Time,
// points, Leitner control, stages and goals hang on the individual position, no longer on the plan.
// Method-specific are only the content (exercise config) and the test mechanics/stages (see
// PositionPlayService / PositionTestsController).

// LearningMethod lives in the contract project (Pugling.Contracts).

/// <summary>
/// Stage of the matching method (increasing difficulty). It uses the vocabulary store.
/// <para>
/// The enum is effective as of B-73: <c>MatchingExerciseType.Choices</c> branches on it and offers a pool of
/// counterparts on <see cref="Distractors"/>, nothing on <see cref="Direct"/>. <c>IsTypedStage</c> stays
/// unoverridden on purpose – matching is checked against the pair on either stage, so the base class already
/// answers <c>true</c> for both.
/// The two reverse stages (<c>Reverse</c>, <c>ReverseDistractors</c>) are gone because they appeared nowhere.
/// </para>
/// <para>
/// <b>Still missing a way in:</b> <c>StageOptions</c> remains empty, so no stage picker offers
/// <see cref="Distractors"/> by name. Four sources feed the value nonetheless, in the order
/// <c>PositionPlayService.StageForDay</c> applies them: <see cref="PlanPosition.StageSchedule"/> →
/// <see cref="PlanPosition.Stage"/> → <c>Exercise.DefaultStage</c> → the type default. The first three are
/// settable per request and none of them is validated against <c>StageOptions</c> (B-79), so a plain "2"
/// meant for a vocabulary position turns a matching position into multiple choice.
/// </para>
/// </summary>
public enum MatchStage
{
    /// <summary>Word → translation, no distractors.</summary>
    Direct = 1,
    /// <summary>Word → translation, with additional distractors in the choice pool.</summary>
    Distractors = 2,
}

/// <summary>
/// Stage of "Gleichung lösen" (B-711): both ask the same solution set, once as a choice among computed wrong sets, once
/// typed. Values as in <see cref="MatchStage"/>, so the two choice-or-type types read alike.
/// </summary>
public enum QuadraticEquationStage
{
    /// <summary>The set is typed (the default: a plan without a stage asks, it does not offer).</summary>
    Direct = 1,
    /// <summary>The set is picked among the right one and up to three typical wrong ones.</summary>
    Distractors = 2,
}

/// <summary>
/// Stage of the fixed arithmetic problems (B-1551). The type has no stage selection: every card is typed, except the
/// introduction card of a problem with a worked solution. That stage is never a day's stage - <c>StageValidation</c>
/// rejects it - so it only ever comes from the introduction rule.
/// </summary>
public enum ArithmeticStage
{
    /// <summary>Problem, worked solution and result are shown; nothing is asked (the introduction card).</summary>
    Steps = 1,
}

/// <summary>Test stage of the vocabulary flashcard test (increasing difficulty).</summary>
public enum TestStage
{
    /// <summary>Word and translation are both shown (getting acquainted).</summary>
    ShowBoth = 1,
    /// <summary>Word -> reveal -> self-assessment "did you know it? yes/no".</summary>
    SelfAssess = 2,
    /// <summary>Type the translation; the length is known (letter boxes), letter hints are possible.</summary>
    LetterBoxes = 3,
    /// <summary>Type the translation freely.</summary>
    FreeText = 4,
    /// <summary>Dictation (B-597): the learnt word is read out loud -> type that word.</summary>
    Audio = 5,
    /// <summary>Choice from several options (one correct, the rest distractors from the exercise).</summary>
    MultipleChoice = 6,
    /// <summary>
    /// Put the scrambled letters of the translation in order (B-05). Words of 2-12 letters each, scrambled word by word
    /// (B-634); any other answer is played as <see cref="LetterBoxes"/>, card by card.
    /// </summary>
    LetterScramble = 7,
    /// <summary>
    /// Learn card (B-598): the first encounter of a word in four steps - German shown, uncover the learnt word and say
    /// whether it was known, copy it, then write it from memory. Never scores and moves no box; the test never plays it.
    /// </summary>
    LearnCard = 8,
}

// StageStep lives in the contract project (Pugling.Contracts).

/// <summary>
/// Study plan created by the supervisor for a child: a <b>container</b> that bundles catalog exercises as
/// <see cref="PlanPosition"/>s. Title, child and runtime belong here; everything learning-specific
/// (goal, points, stage, Leitner) is carried by the individual position.
/// </summary>
public class StudyPlan
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public string Title { get; set; } = "";
    /// <summary>Free description of the plan (optional): goal/scope, so it stays recognizable later.</summary>
    public string? Description { get; set; }
    /// <summary>
    /// The subject the plan covers: the group of the activation rule "one active plan per subject and child" (B-539).
    /// Mandatory in the contract, nullable in the column: a deleted subject (SetNull) or a legacy plan whose positions
    /// give no majority subject leaves a plan without one until the supervisor edits it.
    /// </summary>
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    /// <summary>Optional unit of a textbook series the plan works through; its series fixes the plan's subject.</summary>
    public int? SeriesUnitId { get; set; }
    public SeriesUnit? SeriesUnit { get; set; }
    public DateOnly StartDate { get; set; }
    /// <summary>Last day of the run; <c>null</c> = open (no exam date known yet, B-735): the plan runs until today.</summary>
    public DateOnly? EndDate { get; set; }
    public bool Active { get; set; } = true;
    /// <summary>
    /// The UTC day the plan was last switched on (B-613): <see cref="StartDate"/> on creation, today on a switch from
    /// inactive to active; a moved start of an active plan clamps it between <c>min(old start, today)</c> and
    /// <c>max(new start, today)</c> (B-672). Days before it count like days of an inactive plan - only in the child's favour - for the
    /// streak and the penalty, because the child could not play the plan then. Only the last switch is known; the
    /// blur always goes in the child's favour. <c>default</c> (never set) means "active since the start".
    /// </summary>
    public DateOnly ActivatedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The plan's positions: referenced catalog exercises with their own goal/points/Leitner.</summary>
    public List<PlanPosition> Positions { get; set; } = new();
}

// PlayMode lives in the contract project (Pugling.Contracts).

/// <summary>Practice session of a study plan position: records real practice time and what was practiced.</summary>
public class PracticeSession
{
    public int Id { get; set; }
    public int StudyPlanId { get; set; }
    public StudyPlan? StudyPlan { get; set; }
    /// <summary>Position (exercise) the session belongs to.</summary>
    public int? PlanPositionId { get; set; }
    public PlanPosition? PlanPosition { get; set; }
    public DateOnly Day { get; set; }

    /// <summary>
    /// The build level the round plays (B-881), stamped at its start like <see cref="TestAttempt.BuildLevel"/>: its frozen
    /// order holds item indices of that level's exercise, so a round the father's level change has overtaken is no longer
    /// played. <c>null</c> on a position without a build path.
    /// </summary>
    public int? BuildLevel { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    /// <summary>Seconds actively practiced (only time with interaction).</summary>
    public int ActiveSeconds { get; set; }

    /// <summary>Playback mode (Info = free, Lern = server-driven with a cursor).</summary>
    public PlayMode Mode { get; set; } = PlayMode.Lern;
    /// <summary>
    /// Play-out order (item indexes) frozen at the start according to <see cref="PlanPosition.OrderStrategy"/>.
    /// It stays stable over the run so that the order does not shift because of box changes.
    /// </summary>
    public List<int> Order { get; set; } = new();
    /// <summary>Current position within <see cref="Order"/> (the server-driven cursor in learn mode).</summary>
    public int Cursor { get; set; }
    /// <summary>
    /// The stage the child made a card easier to (B-635), by its place in <see cref="Order"/> - a place, not an item, so
    /// a card that comes back later in the round starts over. Only the server writes it (the "easier" call, one rung at a
    /// time); grading reads it, so a client cannot claim the free-text stage for an eased card. <c>null</c> = none eased.
    /// Reassign, do not mutate in place.
    /// <para>
    /// B-1561: a negative value is no stage but a count - <c>-n</c> says the child uncovered <c>n</c> steps of the worked
    /// solution at this place. The card keeps its own stage; like an eased one it pays nothing and moves no box.
    /// </para>
    /// </summary>
    public Dictionary<int, int>? EasedStages { get; set; }

    /// <summary>
    /// When the card after the latest answer became visible (B-530), stamped by the server's clock on the client's
    /// "shown" call. The fast-answer bonus measures from here instead of from the previous answer, so reading the
    /// feedback sheet does not count as answer time. One stamp per card: it is only set while it is not later than the
    /// latest answer. <c>null</c> (old client, lost call) keeps the old measurement from the previous answer.
    /// </summary>
    public DateTime? CardShownAt { get; set; }

    /// <summary>
    /// Played by a supervisor in the "view as child" mode (B-1442) instead of the child. Such a round must leave no
    /// trace in the child's world, so a global query filter hides it from every reader; only the play controllers load it
    /// on purpose (see <c>PuglingDbContext</c>).
    /// </summary>
    public bool Impersonated { get; set; }

    /// <summary>
    /// The account that played an <see cref="Impersonated"/> round. A child has several supervisors, and each view drives
    /// only its own rounds - otherwise grandma's view would resume the father's round and count it as her own.
    /// <c>null</c> for the child's rounds and for view rounds from before the column; those belong to no view.
    /// Deliberately no foreign key: a view round is a throwaway that must not hold up deleting the account.
    /// </summary>
    public int? ImpersonatorAccountId { get; set; }

    /// <summary>
    /// The streak carried into this round's day, frozen at the round's first close (B-1154): the loot screen shows it
    /// against <see cref="LootStreakAfter"/>. <c>null</c> until the round was closed once, and for rounds from before.
    /// </summary>
    public int? LootStreakBefore { get; set; }

    /// <summary>The streak including this round's day, frozen with <see cref="LootStreakBefore"/> (B-1154).</summary>
    public int? LootStreakAfter { get; set; }

    /// <summary>
    /// Whether closing this round earned the day's reward chest (B-1154). Frozen at the close that earned it, so a
    /// second close reports the same loot instead of losing the chest to the box's own idempotency.
    /// </summary>
    public bool LootChestEarned { get; set; }

    public List<ReviewEvent> Reviews { get; set; } = new();
}

/// <summary>Query helpers for the "view as child" runs (B-1442).</summary>
public static class ViewRunQueries
{
    /// <summary>
    /// The "view as child" rounds (B-1442) of one supervisor account. The source must ignore the query filter, which
    /// hides every impersonated round. Without an account the view owns nothing - never the rounds of all views.
    /// </summary>
    public static IQueryable<PracticeSession> OwnViewRounds(this IQueryable<PracticeSession> rounds, int? accountId) =>
        accountId is { } id
            ? rounds.Where(s => s.Impersonated && s.ImpersonatorAccountId == id)
            : rounds.Where(_ => false);

    /// <summary>The "view as child" test attempts of one supervisor account; same rules as <see cref="OwnViewRounds"/>.</summary>
    public static IQueryable<TestAttempt> OwnViewAttempts(this IQueryable<TestAttempt> attempts, int? accountId) =>
        accountId is { } id
            ? attempts.Where(t => t.Impersonated && t.ImpersonatorAccountId == id)
            : attempts.Where(_ => false);
}

/// <summary>
/// A single review within a practice session (type-agnostic). Deliberately narrow: only
/// <see cref="WasCorrect"/> and <see cref="At"/> are read – from them come the combo streak and the answer
/// time (see <c>PositionPracticeController.Review</c>) as well as the metric <c>CorrectReviews</c>.
/// <para>
/// What the atom was is <b>not</b> recorded here: <see cref="ItemReviewEvent"/> with its stable <c>ItemId</c>
/// exists for that. The former fields <c>ContentId</c> (an FK-less copy of
/// <see cref="PlanPosition.ExerciseId"/>), <c>ItemIndex</c> and <c>StageValue</c> were written and read by
/// nobody – a second, index-addressed truth without consumers.
/// </para>
/// </summary>
public class ReviewEvent
{
    public int Id { get; set; }
    public int PracticeSessionId { get; set; }
    public PracticeSession? PracticeSession { get; set; }
    public bool WasCorrect { get; set; }
    /// <summary>
    /// An answer counted half: an accent slip (B-624) or a partial answer of several parts (B-625). Not a hit
    /// (<see cref="WasCorrect"/> is false), but the combo streak skips it instead of breaking on it. The name stays from
    /// B-624 - renaming the column would cost a migration for no reader.
    /// </summary>
    public bool AccentSlip { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

/// <summary>One final-test attempt of a position on a given day (type-agnostic).</summary>
public class TestAttempt
{
    public int Id { get; set; }
    public int StudyPlanId { get; set; }
    public StudyPlan? StudyPlan { get; set; }
    /// <summary>Position (exercise) the test belongs to.</summary>
    public int? PlanPositionId { get; set; }
    public PlanPosition? PlanPosition { get; set; }
    public DateOnly Day { get; set; }
    /// <summary>Stage (TestStage or ClozeStage, depending on the method).</summary>
    public int StageValue { get; set; }
    /// <summary>Does this attempt count as "graded" (typed/free text)? Set by the controller.</summary>
    public bool Graded { get; set; }
    /// <summary>
    /// Was this attempt started by a supervisor (preview/catch-up) instead of the child? The child's rules do
    /// not apply to such an attempt – it picks its stage freely – so it must stay out of the child's world:
    /// it is neither resumed by the child (who would then be examined at a foreign stage) nor counted against
    /// the child's daily attempt cap (two father previews would otherwise burn the child's whole day).
    /// </summary>
    public bool BySupervisor { get; set; }

    /// <summary>
    /// Taken by a supervisor in the "view as child" mode (B-1442). Unlike <see cref="BySupervisor"/> (the catch-up,
    /// which still records the child's learning state) it leaves no trace at all, so a global query filter hides it from
    /// every reader; only the test controller loads it on purpose (see <c>PuglingDbContext</c>).
    /// </summary>
    public bool Impersonated { get; set; }

    /// <summary>
    /// The account that took an <see cref="Impersonated"/> attempt. Each view resumes and caps only its own attempts, not
    /// another supervisor's; <c>null</c> for the child's attempts and for view attempts from before the column. No foreign
    /// key, as with <see cref="PracticeSession.ImpersonatorAccountId"/>.
    /// </summary>
    public int? ImpersonatorAccountId { get; set; }

    /// <summary>
    /// The streak carried into this round's day, frozen at the round's first close (B-1154): the loot screen shows it
    /// against <see cref="LootStreakAfter"/>. <c>null</c> until the round was closed once, and for rounds from before.
    /// </summary>
    public int? LootStreakBefore { get; set; }

    /// <summary>The streak including this round's day, frozen with <see cref="LootStreakBefore"/> (B-1154).</summary>
    public int? LootStreakAfter { get; set; }

    /// <summary>
    /// Whether closing this round earned the day's reward chest (B-1154). Frozen at the close that earned it, so a
    /// second close reports the same loot instead of losing the chest to the box's own idempotency.
    /// </summary>
    public bool LootChestEarned { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public int TotalItems { get; set; }
    public int CorrectItems { get; set; }
    public int ScorePercent { get; set; }
    public bool Passed { get; set; }

    /// <summary>
    /// How many wrongly graded answers of this attempt a supervisor confirmed as justified (B-768, decision 1); <c>null</c>
    /// while none was. The attempt keeps its own finding (<see cref="CorrectItems"/>, <see cref="ScorePercent"/>,
    /// <see cref="TestItemResult.WasCorrect"/>); this is the correction trail beside it.
    /// </summary>
    public int? CorrectedItems { get; set; }

    /// <summary>
    /// Passed once the corrections count (B-768, decisions 1 and 7): computed when a supervisor confirms, with the pass
    /// threshold of that moment, and stored - a later threshold change does not move what was booked. <c>null</c> without
    /// a correction. Read only through <see cref="CountsAsPassed"/>.
    /// </summary>
    public bool? PassedAfterCorrection { get; set; }

    /// <summary>
    /// "Passed" for everything that books or counts (B-768, decision 1): after a correction its result, else
    /// <see cref="Passed"/>. One expression for the duty and the mission count, translatable in the database.
    /// </summary>
    public static readonly Expression<Func<TestAttempt, bool>> CountsAsPassed =
        t => t.PassedAfterCorrection ?? t.Passed;

    /// <summary>
    /// The build level this attempt examined (B-849, decision 3): the level the position played when the test started,
    /// <c>Exercise.BuildLevelTarget</c> for the target itself, <c>null</c> on a position without a build path. Promotion
    /// and the goal read it, never the position's level at the time they run - that may have moved since.
    /// </summary>
    public int? BuildLevel { get; set; }

    /// <summary>
    /// Examination order (item indexes) frozen at the start according to <see cref="PlanPosition.OrderStrategy"/>.
    /// The class-test mode is strictly server-driven: one question after another, no going back.
    /// </summary>
    public List<int> Order { get; set; } = new();
    /// <summary>Current position within <see cref="Order"/> (the server-driven cursor of the examination).</summary>
    public int Cursor { get; set; }

    public List<TestItemResult> Results { get; set; } = new();
}

/// <summary>One result line of a test attempt – usually one content atom of the exercise.</summary>
public class TestItemResult
{
    public int Id { get; set; }
    public int TestAttemptId { get; set; }
    public TestAttempt? TestAttempt { get; set; }
    /// <summary>
    /// Index of the content atom within the position's exercise – or <c>null</c> for a <b>wrong mention</b>:
    /// in a set-graded exercise (an unordered list) an answer that matches no open entry belongs to no atom.
    /// <para>
    /// That state carries meaning, so it must never be coalesced away: a <c>?? 0</c> would turn such a line
    /// into an answer to the first entry and let it score against it. Every reader filters on
    /// <c>ItemIndex is not null</c> instead.
    /// </para>
    /// </summary>
    public int? ItemIndex { get; set; }
    public int StageValue { get; set; }
    public string? GivenAnswer { get; set; }
    public bool WasCorrect { get; set; }
    /// <summary>
    /// Why the typed answer was wrong, fixed when it is graded (B-732); <c>null</c> for a right answer, a pick, a
    /// self-assessment and a question not answered. Handed on to the answer history on submission.
    /// </summary>
    public AnswerErrorKind? ErrorKind { get; set; }
    /// <summary>
    /// Letter hints used. <b>Set by no path</b> and therefore always 0 – the column only remains because it is
    /// part of the contract through <c>ItemResultDto</c>; removing it would break the contract and therefore
    /// does not belong in a purely structural rebuild. Either fill it (the hints do exist during delivery) or
    /// drop it together with the DTO.
    /// </summary>
    public int HintsUsed { get; set; }
}
