using System.Text.Json.Serialization;

namespace Pugling.Contracts;

// Config schemas per exercise type.
// Stored as JSON in Exercise.ConfigJson, but transferred typed in the API
// as part of ExercisePayload<TConfig> / ExerciseResponse<TConfig>.
// Every type = its own path + its own Swagger schema.
//
// They live in Pugling.Contracts so that the server (Pugling.Api) and the client projects
// (creator/supervisor) share the same config types over the wire.

/// <summary>Question with optional answer choices (empty = free text).</summary>
public record Question(string Prompt, List<string>? Choices, string Answer);

/// <summary>
/// How many words one vocabulary exercise of the catalog holds (B-596): enough to fill a session, few enough not to
/// become a wall of words. Counted in words (items), not cards - "both" doubles the cards, the daily dose caps those.
/// </summary>
public static class VocabularyLimits
{
    /// <summary>
    /// Below this a vocabulary exercise is assigned to a study plan only on an explicit <c>AllowShortList</c>; creating
    /// it shorter stays possible, because "create first, fill later" is a wanted path.
    /// </summary>
    public const int MinWords = 5;

    /// <summary>
    /// No creator route lets a vocabulary exercise grow above this. Existing longer exercises stay storable as long as
    /// they do not grow; the weak-word review (up to 25) is a daily packet, not a catalog unit, and is exempt.
    /// </summary>
    public const int MaxWords = 10;
}

/// <summary>
/// Vocabulary exercise. References entries of the vocabulary store via <see cref="Refs"/> (by <see cref="VocabRef.VocabularyId"/>),
/// so the same vocabulary item can be linked across multiple exercises and maintained centrally. Inline <see cref="Items"/>
/// without their own <see cref="VocabItem.VocabularyId"/> are automatically created in the store and linked on save –
/// this guarantees every used vocabulary item lives in the store. <see cref="SourceLang"/>/<see cref="TargetLang"/> are
/// needed for this (the store key is formed from language + word + translation).
/// </summary>
public class VocabularyConfig
{
    /// <summary>Query direction: front-to-back | back-to-front | both.</summary>
    public string Direction { get; set; } = "front-to-back";
    /// <summary>Language code of the source language (e.g. "en"); needed to create inline <see cref="Items"/> in the store.</summary>
    public string SourceLang { get; set; } = "";
    /// <summary>Language code of the target language (e.g. "de"); needed to create inline <see cref="Items"/> in the store.</summary>
    public string TargetLang { get; set; } = "";
    /// <summary>
    /// The exercise trains the article (B-421): a typed answer must carry it. Default <c>false</c> - then a leading
    /// article of the answer's language may be left out ("Stadt" for "die Stadt"), in practice and test alike.
    /// </summary>
    public bool ArticleRequired { get; set; }
    /// <summary>References to vocabulary store entries (by ID; the response adds the link).</summary>
    public List<VocabRef>? Refs { get; set; }
    /// <summary>Inline vocabulary items; without <see cref="VocabItem.VocabularyId"/> they are automatically created in the store on save.</summary>
    public List<VocabItem> Items { get; set; } = new();
}

/// <summary>
/// Reference to a vocabulary store entry. The <paramref name="VocabularyId"/> is persisted (and – as a reading aid –
/// optionally the <paramref name="Key"/>). <paramref name="Self"/> is a purely derived HATEOAS link
/// (<c>/api/v1/creator/vocabulary/{id}</c>) that is only populated in responses and never stored.
/// </summary>
[JsonConverter(typeof(VocabRefJsonConverter))]
public record VocabRef(int VocabularyId, string? Key = null, string? Self = null);

