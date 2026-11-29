using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Creator;

/// <summary>A hit from the vocabulary store for a word surface form.</summary>
/// <param name="Id">Vocabulary id (→ link <c>/api/v1/learn/vocabulary/{id}</c>).</param>
/// <param name="Word">Word in the learning language (source language of the card).</param>
/// <param name="Translation">Native-language translation/gloss (target language of the card).</param>
/// <param name="PartOfSpeech">Part of speech – helps resolve homonyms.</param>
public record VocabHit(int Id, string Word, string Translation, PartOfSpeech PartOfSpeech);

/// <summary>
/// Lookup result for a token of the sentence: the original surface form, the provisionally best hit
/// (<paramref name="Best"/>, <c>null</c> if not in the store) and – in case of ambiguity – all matching
/// cards as candidates (<paramref name="Candidates"/>, so the supervisor can pick the right meaning).
/// </summary>
/// <param name="Surface">The word as it stands in the sentence.</param>
/// <param name="Best">Provisional hit, an exact one before a folded one.</param>
/// <param name="Candidates">All hits, exact ones first.</param>
/// <param name="BaseFormSuggestion">B-648: for a word without a hit, the store entry of its guessed base form.</param>
public record TokenLookup(string Surface, VocabHit? Best, IReadOnlyList<VocabHit> Candidates, VocabHit? BaseFormSuggestion = null);

/// <summary>
/// Core piece of the Birkenbihl automation: splits a sentence in the learning language into words and
/// looks each one up in the shared vocabulary store (direction learning language → native language).
/// Deliberately without its own persistence – the controller assigns ids and saves. The comparison of
/// language codes is exact: the supervisor must use the same codes as in the vocabulary store (e.g. "en"/"de").
/// </summary>
public partial class BirkenbihlDecodingService(PuglingDbContext db)
{
    // A word token is a run of letters/digits including a word-internal apostrophe (e.g. "don't"); punctuation drops out.
    [GeneratedRegex(@"\p{L}[\p{L}\p{N}']*", RegexOptions.CultureInvariant)]
    private static partial Regex WordToken();

    /// <summary>Splits a sentence into its word surface forms, preserving position (without punctuation).</summary>
    public static IReadOnlyList<string> Tokenize(string sentence) =>
        WordToken().Matches(sentence ?? "").Select(m => m.Value).ToList();

    /// <summary>
    /// Decodes a sentence: returns the best vocabulary hit plus candidates per word token. Looks up all
    /// surface forms in <b>one</b> query (no N+1) and groups in memory. Case is ignored during
    /// comparison; the original surface form is preserved for display.
    /// </summary>
    public async Task<IReadOnlyList<TokenLookup>> LookupAsync(
        string learningLang, string nativeLang, string sentence, CancellationToken ct = default)
    {
        var surfaces = Tokenize(sentence);
        if (surfaces.Count == 0) return [];

        var spellings = surfaces.Select(s => s.ToLowerInvariant()).Distinct()
            .ToDictionary(s => s, s => StoredSpellings(s, learningLang), StringComparer.Ordinal);
        var matches = await FindAsync(learningLang, nativeLang, spellings.Values.SelectMany(x => x), ct);

        // Exact hits first, then the folded ones ("la ville" for "ville"), so an exact hit is the provisional choice but a
        // folded homonym is still a candidate. Where there are several we return the candidates too, so a wrongly
        // guessed meaning can be swapped out.
        var lookups = surfaces.Select(surface =>
        {
            var lowered = surface.ToLowerInvariant();
            var hits = matches.Where(m => m.Word.ToLowerInvariant() == lowered)
                .Concat(matches.Where(m => m.Word.ToLowerInvariant() != lowered && spellings[lowered].Contains(m.Word.ToLowerInvariant())))
                .Select(m => m.Hit).ToList();
            return new TokenLookup(surface, hits.FirstOrDefault(), hits);
        }).ToList();
        return await WithBaseFormSuggestionsAsync(learningLang, nativeLang, lookups, ct);
    }

    /// <summary>
    /// B-648 decision 10: for a word without any hit, the first candidate base form (<see cref="BaseFormGuesser"/>) that
    /// stands in the store as a base form - a verb or a still unclassified entry without a base form of its own. One
    /// query for all words of the sentence.
    /// </summary>
    private async Task<IReadOnlyList<TokenLookup>> WithBaseFormSuggestionsAsync(string learningLang, string nativeLang,
        List<TokenLookup> lookups, CancellationToken ct)
    {
        var guesses = lookups.Where(t => t.Best is null).Select(t => t.Surface.ToLowerInvariant()).Distinct()
            .ToDictionary(s => s, s => BaseFormGuesser.Candidates(s, learningLang), StringComparer.Ordinal);
        var all = guesses.Values.SelectMany(c => c).SelectMany(c => StoredSpellings(c, learningLang)).Distinct().ToList();
        if (all.Count == 0) return lookups;
        var bases = (await FindAsync(learningLang, nativeLang, all, ct))
            .Where(m => m.BaseFormId is null && m.Hit.PartOfSpeech is PartOfSpeech.Verb or PartOfSpeech.Other).ToList();

        return [.. lookups.Select(t =>
        {
            if (t.Best is not null) return t;
            var suggestion = guesses[t.Surface.ToLowerInvariant()]
                .Select(c => StoredSpellings(c, learningLang))
                .Select(sp => bases.FirstOrDefault(b => sp.Contains(b.Word.ToLowerInvariant())))
                .FirstOrDefault(b => b is not null);
            return suggestion is null ? t : t with { BaseFormSuggestion = suggestion.Hit };
        })];
    }

    private sealed record StoreMatch(VocabHit Hit, string Word, int? BaseFormId);

    private async Task<List<StoreMatch>> FindAsync(string learningLang, string nativeLang, IEnumerable<string> spellings,
        CancellationToken ct)
    {
        var wanted = spellings.Distinct().ToList();
        return await db.Vocabularies.AsNoTracking()
            .Where(v => v.SourceLanguage == learningLang && v.TargetLanguage == nativeLang && wanted.Contains(v.Word.ToLower()))
            .OrderBy(v => v.Id)
            .Select(v => new StoreMatch(new VocabHit(v.Id, v.Word, v.Translation, v.PartOfSpeech), v.Word, v.BaseFormId))
            .ToListAsync(ct);
    }

    /// <summary>
    /// The spellings under which the store may hold a word of the text (decision 1 of B-646): the word itself, with each
    /// article of the language in front ("la ville", "l'école") and, in English, with "to" ("(to) live", "to live"). The
    /// folding runs on the stored side only - an article in the text ("la") never finds "la ville".
    /// </summary>
    internal static HashSet<string> StoredSpellings(string lowered, string learningLang)
    {
        var (words, prefixes) = StageMechanics.ArticlesOf(learningLang);
        var result = new HashSet<string>(StringComparer.Ordinal) { lowered };
        foreach (var w in words) result.Add($"{w} {lowered}");
        // A photographed textbook spells the elision with the typographic apostrophe ("l’école").
        foreach (var p in prefixes)
        {
            result.Add(p + lowered);
            result.Add(p.Replace('\'', '’') + lowered);
        }
        if (learningLang.Split('-')[0].Equals("en", StringComparison.OrdinalIgnoreCase))
        {
            result.Add($"(to) {lowered}");
            result.Add($"to {lowered}");
        }
        return result;
    }
}
