using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// DB-backed resolution of an exercise's content into <see cref="ContentItem"/>s. For most types it
/// delegates to the stateless <see cref="ExerciseContentProvider"/>; for vocabulary exercises that
/// reference the store by key (<see cref="VocabularyConfig.Refs"/>), it loads the store vocabulary
/// entries (complex type) and builds the items from them. This keeps the same vocabulary item linked
/// across multiple exercises and centrally maintainable. Legacy vocabulary (inline
/// <see cref="VocabularyConfig.Items"/> only) still runs through the provider.
/// </summary>
public class ExerciseContentResolver(PuglingDbContext db, ExerciseContentProvider provider,
    ExerciseTypeRegistry registry, MediaSelector media)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// The content of an exercise as a method-neutral item list (with store resolution for vocabulary/cloze).
    /// <paramref name="childId"/> is the <b>only</b> point where images come into play: only with a child can
    /// the matching one be picked from several renditions. Child-neutral callers (preview, evaluation, goal
    /// computation) omit it and get the same items without an image – deliberately explicit rather than
    /// implicit via a loaded navigation, otherwise the image would hinge on a forgotten <c>Include</c>.
    /// <paramref name="day"/> is the learning day of the round that asks (B-5101); only the generated types read it.
    /// </summary>
    public async Task<IReadOnlyList<ContentItem>> ItemsOfAsync(Exercise exercise, int? childId = null,
        CancellationToken ct = default, DateOnly? day = null)
    {
        // B-5101: a type that generates its numbers per learning day gets the day of the round that asks; every other
        // caller reads the type's reference day. Same day in, same problems out - what was shown is what is graded.
        if (day is { } d && registry.ByKey(exercise.Type) is IDailyItemsExerciseType daily)
            return daily.ItemsOn(exercise.ConfigJson, d);

        // The branch follows the type's StoreResolution capability (enum-free); the DB logic stays here.
        switch (registry.ByKey(exercise.Type)?.StoreResolution)
        {
            case StoreResolution.ItemTable:
                var vocab = string.IsNullOrWhiteSpace(exercise.ConfigJson)
                    ? new VocabularyConfig()
                    : JsonSerializer.Deserialize<VocabularyConfig>(exercise.ConfigJson, JsonOptions) ?? new VocabularyConfig();
                return await ResolveVocabularyItemsAsync(exercise, vocab.Direction, vocab.ArticleRequired, childId, ct);

            case StoreResolution.VocabRefs:
                var cloze = string.IsNullOrWhiteSpace(exercise.ConfigJson)
                    ? new ClozeConfig()
                    : JsonSerializer.Deserialize<ClozeConfig>(exercise.ConfigJson, JsonOptions) ?? new ClozeConfig();
                // Only if at least one gap references the store - otherwise the inline projection is enough.
                if (cloze.Gaps.Any(g => !string.IsNullOrWhiteSpace(g.VocabKey)))
                    return await ResolveClozeRefsAsync(cloze, ct);
                break;
        }

        // Inline types (including legacy vocabulary/cloze texts without a store reference): a stateless projection from the config.
        return provider.ItemsOf(exercise);
    }

    /// <summary>
    /// Resolves the items of a vocabulary exercise from the <see cref="ExerciseItem"/> table: each row carries
    /// the stable <c>ItemId</c> and references the store via <c>VocabularyId</c> (word/translation/audio come
    /// live from there, centrally maintainable). The item index results from the list position (sorted by
    /// <see cref="ExerciseItem.OrderIndex"/>, Id) – this keeps it gapless/stable, independent of the sort key.
    /// An optional row hint overrides the derived store hint (e.g. article). If the store entry is missing,
    /// a placeholder stays at the same index (Leitner/test progress does not shift).
    /// <b>Without item rows the exercise is empty</b> – the item table is the only content source. There used
    /// to be a fallback onto the config projection here; it has been unreachable ever since the items are
    /// materialized (<c>VocabularyController.AfterSaveAsync</c> clears the config afterwards, and the seed
    /// runs it through <c>SeedExerciseItems</c>). Two content paths for the same type mean two truths: the
    /// fallback would have played a half-edited exercise with <i>old</i> items, without an ItemId and thus
    /// without learning progress. "Empty" is the right answer – and the preview endpoint says so
    /// (<c>exercise_empty</c>).
    /// <para>
    /// If a <paramref name="childId"/> is given, the <see cref="MediaSelector"/> additionally picks the image
    /// matching that child per item (one batch call for the whole exercise, no N+1 per card).
    /// </para>
    /// </summary>
    private async Task<IReadOnlyList<ContentItem>> ResolveVocabularyItemsAsync(Exercise exercise, string? direction,
        bool articleRequired, int? childId, CancellationToken ct)
    {
        var rows = await db.ExerciseItems.AsNoTracking()
            .Where(i => i.ExerciseId == exercise.Id)
            .OrderBy(i => i.OrderIndex).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.VocabularyId, i.Hint, i.Explanation })
            .ToListAsync(ct);
        if (rows.Count == 0) return [];

        var ids = rows.Select(r => r.VocabularyId).Distinct().ToList();
        var byId = await db.Vocabularies.AsNoTracking().Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id, ct);

        var images = childId is { } cid
            ? await media.SelectForItemsAsync(cid, [.. rows.Select(r => (r.Id, r.VocabularyId))], ct: ct)
            : new Dictionary<int, SelectedMedia>();

        // The pronunciation audio belongs to the word and is carried along direction-independently (the
        // listening stage reads it); WithDirection swaps word ↔ translation and preserves ItemId/VocabularyId.
        var languages = new Dictionary<int, (string Source, string Target, PartOfSpeech PartOfSpeech)>();
        var canonical = rows.Select((r, i) =>
        {
            if (!byId.TryGetValue(r.VocabularyId, out var v))
                return new ContentItem(i, $"(Vokabel #{r.VocabularyId} fehlt)", "", [""], ItemId: r.Id, VocabularyId: r.VocabularyId);
            languages[r.Id] = (v.SourceLanguage, v.TargetLanguage, v.PartOfSpeech);
            var picked = images.GetValueOrDefault(r.Id);
            // Every declared equivalent translation counts as correct - a child who knows "sehr groß" for
            // "huge" must not lose the goal (and its coins) to the row that happens to store "riesig".
            return new ContentItem(i, v.Word, v.Translation, Accepted(v.Translation, v.TranslationAlternatives),
                r.Hint ?? ArticleHint(v), AudioUrl: v.PronunciationAudioUrl, ItemId: r.Id, VocabularyId: r.VocabularyId,
                ImageUrl: picked?.Url, ImageAlt: picked?.Alt,
                // B-583: why the answer is what it is - the review outcome hands it out after the answer, never the card.
                Explanation: r.Explanation ?? WordClassNote(v),
                // B-252: the device may read the word aloud only where nobody recorded it, and only in a known language -
                // a German voice reading "la gare" teaches a wrong pronunciation.
                SpeechLang: string.IsNullOrWhiteSpace(v.PronunciationAudioUrl) && !string.IsNullOrWhiteSpace(v.SourceLanguage)
                    ? v.SourceLanguage : null);
        }).ToList();

        return ExerciseContentProvider.WithDirection(canonical, direction).Select(card =>
        {
            // A card whose store entry is missing keeps its placeholder; with "both" it still takes its two indices.
            if (card.ItemId is not { } itemId || !languages.TryGetValue(itemId, out var language)) return card;
            var asked = Graded(card, language);
            // B-597: wherever the child writes, it writes the learnt word - a card asked forward carries its reversed
            // form for the writing stages. Built here, where the languages are known, so the reversed card forgives the
            // article of the right language. A recognition card never reaches a writing stage and needs none.
            return card.Reversed || card.RecognitionOnly
                ? asked
                : asked with { Written = Graded(ExerciseContentProvider.Swap(card), language) };
        }).ToList();

        ContentItem Graded(ContentItem card, (string Source, string Target, PartOfSpeech PartOfSpeech) language)
        {
            // B-421: the answer's language decides which article may be left out - the target language, or the source
            // language where the card asks the other way round.
            var answerLanguage = card.Reversed ? language.Source : language.Target;
            return card with
            {
                ArticleOptionalIn = articleRequired || answerLanguage.Length == 0 || !MayDropArticle(language.PartOfSpeech)
                    ? null : answerLanguage,
                // B-462: a store entry is a word-list entry in either direction ("sobald, sowie", "(to) reply (to)").
                MeaningsSeparable = true,
            };
        }
    }

    /// <summary>
    /// B-437: whether a leading article may be left out for an entry of this part of speech. Only in front of a noun is
    /// the first word an article whose absence is a slip; in "a few" or "un peu" it belongs to the word, and "few" means
    /// the opposite. <see cref="PartOfSpeech.Other"/> stays tolerant because it is the default on creation - many nouns
    /// in the stock carry no part of speech, and B-421 must not be withdrawn from them silently.
    /// </summary>
    internal static bool MayDropArticle(PartOfSpeech partOfSpeech) =>
        partOfSpeech is PartOfSpeech.Noun or PartOfSpeech.Other;

    /// <summary>
    /// B-3700: the fallback explanation of a vocabulary item whose author wrote none - word class and gender from the store
    /// ("Nomen, maskulin"), so a miss never ends at the bare solution. It rides the same channel as the written explanation:
    /// handed out with the review outcome, after the answer, never on the card. A word without a known class gets none.
    /// German product text like the explanations themselves (the sons are German-speaking).
    /// </summary>
    internal static string? WordClassNote(Vocabulary v) => v.PartOfSpeech switch
    {
        PartOfSpeech.Noun => v.Noun?.Genus switch
        {
            Genus.Masculine => "Nomen, maskulin",
            Genus.Feminine => "Nomen, feminin",
            Genus.Neuter => "Nomen, neutrum",
            _ => null,
        },
        PartOfSpeech.Verb => "Verb",
        PartOfSpeech.Adjective => "Adjektiv",
        PartOfSpeech.Adverb => "Adverb",
        _ => null,
    };

    /// <summary>
    /// The derived hint of a store entry: the article its translation starts with ("die" for "die Stadt"), a clue to the
    /// answer on a forward card. <see cref="NounInfo"/> describes the learnt word since B-647, so the German article is
    /// read from the translation, not from <see cref="NounInfo.Article"/>. Only an entry that carries a noun article
    /// gets a hint at all: the stock is full of translations starting with an article, and a hint must not appear on
    /// every one of them because the meaning of the field changed. B-446: an article the asked word already starts with
    /// would repeat the prompt, so no hint is derived then.
    /// </summary>
    internal static string? ArticleHint(Vocabulary v)
    {
        if (string.IsNullOrWhiteSpace(v.Noun?.Article)) return null;
        var article = StageMechanics.LeadingArticle(v.Translation, v.TargetLanguage);
        if (article is null) return null;
        return StageMechanics.LeadingArticle(v.Word, v.TargetLanguage) == article ? null : article;
    }

    /// <summary>
    /// Builds the cloze items like the provider does, but pulls the solution for each gap from the vocabulary
    /// store when <see cref="Gap.VocabKey"/> is set (store word = missing word in the text; translation as the
    /// hint). Gaps without a key use the inline <see cref="Gap.Answer"/>. The item index stays the gap order –
    /// a missing key becomes a placeholder but does not shift any indices (Leitner/test progress stays stable).
    /// </summary>
    private async Task<IReadOnlyList<ContentItem>> ResolveClozeRefsAsync(ClozeConfig config, CancellationToken ct)
    {
        var keys = config.Gaps.Where(g => !string.IsNullOrWhiteSpace(g.VocabKey))
            .Select(g => g.VocabKey!).Distinct().ToList();
        var byKey = await db.Vocabularies.AsNoTracking()
            .Where(v => keys.Contains(v.Key))
            .ToDictionaryAsync(v => v.Key, ct);

        IReadOnlyList<ContentItem> items = [.. config.Gaps.Select((g, i) =>
        {
            if (string.IsNullOrWhiteSpace(g.VocabKey))
            {
                var inline = ClozeGaps.SolutionOf(g, g.Answer);
                return ClozeGaps.WithPrompt(g,
                    new ContentItem(i, config.Text, inline, Accepted(inline, g.Alternatives), Hint: null, GapIndex: g.Index));
            }
            if (byKey.TryGetValue(g.VocabKey, out var v))
            {
                // The sentence form beats the store's base form (B-524); the meaning stays the store's - unless the
                // author wrote the gap's own prompt (B-633), which is the task as the test put it.
                var solution = ClozeGaps.SolutionOf(g, v.Word);
                return ClozeGaps.WithPrompt(g,
                    new ContentItem(i, config.Text, solution, Accepted(solution, g.Alternatives), v.Translation, g.Index));
            }
            // Missing store key: a placeholder at the same index (no solution) so that nothing shifts.
            return new ContentItem(i, config.Text, "", [""], $"(Vokabel '{g.VocabKey}' fehlt)", g.Index);
        })];
        // B-650: every solution is known here (store words included), so the decodings can be blanked on all of them.
        return ClozeGaps.WithDecodings(config.Gaps, items, solutionsKnown: true);
    }

    // Solution + alternatives, raw (normalizing is the AnswerGrader's job) - as in the provider.
    private static IReadOnlyList<string> Accepted(string answer, IEnumerable<string>? alternatives) =>
        alternatives is null ? [answer] : [answer, .. alternatives];
}