/// <summary>
/// Inline vocabulary item – the same input shape as the item endpoint (<c>VocabItemInput</c>): word via
/// <paramref name="VocabularyId"/> (existing store entry; <paramref name="Front"/>/<paramref name="Back"/>
/// then come from the store) <b>or</b> inline via <paramref name="Front"/>/<paramref name="Back"/> (created/found
/// in the store on save). Both are therefore optional; an item needs either the
/// <paramref name="VocabularyId"/> or Front <i>and</i> Back. <paramref name="Self"/> is the derived, read-only
/// populated HATEOAS link.
/// </summary>
public record VocabItem(string? Front = null, string? Back = null, string? Hint = null,
    int? VocabularyId = null, [property: JsonPropertyName("_self")] string? Self = null, string? Explanation = null);

/// <summary>Reading comprehension: text + comprehension questions.</summary>
public class ReadingConfig
{
    /// <summary>The text to be read.</summary>
    public string Text { get; set; } = "";
    /// <summary>Questions about the text – they are the graded content atoms of the exercise.</summary>
    public List<Question> Questions { get; set; } = new();
}

/// <summary>Cloze: text with placeholders {{1}}, {{2}} … + solutions.</summary>
public class ClozeConfig
{
    /// <summary>The text with placeholders <c>{{1}}</c>, <c>{{2}}</c> … at the gap positions.</summary>
    public string Text { get; set; } = "";
    /// <summary>The gaps; their <c>Index</c> refers to the placeholder of the same name in the text.</summary>
    public List<Gap> Gaps { get; set; } = new();
    /// <summary>Optional word pool to choose from.</summary>
    public List<string>? WordBank { get; set; }
    /// <summary>
    /// Extra meanings in the cue box (B-524): words in the hint language that solve no gap, so the box offers more
    /// meanings than there are gaps. Curated on purpose - word families ("racism"/"racist") test the word class,
    /// which a generated pool would hit only by chance. Shown only on the stage <c>CueBoxFreeText</c>.
    /// </summary>
    public List<string>? CueDistractors { get; set; }
}
/// <summary>
/// A gap. If <paramref name="VocabKey"/> is set, the solution comes from the vocabulary store
/// (the entry's word), centrally maintainable; the inline <paramref name="Answer"/> remains a fallback for
/// gaps without a store reference. This allows building a cloze from the maintained vocabulary.
/// <paramref name="Answer"/> is required even with a store reference - send <c>""</c> there; <c>null</c> is a validation error.
/// <para>
/// <paramref name="Form"/> is the word as the sentence needs it ("patients", "debates") when it differs from the
/// store entry's base form. If set and not blank it is the solution - with or without a store reference - and the
/// base form alone is wrong (B-524); the store entry still supplies the meaning and the link to the learning
/// progress. A gap whose store entry is missing stays unsolvable either way: without the entry it has no meaning.
/// </para>
/// <para>
/// <paramref name="Distractors"/> (B-599) are the wrong options of this gap on the stage "choice per gap" - the fine
/// differences an author wants asked ("doesn't she" beside "don't she"). Without them the other gaps' solutions are
/// offered. Only that stage reads them.
/// </para>
/// <para>
/// <paramref name="Prompt"/> (B-633) is the author's own German prompt of this gap - the teacher's sentence ("Während des
/// Films schlief ich ein.") or word ("Richtung Osten"). If set and not blank it is the gap's hint and beats the store's
/// translation, and the card shows it openly above the text: it is the task, not help. A gap without a sentence (text
/// just <c>{{1}}</c>) plus a prompt is a single-word task. A translation, not a solution: the child is meant to see it.
/// </para>
/// <para>
/// <paramref name="Decoding"/> (B-650) is the word-for-word decoding (Birkenbihl) of the sentence the gap stands in, with
/// the gap filled: the learnt word over its literal gloss. The card carries it as a reading aid below the sentence; the
/// server blanks the learnt word of every pair that spells a solution of any gap of the text and keeps the gloss as the
/// hint ("Tom rennt heim"). A card whose own solution has no pair in it gets no decoding at all, and the cue-box stage
/// gets none either (it withholds the meaning). A gloss that spells like its word (a cognate, "radio" - "Radio") stays a
/// hint that names the answer - accepted, as the store's translation was a hint before.
/// </para>
/// </summary>
public record Gap(int Index, string Answer, List<string>? Alternatives = null, string? VocabKey = null,
    string? Form = null, List<string>? Distractors = null, string? Prompt = null, List<WordPair>? Decoding = null);

