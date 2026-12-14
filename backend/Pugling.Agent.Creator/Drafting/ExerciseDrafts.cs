namespace Pugling.Agent.Creator.Drafting;

// The draft shapes the language model fills in. Deliberately NOT the contract configs themselves:
// those carry technical fields (ids, store references, HATEOAS links, counters) that no model may
// invent. The drafts are flat and minimal - the smaller the JSON schema, the more reliably local
// models return valid answers. Translating draft → config is each strategy's job, not the model's.

/// <summary>Draft of a vocabulary exercise: title plus the word pairs.</summary>
/// <param name="Title">Descriptive German title of the exercise.</param>
/// <param name="Items">The word pairs in learning order.</param>
public sealed record VocabularyDraft(string Title, List<VocabularyDraftItem> Items);

/// <summary>A word pair.</summary>
/// <param name="Front">Word in the language being learned.</param>
/// <param name="Back">Translation in the native language.</param>
/// <param name="Hint">Optional short memory aid (mnemonic, context).</param>
/// <param name="Explanation">
/// Optional (B-1565): one example sentence in the learning language that uses the word and, where the word has one, says its
/// part of speech and gender. Shown to the child only after the answer. Kept only if it contains the word (C# decides).
/// </param>
public sealed record VocabularyDraftItem(string Front, string Back, string? Hint, string? Explanation = null);

/// <summary>
/// Draft of a cloze text. The answers stand in square brackets inside the text; <see cref="ClozeMarkup"/> derives
/// placeholders, gaps and word bank from it - the model no longer numbers anything.
/// </summary>
/// <param name="Title">Descriptive German title of the exercise.</param>
/// <param name="Text">Running text with every answer in brackets: <c>We [went] (go) to the Tower.</c></param>
/// <param name="Distractors">Wrong but plausible words for the word bank; never one of the answers.</param>
/// <param name="GapDistractors">
/// Optional (B-601): wrong, similar forms per gap for the stage "choice per gap" (<c>Gap.Distractors</c>), up to
/// <see cref="ClozeStrategy.MaxGapDistractors"/> each. Cleaned in C# - never one of the gap's own accepted spellings.
/// </param>
public sealed record ClozeDraft(string Title, string Text, List<string>? Distractors, List<ClozeGapDistractors>? GapDistractors = null);

/// <summary>The wrong forms the model proposes for one gap of a cloze draft (B-601).</summary>
/// <param name="Gap">The gap's number as in the text, counted from 1.</param>
/// <param name="Words">Wrong but similar forms of that gap's answer.</param>
public sealed record ClozeGapDistractors(int Gap, List<string>? Words);

/// <summary>Draft of a translation exercise.</summary>
/// <param name="Title">Descriptive German title of the exercise.</param>
/// <param name="Items">The sentence pairs.</param>
public sealed record TranslationDraft(string Title, List<TranslationDraftItem> Items);

/// <summary>A sentence pair.</summary>
/// <param name="Source">Sentence in the source language.</param>
/// <param name="Target">Expected translation.</param>
/// <param name="Alternatives">Further accepted translations.</param>
/// <param name="Explanation">Optional (B-1566): one short German sentence on why this sentence is translated this way - the
/// case the sentence shows, not the general rule. Shown to the child only after the answer.</param>
public sealed record TranslationDraftItem(string Source, string Target, List<string>? Alternatives, string? Explanation = null);

/// <summary>Draft of a grammar exercise.</summary>
/// <param name="Title">Descriptive German title of the exercise.</param>
/// <param name="Instruction">German work instruction for the child.</param>
/// <param name="Tasks">The individual tasks.</param>
public sealed record GrammarDraft(string Title, string Instruction, List<GrammarDraftTask> Tasks);

/// <summary>A grammar task.</summary>
/// <param name="Prompt">Task prompt/source sentence.</param>
/// <param name="Answer">The expected answer.</param>
/// <param name="RuleHint">Short hint at the underlying rule.</param>
public sealed record GrammarDraftTask(string Prompt, string Answer, string? RuleHint);

/// <summary>Draft of an arithmetic exercise (B-1552): numbers and worked solutions, no task text and no result.</summary>
/// <param name="Title">Descriptive German title of the exercise.</param>
/// <param name="Tasks">The individual tasks.</param>
public sealed record ArithmeticDraft(string Title, List<ArithmeticDraftTask> Tasks);

/// <summary>One vertex-form task: the question kind and the numbers of <c>f(x) = a(x − d)² + e</c>.</summary>
/// <param name="Kind">One of <see cref="VertexForm.Kinds"/>.</param>
/// <param name="A">Leading coefficient, not 0.</param>
/// <param name="D">Shift in x (the vertex lies at x = d).</param>
/// <param name="E">Shift in y (the vertex lies at y = e).</param>
/// <param name="X">The point of <see cref="VertexForm.ValueAt"/>; otherwise omitted.</param>
/// <param name="Steps">The worked solution, one line per step; the last line is the result.</param>
public sealed record ArithmeticDraftTask(string Kind, decimal A, decimal D, decimal E, decimal? X, string Steps);
