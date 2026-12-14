namespace Pugling.Contracts.Student;

// Contract of the final test of a study plan position. Strictly server-driven (class-test mode):
// one question after another through the attempt cursor, no going back, feedback only on completion.

/// <summary>
/// An exam question – without the solution, except at stages that reveal it by design. Deliberately
/// <b>without</b> an image: the exam shows none, and a field that is always null is the kind of silent lie
/// the API otherwise rejects with <c>unknown_field</c>.
///
/// <c>GapIndex</c> is no such lie: it names the asked placeholder <c>{{n}}</c> of <c>Prompt</c> and is null
/// only for types whose atoms already stand on their own. The exam needs it just as much as the practice
/// card – it is where a child gets stuck for good, because there is no going back.
///
/// <c>AnyOrder</c> likewise: it says that any entry not yet named counts (a set instead of a sequence). The
/// exam is where that matters most – there is no second try, so a card whose rule the child has to guess is
/// lost for good.
///
/// <c>Type</c> is the exercise type key, as the practice card has carried all along: the renderer needs it to
/// tell an <b>ordered</b> list (where "entry 8" is the address of the card) from a vocabulary card, and both
/// arrive with the same fields otherwise.
///
/// <c>RevealAlternatives</c> lists the equally valid answers beside <c>Reveal</c> and is set exactly where
/// <c>Reveal</c> is – see <see cref="PracticeCard"/>.
///
/// <c>AnswerPattern</c> (B-66) is the letter-box mask, same as on <see cref="PracticeCard"/> – the exam's
/// letter boxes fix punctuation/spacing exactly like practice does.
///
/// <c>Decoding</c> (B-93) is the word-for-word decoding (Birkenbihl), same as <see cref="PracticeCard"/> –
/// the exam must not show less material than practice, or it would be the harder task with less to go on.
///
/// <c>LetterTiles</c> (B-05) are the scrambled letters, same as on <see cref="PracticeCard"/>, shuffled once per attempt.
///
/// Unlike <see cref="PracticeCard"/> there is deliberately no hint (B-544): the exam measures, so a field that
/// could carry help is not part of its contract.
///
/// <c>DictationSpokenAnswer</c>/<c>DictationLang</c> (B-597) are set only on the dictation stage of a vocabulary card
/// without a recording: the learnt word the device reads aloud, and the language to read it in. <b>This is the answer,
/// handed out before the answer</b> - a deliberate exception to the anti-cheat rule (B-597 decision 9), because without
/// it no word of the stock could be dictated. The client never shows it as text; without a voice for the language it
/// plays the card as free text from the German <c>Prompt</c>.
///
/// <c>KeyboardLang</c> (B-661) is the language the learner types in on this exercise: the learnt language of its
/// textbook series. The client offers the special characters of that language as an on-screen bar, so a phone keyboard
/// without "î" never blocks a word. It names a character set, not an answer; <c>null</c> = no bar.
///
/// <c>SetAnswer</c> (B-712): the answer is a solution set, entered in separate fields - as on the practice card.
///
/// <c>AnswerFields</c>/<c>AnswerPatterns</c> (B-625): the answer of a word-list entry with several forms or meanings
/// ("quel / quelle / quels / quelles") is typed one part per field, in any order - <c>AnswerFields</c> is how many
/// fields, <c>AnswerPatterns</c> one letter-box mask per field on the letter-box stage. Both <c>null</c> for an answer of
/// one part (one field, <c>AnswerPattern</c> as before). A field count and masks, never the parts' text.
/// </summary>
public record TestItem(int ItemIndex, string? Prompt, int Stage, string? Reveal, int? AnswerLength,
    IReadOnlyList<string>? Choices, string? AudioUrl, int? GapIndex = null, string? Passage = null,
    bool AnyOrder = false, string? Type = null, IReadOnlyList<string>? RevealAlternatives = null,
    string? AnswerPattern = null, IReadOnlyList<WordPair>? Decoding = null, IReadOnlyList<string>? LetterTiles = null,
    IReadOnlyList<string>? CueBox = null, string? DictationSpokenAnswer = null, string? DictationLang = null,
    string? KeyboardLang = null, bool SetAnswer = false, int? AnswerFields = null, IReadOnlyList<string>? AnswerPatterns = null);

/// <summary>
/// Response of the test start. Class-test mode is strictly server-driven: <b>no</b> questions are sent
/// in bulk, only the metadata. The client fetches the questions one at a time via the <c>next</c> endpoint (no going back).
/// </summary>
public record AttemptResponse(int AttemptId, int PlanId, int PositionId, DateOnly Day, int Stage, int TotalItems);

/// <summary>Start payload of the class test. <c>Day</c> only for backfilling (supervisor); otherwise today.</summary>
public record StartTestDto(int? Stage, DateOnly? Day);