/// <summary>Essay: writing prompt + constraints.</summary>
public class EssayConfig
{
    /// <summary>The writing prompt.</summary>
    public string Prompt { get; set; } = "";
    /// <summary>Minimum length in words (empty = no lower bound).</summary>
    public int? MinWords { get; set; }
    /// <summary>Maximum length in words (empty = no upper bound).</summary>
    public int? MaxWords { get; set; }
    /// <summary>Optional grading criteria.</summary>
    public List<RubricCriterion>? Rubric { get; set; }
}

/// <summary>A grading criterion of an essay.</summary>
/// <param name="Criterion">What is being assessed (e.g. "structure", "vocabulary").</param>
/// <param name="MaxScore">Maximum score this criterion can achieve.</param>
public record RubricCriterion(string Criterion, int MaxScore);

/// <summary>Listening comprehension: audio source + comprehension questions.</summary>
public class ListeningConfig
{
    /// <summary>URL / reference to the audio file.</summary>
    public string AudioUrl { get; set; } = "";
    /// <summary>Optional full transcript of the recording – for the creator only, never for the child (anti-cheat).</summary>
    public string? Transcript { get; set; }
    /// <summary>Questions about the recording – they are the graded content atoms of the exercise.</summary>
    public List<Question> Questions { get; set; } = new();
}

/// <summary>Grammar: transformation / rule-based tasks.</summary>
public class GrammarConfig
{
    /// <summary>Optional instruction covering all tasks (e.g. "Put the verb in the correct form").</summary>
    public string? Instruction { get; set; }
    /// <summary>The individual tasks – the graded content atoms of the exercise.</summary>
    public List<GrammarTask> Tasks { get; set; } = new();
}

/// <summary>A grammar task.</summary>
/// <param name="Prompt">The task statement, usually with a gap ("He ___ (to feed) the horse").</param>
/// <param name="Answer">The expected solution.</param>
/// <param name="RuleHint">Optional rule hint that may be shown after the answer.</param>
public record GrammarTask(string Prompt, string Answer, string? RuleHint = null);

/// <summary>Matching: pairs left ↔ right.</summary>
public class MatchingConfig
{
    /// <summary>Optional instruction covering all pairs.</summary>
    public string? Instruction { get; set; }
    /// <summary>The pairs to be matched – the graded content atoms of the exercise.</summary>
    public List<MatchPair> Pairs { get; set; } = new();
}

/// <summary>A pair to be matched.</summary>
/// <param name="Left">The given entry (left column).</param>
/// <param name="Right">The matching counterpart (right column).</param>
public record MatchPair(string Left, string Right);

/// <summary>Translation: sentences with expected translation.</summary>
public class TranslationConfig
{
    /// <summary>Source language as a language code (e.g. "en").</summary>
    public string SourceLang { get; set; } = "";
    /// <summary>Target language as a language code (e.g. "de").</summary>
    public string TargetLang { get; set; } = "";
    /// <summary>The sentence pairs – the graded content atoms of the exercise.</summary>
    public List<TranslationItem> Items { get; set; } = new();
}
/// <summary>
/// A translation pair. <paramref name="VocabularyId"/> refers to the associated store entry
/// (automatically created on save); <paramref name="Self"/> is the derived, read-only populated link.
/// <paramref name="Explanation"/> says why the translation reads as it does (B-1561); the child sees it only after the answer,
/// never before - it usually names words of the solution.
/// </summary>
public record TranslationItem(string Source, string Target, List<string>? Alternatives = null,
    int? VocabularyId = null, [property: JsonPropertyName("_self")] string? Self = null, string? Explanation = null);

