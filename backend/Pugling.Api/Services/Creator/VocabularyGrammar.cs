namespace Pugling.Api.Services.Creator;

/// <summary>
/// B-647: what a complete store entry carries, and which noun details contradict its word. The grammar described is
/// the learnt word's (<see cref="NounInfo"/>), so every rule keys on the source language.
/// </summary>
public static class VocabularyGrammar
{
    // Languages whose nouns carry a lexical article and gender. English has articles but no gender, so its article is no
    // property of the word ("the" for every noun); Latin has no article and is checked by genitive and gender.
    private static readonly HashSet<string> GenderedLanguages = new(StringComparer.Ordinal) { "fr", "de", "es", "it" };

    private static string Lang(string language) => language.Split('-')[0].ToLowerInvariant();

    private static bool Blank(string? s) => string.IsNullOrWhiteSpace(s);

    /// <summary>
    /// Whether an entry is incomplete (decision 2 of B-646): no translation; part of speech still <see cref="PartOfSpeech.Other"/>;
    /// a noun without its language's details - article, gender and plural in a gendered language, the plural in
    /// English and any other language, genitive and gender in Latin; a verb without verb details, or an inflected form
    /// without its base form. Every other part of speech is complete once it is set. Audio, tags and alternatives do not
    /// count.
    /// </summary>
    public static bool IsIncomplete(string translation, string sourceLanguage, PartOfSpeech partOfSpeech,
        NounInfo? noun, VerbInfo? verb, int? baseFormId)
    {
        if (translation.Length == 0) return true;
        return partOfSpeech switch
        {
            PartOfSpeech.Other => true,
            PartOfSpeech.Noun => NounIncomplete(Lang(sourceLanguage), noun),
            PartOfSpeech.Verb => verb is null || (!verb.IsBaseForm && baseFormId is null),
            _ => false,
        };
    }

    private static bool NounIncomplete(string language, NounInfo? noun)
    {
        if (noun is null) return true;
        if (language == "la") return Blank(noun.Genitive) || noun.Genus is null;
        if (GenderedLanguages.Contains(language) && (Blank(noun.Article) || noun.Genus is null)) return true;
        return Blank(noun.Plural);
    }

    /// <summary>
    /// The validation message when <paramref name="word"/> starts with an article of its language that differs from the
    /// declared <see cref="NounInfo.Article"/>, else <c>null</c>. Decision 1 of B-646 keeps the article in the word and
    /// structured besides; this keeps the two from drifting apart. A missing declared article is incompleteness, not a
    /// contradiction. French elision ("l'école") fits "l'", "le" and "la" alike - the elided form hides the gender.
    /// </summary>
    public static string? ArticleConflict(string word, string sourceLanguage, NounInfo? noun)
    {
        if (Blank(noun?.Article)) return null;
        var inWord = StageMechanics.LeadingArticle(word, sourceLanguage);
        if (inWord is null) return null;
        var declared = StageMechanics.FoldApostrophes(noun!.Article!.Trim()).ToLowerInvariant();
        if (declared == inWord || (inWord == "l'" && declared is "le" or "la")) return null;
        return $"Word '{word}' starts with the article '{inWord}', but noun.article is '{noun.Article}'. "
            + $"Set noun.article to '{inWord}'.";
    }
}