/// <summary>The next exam question (or <c>Done</c>), server-driven via the attempt cursor – without the solution.</summary>
public record TestNextResponse(TestItem? Item, bool Done, int Cursor, int Total);

/// <summary>Confirmation of a submitted exam answer – deliberately WITHOUT correctness (feedback only at completion).</summary>
public record AnswerAck(bool Done, int Cursor, int Total);

/// <summary>A single result within the completed attempt.</summary>
public record ItemResultDto(int ItemIndex, string? GivenAnswer, bool WasCorrect, int HintsUsed);

/// <summary>A test attempt with all individual results.</summary>
/// <param name="Id"></param>
/// <param name="PlanId"></param>
/// <param name="PositionId"></param>
/// <param name="Day"></param>
/// <param name="Stage"></param>
/// <param name="StartedAt"></param>
/// <param name="CompletedAt"></param>
/// <param name="TotalItems"></param>
/// <param name="CorrectItems"></param>
/// <param name="ScorePercent"></param>
/// <param name="Passed">The attempt's own finding at hand-in.</param>
/// <param name="Results"></param>
/// <param name="CorrectedItems">
/// Wrongly graded answers a supervisor confirmed as justified (B-768), or <c>null</c> without one; the results keep their
/// own grading.
/// </param>
/// <param name="PassedAfterCorrection">
/// Passed once the corrections count - what the duty and the missions read - or <c>null</c> without a correction.
/// </param>
public record AttemptDetail(int Id, int PlanId, int PositionId, DateOnly Day, int Stage, DateTime StartedAt,
    DateTime? CompletedAt, int TotalItems, int CorrectItems, int ScorePercent, bool Passed,
    IReadOnlyList<ItemResultDto> Results, int? CorrectedItems, bool? PassedAfterCorrection);

/// <summary>A submitted exam answer: typed (<paramref name="GivenAnswer"/>) or self-assessed (<paramref name="WasKnown"/>).</summary>
public record AnswerDto(int ItemIndex, string? GivenAnswer, bool? WasKnown, IReadOnlyList<string>? GivenParts = null);

/// <summary>Bulk submission of the test (alternative to individual submission via the <c>answer</c> endpoint).</summary>
public record SubmitDto(List<AnswerDto>? Answers);

/// <summary>
/// Evaluation of a single exam question – here the solution is disclosed. Carries <c>GapIndex</c> for the
/// same reason the question does: without it the review screen lists one identical line per gap, which is
/// the very confusion the exam just resolved.
/// <para>
/// <c>Misspelled</c> marks a wrong typed answer that is the right word with a small spelling slip (B-524). It is
/// display only - the item stays wrong and counts as wrong in the score.
/// </para>
/// <para>
/// <c>Knowledge</c> (B-1158) is how this answer moved the knowledge grade of its word. It rides on the result and not on the
/// per-question acknowledgement: the test does not reveal a verdict while it runs.
/// </para>
/// <para>
/// <c>FieldResults</c> (B-625): per field of a card with several fields, whether it hit a part. The item is right only
/// when every part is hit - the test does not count a partial answer half.
/// </para>
/// </summary>
public record ItemOutcome(int ItemIndex, string Prompt, string Expected, string? GivenAnswer, bool WasCorrect,
    int? GapIndex = null, bool Misspelled = false, KnowledgeJump? Knowledge = null, IReadOnlyList<bool>? FieldResults = null);

/// <summary>
/// Overall result of the class test incl. pass threshold.
///
/// <see cref="WrongMentions"/> only fills up for the set-graded types (an unordered list): an answer that
/// matched no open entry belongs to no <see cref="ItemOutcome"/>, because the outcomes are keyed by entry
/// there. Without this list the review screen would show what the child <i>forgot</i> but silently drop what
/// it actually typed.
///
/// <see cref="AttemptsRemaining"/> is the daily test attempts left after this one (never negative) - lets
/// the result screen decide on its own whether to offer "try again" instead of the child hitting a
/// rejection after an already-spent click. For a supervisor attempt this is always <c>MaxTestAttemptsPerDay</c>:
/// the daily cap never applies to them, so the value is filler here, not a statement about attempts
/// actually left.
///
/// <see cref="Loot"/> (B-1154) is what this attempt brought the child: the goal reward, missions, awards and the chest it
/// earned, summed from the ledger.
/// </summary>
public record SubmitResponse(int AttemptId, int Stage, int TotalItems, int CorrectItems,
    int ScorePercent, bool Passed, int PassPercent, IReadOnlyList<ItemOutcome> Items, int AttemptsRemaining,
    IReadOnlyList<string>? WrongMentions = null, LootSummary? Loot = null);