/// <summary>Fixed arithmetic problems: manually maintained list of expression and expected solution.</summary>
public class ArithmeticConfig
{
    /// <summary>The fixed problems – the graded content atoms of the exercise.</summary>
    public List<ArithmeticProblem> Problems { get; set; } = new();
}
/// <summary>
/// A fixed arithmetic problem. <see cref="Tolerance"/> allows rounding leeway
/// (0 = exact solution expected), e.g. for divisions that don't come out evenly.
/// <para>
/// <see cref="Steps"/> (B-1551) is the worked solution: how the problem is solved, ending in its result. A child who
/// meets the problem for the first time in a learn round sees it on an introduction card, and again after a wrong answer;
/// the final test never shows it. Optional - a problem without it is asked straight away, as before.
/// </para>
/// </summary>
public record ArithmeticProblem(string Prompt, decimal Answer, decimal Tolerance = 0m, string? Steps = null);

/// <summary>
/// Quadratic equations to solve (B-710): the author enters only the coefficients, the server computes the solution set.
/// There is deliberately no solution field - the set comes from the solver, so it cannot contradict the coefficients.
/// </summary>
public class QuadraticEquationConfig
{
    /// <summary>The fixed equations - graded content atoms of the exercise, one solution set each.</summary>
    public List<QuadraticEquation> Equations { get; set; } = new();
    /// <summary>
    /// Task patterns (B-5103): each adds one atom after the fixed equations, whose numbers the server draws fresh every
    /// learning day, backwards from smooth solutions. The Leitner box then sits on the pattern, not on one fixed equation.
    /// </summary>
    public List<QuadraticPattern> Patterns { get; set; } = new();
}

/// <summary>
/// A pattern of quadratic equation a generator draws fresh numbers for (B-5103). The order is the atom order of the
/// exercise - append new values, never reorder, or a child's box would move to another pattern.
/// </summary>
public enum QuadraticPattern
{
    /// <summary>Pure quadratic <c>x² = e</c>: two opposite integer solutions.</summary>
    PureSquare,
    /// <summary>No absolute term <c>x² - d·x = 0</c>: the solutions are 0 and d.</summary>
    MissingAbsolute,
    /// <summary>Integer solutions of <c>x² + p·x + q = 0</c> (Vieta), neither of them 0.</summary>
    Vieta,
    /// <summary>Normal form with halves as solutions - the pq formula with decimals in p and q.</summary>
    PqFormula,
    /// <summary>A negative discriminant: the set of solutions is empty.</summary>
    NoSolution,
}
/// <summary>
/// One equation in normal form <c>A·x² + B·x + C = 0</c> with <c>A ≠ 0</c>. <see cref="Tolerance"/> is the leeway per
/// element of the solution set (inclusive); it also sets how many decimals the shown solution carries.
/// </summary>
public record QuadraticEquation(decimal A, decimal B, decimal C, decimal Tolerance = 0.01m);

/// <summary>Operation type of a generated problem.</summary>
public enum ArithmeticOperation
{
    /// <summary>Addition.</summary>
    Addition,
    /// <summary>Subtraction – whether a negative result is allowed is controlled by <see cref="ArithmeticDrillConfig.AllowNegativeResults"/>.</summary>
    Subtraction,
    /// <summary>Multiplication.</summary>
    Multiplication,
    /// <summary>Division – whether it must divide evenly is controlled by <see cref="ArithmeticDrillConfig.DivisionMustBeWhole"/>.</summary>
    Division,
}

