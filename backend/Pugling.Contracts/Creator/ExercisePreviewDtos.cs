namespace Pugling.Contracts.Creator;

// Contract of the preview mode ("try it out"): the supervisor/teacher plays a catalog exercise through
// without side effects. Deliberately its own records next to the child's play view - preview always reveals the answer.

/// <summary>
/// A problem presented in test mode. <c>Reveal</c> carries the revealed solution for self-assessment
/// (<c>null</c> for typed stages); <c>AnswerLength</c> is only set for vocabulary letter boxes.
/// <c>Passage</c> is the exercise-wide material the question is about (reading text, grammar instruction) –
/// the same field the child's card carries, because a preview that shows less than the child gets is a
/// reassurance rather than a check. <c>Prompt</c> is nullable for the same reason in reverse: where the
/// child hears the word instead of reading it, the supervisor must too, or they cannot notice a silent
/// recording. <c>AnyOrder</c> follows from the same principle: the preview grades an unordered list as a set,
/// so it must also <i>say</i> so – otherwise the supervisor sees identical prompts, blames the exercise, and
/// the trial run they assign on contradicts the exam. <c>RevealAlternatives</c> holds the equally valid answers
/// beside <c>Reveal</c>, so the author sees what the child will be shown as "also correct". <c>Decoding</c> is
/// the word-for-word decoding (Birkenbihl) for the same reason: whoever maintains it has to be able to check it
/// the way the child receives it. <c>AnswerPattern</c> (B-66) is the letter-box mask, same as the child's card -
/// the preview must show the same fixed punctuation/spacing, not a bare length. <c>LetterTiles</c> (B-05) are the
/// scrambled letters of the scramble stage, same as the child's card.
///
/// <c>DictationSpokenAnswer</c>/<c>DictationLang</c> (B-597) are set only on the dictation stage of a vocabulary card
/// without a recording: the learnt word the device reads aloud, and the language to read it in. <b>This is the answer,
/// handed out before the answer</b> - a deliberate exception to the anti-cheat rule (B-597 decision 9), because without
/// it no word of the stock could be dictated. The client never shows it as text; without a voice for the language it
/// plays the card as free text from the German <c>Prompt</c>.
///
/// <c>SetAnswer</c> (B-712): the answer is a solution set, entered in separate fields - as on the child's card.
///
/// <c>AnswerFields</c>/<c>AnswerPatterns</c> (B-625): the answer of a word-list entry with several forms or meanings
/// ("quel / quelle / quels / quelles") is typed one part per field, in any order - <c>AnswerFields</c> is how many
/// fields, <c>AnswerPatterns</c> one letter-box mask per field on the letter-box stage. Both <c>null</c> for an answer of
/// one part (one field, <c>AnswerPattern</c> as before). A field count and masks, never the parts' text.
/// </summary>
public record PreviewItem(int ItemIndex, string? Prompt, int? GapIndex, string? Hint, int? AnswerLength, string? Reveal,
    IReadOnlyList<string>? Choices, string? AudioUrl, string? Passage = null, bool AnyOrder = false,
    IReadOnlyList<string>? RevealAlternatives = null, IReadOnlyList<WordPair>? Decoding = null,
    string? AnswerPattern = null, IReadOnlyList<string>? LetterTiles = null, IReadOnlyList<string>? CueBox = null,
    string? DictationSpokenAnswer = null, string? DictationLang = null, bool SetAnswer = false, int? AnswerFields = null,
    IReadOnlyList<string>? AnswerPatterns = null);

/// <summary>
/// The playable state of an exercise in test mode: type, chosen stage, whether typed, the problems and
/// – for trying out – the query forms toggleable for this exercise type (<see cref="Stages"/>).
/// <see cref="Gradable"/> is <c>false</c> for a read-only view (an essay's writing task): there is nothing to
/// answer or check, so a client shows the item and offers no grading.
/// </summary>
public record PreviewData(string Type, int Stage, bool Typed, IReadOnlyList<StageOption> Stages, IReadOnlyList<PreviewItem> Items,
    bool Gradable = true);

/// <summary>An answer from the supervisor: typed (<paramref name="GivenAnswer"/>) or self-assessment (<paramref name="WasKnown"/>).</summary>
public record PreviewAnswer(int ItemIndex, string? GivenAnswer, bool? WasKnown, IReadOnlyList<string>? GivenParts = null);

/// <summary>
/// Individual evaluation including the expected solution (in test mode the solution is always disclosed).
/// <c>Misspelled</c> marks a wrong typed answer that is the right word misspelled - display only, as in
/// <c>ItemOutcome</c> (B-524). <c>GapIndex</c> names the asked placeholder of a cloze <c>Prompt</c>: every gap shares
/// the whole text, and without it a result list repeats that text with nothing to tell the rows apart.
/// <c>FieldResults</c> (B-625): per field of a card with several fields, whether it hit a part.
/// </summary>
public record PreviewItemOutcome(int ItemIndex, string Prompt, string Expected, string? GivenAnswer, bool WasCorrect,
    bool Misspelled = false, int? GapIndex = null, IReadOnlyList<bool>? FieldResults = null);

/// <summary>Overall result of a test-mode run.</summary>
public record PreviewResult(int Total, int Correct, int ScorePercent, IReadOnlyList<PreviewItemOutcome> Items);

/// <summary>
/// Body of the test-mode check: the submitted answers and – if toggled – the query form.
/// Deliberately not named <c>CheckDto</c>: that name is used by the stateless catalog check of the exercise type.
/// </summary>
public record PreviewCheckDto(List<PreviewAnswer> Answers, int? Stage = null);
