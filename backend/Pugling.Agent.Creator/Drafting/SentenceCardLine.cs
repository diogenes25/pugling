using System.Text.RegularExpressions;
using Pugling.Agent.Creator.Briefing;

namespace Pugling.Agent.Creator.Drafting;

/// <summary>
/// The word-for-word line of a school-test gap (B-1421): the store's decoding of the solved sentence, with the gap's word
/// as one pair that carries the gap's own store entry. The server blanks that pair's word on the card and keeps its gloss
/// as the hint (B-650); a line without the gap's pair would reach the child not at all, so it is not built.
/// </summary>
public static partial class SentenceCardLine
{
    /// <summary>
    /// The line for <paramref name="answer"/> (the sentence form in the gap) of store entry <paramref name="pair"/>, or
    /// <c>null</c> when no word of the decoding spells the answer. The gap's pair takes the entry's meaning, not the
    /// decoder's guess: the gap names its entry, a homonym in the store must not swap the hint.
    /// </summary>
    public static List<WordPair>? From(IReadOnlyList<DecodedWord> words, string answer, VocabPair pair)
    {
        var line = words.Select(w => new WordPair(0, w.LearningWord, w.Gloss, w.VocabularyId)).ToList();
        var wanted = Tokens(answer);
        if (wanted.Count == 0) return null;

        // A phrase ("get up") is several tokens of the decoding; it becomes one pair, as the solution is one answer.
        for (var start = 0; start + wanted.Count <= line.Count; start++)
        {
            if (!wanted.Select((t, i) => string.Equals(line[start + i].LearningWord, t, StringComparison.OrdinalIgnoreCase)).All(x => x))
                continue;
            var spelled = string.Join(" ", line.Skip(start).Take(wanted.Count).Select(p => p.LearningWord));
            line.RemoveRange(start, wanted.Count);
            line.Insert(start, new WordPair(0, spelled, pair.Translation, pair.VocabularyId));
            return line;
        }

        // An elision keeps the article inside the token ("l'école"); the server blanks such a pair by its parts too.
        if (wanted.Count == 1)
        {
            var index = line.FindIndex(p => p.LearningWord.Split('\'', '’')
                .Any(part => string.Equals(part, wanted[0], StringComparison.OrdinalIgnoreCase)));
            if (index >= 0)
            {
                line[index] = new WordPair(0, line[index].LearningWord, pair.Translation, pair.VocabularyId);
                return line;
            }
        }
        return null;
    }

    // The decoder's tokenization (BirkenbihlDecodingService.Tokenize): letters and digits with a word-internal apostrophe.
    private static List<string> Tokens(string text) => [.. WordToken().Matches(text ?? "").Select(m => m.Value)];

    [GeneratedRegex(@"\p{L}[\p{L}\p{N}']*", RegexOptions.CultureInvariant)]
    private static partial Regex WordToken();
}