/// <summary>
/// Rules for randomly generated arithmetic problems. Only the rules are stored;
/// the concrete problems are generated by the server per request (see ArithmeticDrillController.Generate).
/// </summary>
public class ArithmeticDrillConfig
{
    /// <summary>Allowed operation types; one is chosen at random per problem.</summary>
    public List<ArithmeticOperation> Operations { get; set; } = new() { ArithmeticOperation.Addition };
    /// <summary>Smallest operand (inclusive).</summary>
    public int MinOperand { get; set; } = 1;
    /// <summary>Largest operand (inclusive).</summary>
    public int MaxOperand { get; set; } = 10;
    /// <summary>Number of problems generated per run.</summary>
    public int ProblemCount { get; set; } = 10;
    /// <summary>Whether subtractions may yield a negative result. Default: no.</summary>
    public bool AllowNegativeResults { get; set; }
    /// <summary>Whether divisions must come out without a remainder (integer result).</summary>
    public bool DivisionMustBeWhole { get; set; } = true;
    /// <summary>Optional fixed seed for reproducible runs (empty = true randomness).</summary>
    public int? Seed { get; set; }
}

/// <summary>
/// A list to be memorized (e.g. "the 16 German states"). By default, grading only checks
/// whether the entries were named – order only counts if <see cref="Ordered"/> is set.
/// </summary>
public class ListConfig
{
    /// <summary>Optional instruction/question (e.g. "Name all 16 German states").</summary>
    public string? Instruction { get; set; }
    /// <summary>Whether order counts for grading.</summary>
    public bool Ordered { get; set; }
    /// <summary>The entries to be named – the graded content atoms of the exercise.</summary>
    public List<ListEntry> Items { get; set; } = new();
}
/// <summary>A list entry; <paramref name="Alternatives"/> allows acceptable synonyms/spellings.</summary>
public record ListEntry(string Value, List<string>? Alternatives = null);

/// <summary>
/// Birkenbihl method: a text in the language being learned is decoded word for word into the
/// native language, independent of grammar. Each sentence additionally has a
/// natural, grammatically correct translation so the meaning is clear. Learning happens
/// through reading/listening to the decoding – the method deliberately forgoes active testing
/// (which is why this type has no <c>/check</c>; points are awarded for working through it).
/// </summary>
public class BirkenbihlConfig
{
    /// <summary>Language code of the language being learned – the sentences are in it (e.g. "en"). Must match the vocabulary store.</summary>
    public string LearningLang { get; set; } = "";
    /// <summary>Language code of the native language (glosses + translation, e.g. "de"). Must match the vocabulary store.</summary>
    public string NativeLang { get; set; } = "";
    /// <summary>Next <see cref="BirkenbihlSentence.SentenceId"/> to be assigned (monotonic, no recycling of deleted IDs).</summary>
    public int NextSentenceId { get; set; }
    /// <summary>
    /// Next <see cref="WordPair.WordId"/> to be assigned. Deliberately unique <b>exercise-wide</b> (not per sentence),
    /// so the swap endpoint <c>.../words/{wordId}</c> uniquely addresses a word without a sentence segment.
    /// </summary>
    public int NextWordId { get; set; }
    /// <summary>The sentences of the text in reading order.</summary>
    public List<BirkenbihlSentence> Sentences { get; set; } = new();
}

/// <summary>
/// A sentence of the Birkenbihl exercise: the original sentence in the language being learned (<paramref name="LearningSentence"/>),
/// its position-accurate word-for-word decoding (<paramref name="Decoding"/>), and a natural,
/// grammatically correct translation (<paramref name="NaturalTranslation"/>).
/// </summary>
public record BirkenbihlSentence(int SentenceId, string LearningSentence, string NaturalTranslation, List<WordPair> Decoding);

/// <summary>
/// A word tuple of the decoding: <paramref name="LearningWord"/> of the language being learned → literal native-language
/// gloss <paramref name="Gloss"/>. <paramref name="Gloss"/>/<paramref name="VocabularyId"/> are <c>null</c> if
/// the word is not (yet) in the vocabulary store and no manual gloss was set. <paramref name="WordId"/>
/// is unique exercise-wide (see <see cref="BirkenbihlConfig.NextWordId"/>).
/// </summary>
public record WordPair(int WordId, string LearningWord, string? Gloss, int? VocabularyId,
    [property: JsonPropertyName("_self")] string? Self = null);
