namespace Pugling.Api.Exercises;

/// <summary>
/// The help forms of a type that asks a prompt for one typed answer and has no stage selection of its own (B-1561):
/// rule tasks and translations. Never a position's stage - only the session of a learn round holds one, for a card the
/// child made easier. The values lie far above every stage enum, so no stored stage of such a position can mean one.
/// </summary>
public enum HelpStage
{
    /// <summary>The answer typed freely - the form every other stage of these types has, and the ladder's first rung.</summary>
    FreeText = 100,
    /// <summary>Letter boxes that show each word's length and the first letter of every word of two letters or more.</summary>
    WordStarts = 101,
    /// <summary>
    /// The answer's pieces to put in order: the words of a sentence of three words or more, otherwise the scrambled
    /// letters of one or two short words. An answer that offers neither has no such form.
    /// </summary>
    Sort = 102,
}

/// <summary>
/// Base of the types whose cards can be made easier along <see cref="HelpStage"/> (B-1561). The help is derived from
/// the solution alone, so the author maintains nothing for it.
/// </summary>
public abstract class HelpLadderExerciseType : ExerciseTypeBase
{
    /// <summary>From this many words on a sentence is sorted word by word instead of letter by letter.</summary>
    public const int MinSortedWords = 3;

    /// <inheritdoc/>
    public override IReadOnlyList<int> EaseLadder { get; } =
        [(int)HelpStage.FreeText, (int)HelpStage.WordStarts, (int)HelpStage.Sort];

    /// <summary>
    /// The word starts on their rung. An answer that cannot be sorted is free text on the sort rung - a form the card
    /// already showed, so <c>PositionPlayService.EasierStage</c> never offers it.
    /// </summary>
    public override (int? LetterBoxLength, string? AudioUrl, string? ImageUrl, string? AnswerPattern) StageFacets(ContentItem item, int stage) =>
        (HelpStage)stage == HelpStage.WordStarts && !string.IsNullOrWhiteSpace(item.Answer)
            ? (item.Answer.Length, null, null, StageMechanics.WordStartPattern(item.Answer))
            : (null, null, null, null);

    /// <inheritdoc/>
    public override string? LetterTileSource(ContentItem item, int stage) =>
        (HelpStage)stage == HelpStage.Sort && Words(item).Length < MinSortedWords && StageMechanics.IsScramblable(item.Answer)
            ? item.Answer
            : null;

    /// <inheritdoc/>
    public override IReadOnlyList<string>? WordTiles(ContentItem item, int stage) =>
        (HelpStage)stage == HelpStage.Sort && Words(item) is { Length: >= MinSortedWords } words ? words : null;

    private static string[] Words(ContentItem item) =>
        item.Answer.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
