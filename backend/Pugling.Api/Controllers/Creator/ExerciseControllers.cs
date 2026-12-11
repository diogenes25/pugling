using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

// One controller per exercise type. Each inherits the shared CRUD logic from
// ExerciseControllerBase<TConfig> and only fixes route, tag and type.
// That gives every type its own path and its own config schema in Swagger.

/// <summary>Shared route prefix of all exercise types.</summary>
internal static class ExerciseRoutes
{
    public const string Base = ApiRoutes.Creator + "/textbook-series/{seriesId:int}/units/{seriesUnitId:int}";
}

/// <summary>
/// Vocabulary exercises. The exercise itself describes type/goal/value; its vocabulary pairs live one level deeper as
/// stably identified <see cref="ExerciseItem"/>s (CRUD under <c>{exerciseId}/items/{itemId}</c>). On creation,
/// the POST still accepts inline <see cref="VocabItem"/>/<see cref="VocabRef"/> in the payload and materializes
/// them into the item table; every vocabulary entry used is thereby created/linked in the store.
/// </summary>
[Route(ExerciseRoutes.Base + "/vocabulary")]
[Tags("Creator – Vocabulary")]
public class VocabularyController(PuglingDbContext db, ExerciseTypeRegistry registry, ExerciseItemService items, VocabularyStoreService store)
    : ExerciseControllerBase<VocabularyConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Vocabulary;

    /// <summary>
    /// Ensures on create/change that all store entries referenced by ID exist and – if
    /// inline vocabulary entries without an ID are present – that the language codes are set (needed to create them in the store).
    /// </summary>
    protected override async Task<RequestProblem?> ValidateConfigAsync(int seriesId, VocabularyConfig config, CancellationToken ct = default)
    {
        if (config.Refs is { Count: > 0 } refs)
        {
            if (refs.Any(r => r.VocabularyId <= 0))
                return RequestProblem.Invalid("Every reference needs a valid vocabularyId (> 0).");
            var ids = refs.Select(r => r.VocabularyId).Distinct().ToList();
            var existing = await Db.Vocabularies.Where(v => ids.Contains(v.Id)).Select(v => v.Id).ToListAsync(ct);
            var missing = ids.Except(existing).ToList();
            if (missing.Count > 0) return RequestProblem.UnknownReference($"Unknown vocabulary item IDs: {string.Join(", ", missing)}");
        }

        // Inline items carry - like the item endpoint - either an (existing) VocabularyId OR front + back
        // (which are then created in the store). Front/back are optional, but without a VocabularyId both are required.
        if (config.Items.Any(i => i.VocabularyId is null
            && (string.IsNullOrWhiteSpace(i.Front) || string.IsNullOrWhiteSpace(i.Back))))
            return RequestProblem.Invalid("Every inline item needs either a vocabularyId or both front and back.");
        if (config.Items.Any(i => i.VocabularyId is null)
            && (string.IsNullOrWhiteSpace(config.SourceLang) || string.IsNullOrWhiteSpace(config.TargetLang)))
            return RequestProblem.Invalid("sourceLang and targetLang are required to create inline vocabulary items in the store.");

        if (await VocabularyIdsProblemAsync(config.Items.Select(i => i.VocabularyId), "An inline item's", ct) is { } idProblem)
            return idProblem;
        return await RepeatedWordAsync(config, ct) is { } repeated ? RequestProblem.Invalid(repeated) : null;
    }

    /// <summary>
    /// The first payload position that names a word an earlier one already names, as a message - or <c>null</c>.
    /// Checked up front because the unique index (ExerciseId, VocabularyId) would only fire in the reconcile,
    /// after the exercise head is saved (B-331). Same resolution as the reconcile: an inline word not yet in the
    /// store is compared by its folded content (<see cref="VocabKey.Identity"/>), everything else by store id.
    /// </summary>
    private async Task<string?> RepeatedWordAsync(VocabularyConfig config, CancellationToken ct)
    {
        var peeked = await items.PeekDesiredIdsAsync(config, ct);
        var seenIds = new HashSet<int>();
        var seenWords = new HashSet<VocabIdentity>();
        for (var i = 0; i < peeked.Count; i++)
        {
            var repeated = peeked[i] is { } id
                ? !seenIds.Add(id)
                : !seenWords.Add(VocabKey.Identity(config.SourceLang, config.Items[i].Front ?? "", config.TargetLang, config.Items[i].Back ?? ""));
            if (repeated)
                return $"Entry {i} repeats a word that an earlier entry of this exercise already names; each word can be an item only once.";
        }
        return null;
    }

    /// <summary>
    /// Materializes the items of the exercise after saving into the <see cref="ExerciseItem"/> table (stable item IDs):
    /// on POST from the payload, on PUT only if the payload carries any items/refs at all (a pure settings PUT
    /// leaves the item set maintained via <c>/items</c> untouched). The reconciliation preserves the id of surviving words.
    /// The config is then reduced to pure settings – items/refs are now the table (a single source).
    /// </summary>
    protected override async Task AfterSaveAsync(Exercise exercise, VocabularyConfig config, bool isCreate, CancellationToken ct = default)
    {
        var hasPayloadItems = HasPayloadItems(config);
        if (isCreate || hasPayloadItems)
            await items.SyncFromConfigAsync(exercise.Id, config, ct);
        if (hasPayloadItems)
        {
            config.Items = [];
            config.Refs = null;
            SetConfig(exercise, config);
            await Db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// A PUT that carries items rewrites the item list - the same lock as on the single item routes applies. A switch
    /// into or out of "both" is locked the same way: it changes how many cards a word has (B-472), so every saved card
    /// index would point at another card.
    /// </summary>
    protected override async Task<ObjectResult?> UpdateConflictAsync(Exercise exercise, VocabularyConfig config, CancellationToken ct)
    {
        var cardsChange = ExerciseContentProvider.CardCount(1, ConfigOf(exercise).Direction)
                          != ExerciseContentProvider.CardCount(1, config.Direction);
        if ((!HasPayloadItems(config) && !cardsChange) || !await ExerciseInPlanAsync(exercise.Id, ct)) return null;
        if (cardsChange)
            return this.ProblemWithCode(ApiErrors.ExerciseItemsLocked,
                "The exercise is used in a study plan; switching to or from asking both directions would change its cards and shift saved progress.");
        return await items.WouldShiftAsync(exercise.Id, await items.PeekDesiredIdsAsync(config, ct), ct) ? ShiftBlockedProblem() : null;
    }

    private static bool HasPayloadItems(VocabularyConfig config) => config.Items.Count > 0 || config.Refs is { Count: > 0 };

    // Refs win over inline items (DesiredFromConfigAsync), and duplicates are refused up front - so this is the word count.
    private static int PayloadWordCount(VocabularyConfig config) => config.Refs is { Count: > 0 } refs ? refs.Count : config.Items.Count;

    private Task<int> StoredWordCountAsync(int exerciseId, CancellationToken ct) =>
        Db.ExerciseItems.CountAsync(i => i.ExerciseId == exerciseId, ct);

    /// <summary>
    /// The one rule of every creator write path (B-596): a vocabulary exercise must not GROW above
    /// <see cref="VocabularyLimits.MaxWords"/> words. Growth, not size: a longer existing exercise stays storable at its length
    /// (a played one cannot shrink because of the shift lock), and an unplayed one may shrink to any length.
    /// </summary>
    private static RequestProblem? GrowthProblem(int before, int after) =>
        after > VocabularyLimits.MaxWords && after > before
            ? RequestProblem.Invalid(before > VocabularyLimits.MaxWords
                ? $"A vocabulary exercise holds at most {VocabularyLimits.MaxWords} words; this one already has {before} and may keep them, but not grow to {after}."
                : $"A vocabulary exercise holds at most {VocabularyLimits.MaxWords} words; this change would give it {after}. Split the words into several exercises.")
            : null;

    /// <summary>POST counts from zero; a PUT only when it carries items - a settings-only PUT leaves the items as they are.</summary>
    protected override async Task<RequestProblem?> SizeProblemAsync(Exercise? existing, VocabularyConfig config, CancellationToken ct)
    {
        if (existing is not null && !HasPayloadItems(config)) return null;
        var before = existing is null ? 0 : await StoredWordCountAsync(existing.Id, ct);
        return GrowthProblem(before, PayloadWordCount(config));
    }

    /// <summary>
    /// Sets the items of the exercise as a snapshot to the current vocabulary of the named tags (optionally only
    /// base forms, optionally all tags via AND). The adult thereby materializes "all words from unit 3" – the
    /// reconciliation preserves the id (and the progress) of surviving words; only dropped ones disappear.
    /// </summary>
    [HttpPost("{exerciseId:int}/refs-from-tags")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExerciseResponse<VocabularyConfig>>> RefsFromTags(
        int seriesId, int seriesUnitId, int exerciseId, RefsFromTagsDto dto, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;

        var tags = (dto.Tags ?? []).Select(t => t.Trim()).Where(t => t.Length > 0).Distinct().ToList();
        if (tags.Count == 0) return this.ProblemWithCode(ApiErrors.ValidationError, "At least one tag is required.");

        var query = Db.Vocabularies.AsNoTracking().AsQueryable();
        if (dto.BaseFormsOnly) query = query.Where(v => v.BaseFormId == null);
        if (dto.MatchAll)
            foreach (var name in tags) query = query.Where(v => v.TagLinks.Any(l => l.VocabTag!.Name == name));
        else
            query = query.Where(v => v.TagLinks.Any(l => tags.Contains(l.VocabTag!.Name)));
        var hitIds = await query.OrderBy(v => v.Key).Select(v => v.Id).ToListAsync(ct);
        // A snapshot without hits would **empty** the exercise - and silently: a mistyped tag (or
        // `baseFormsOnly` on a list of purely inflected forms) would look like success and leave an exercise
        // without words behind. Changing nothing is the only defensible answer here.
        if (hitIds.Count == 0)
            return this.ProblemWithCode(ApiErrors.NoTagMatches,
                "No vocabulary matched these tags; the exercise was left unchanged.");

        // Nothing is cut or saved: the detail names the hit count and the lever a snapshot has - narrower tags (B-596, B-1452).
        var stored = await StoredWordCountAsync(exercise.Id, ct);
        if (GrowthProblem(stored, hitIds.Count) is not null)
            return this.ProblemWithCode(ApiErrors.ValidationError,
                $"The tags match {hitIds.Count} words; the exercise was left unchanged. It may hold at most "
                + $"{Math.Max(stored, VocabularyLimits.MaxWords)} words - narrow the tags, or combine them with matchAll or baseFormsOnly.");
        if (await ExerciseInPlanAsync(exercise.Id, ct) && await items.WouldShiftAsync(exercise.Id, hitIds.ConvertAll(id => (int?)id), ct))
            return ShiftBlockedProblem();
        await items.ReconcileAsync(exercise.Id, hitIds.Select(id => new DesiredItem(id, null)).ToList(), ct);
        return Map(exercise, User.AdultId());
    }

    // ---- Single items (vocabulary pairs) as their own sub-resource -----------------------------------------

    // A concrete path (like VocabLink.Path); the route template ApiRoutes.Creator carries the version placeholder.
    private static string ItemSelf(int seriesId, int seriesUnitId, int exerciseId, int itemId) =>
        $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/vocabulary/{exerciseId}/items/{itemId}";

    private static VocabItemResponse MapItem(int seriesId, int seriesUnitId, int exerciseId, ExerciseItem item) =>
        new(item.Id, item.OrderIndex, item.VocabularyId, item.Vocabulary?.Word ?? "", item.Vocabulary?.Translation ?? "",
            item.Vocabulary?.TranslationAlternatives, item.Hint, ItemSelf(seriesId, seriesUnitId, exerciseId, item.Id), VocabLink.Path + item.VocabularyId,
            item.Explanation);

    /// <summary>All items of the exercise in order (front/back from the store).</summary>
    [HttpGet("{exerciseId:int}/items")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<VocabItemResponse>>> ListItems(int seriesId, int seriesUnitId, int exerciseId, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        var rows = await Db.ExerciseItems.AsNoTracking().Include(i => i.Vocabulary)
            .Where(i => i.ExerciseId == exerciseId)
            .OrderBy(i => i.OrderIndex).ThenBy(i => i.Id)
            .ToListAsync(ct);
        return rows.Select(i => MapItem(seriesId, seriesUnitId, exerciseId, i)).ToList();
    }

    /// <summary>A single item of the exercise.</summary>
    [HttpGet("{exerciseId:int}/items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VocabItemResponse>> GetItem(int seriesId, int seriesUnitId, int exerciseId, int itemId, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        var item = await FindItemAsync(exerciseId, itemId, ct);
        return item is null
            ? this.ProblemWithCode(ApiErrors.ItemNotFound, "The exercise item does not exist in this exercise.")
            : MapItem(seriesId, seriesUnitId, exerciseId, item);
    }

    /// <summary>Adds a vocabulary pair to the exercise (by store id or inline). New items land at the end.</summary>
    [HttpPost("{exerciseId:int}/items")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VocabItemResponse>> AddItem(int seriesId, int seriesUnitId, int exerciseId, VocabItemInput body, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;
        // Before resolving: resolving may already stage a new store entry for an inline word.
        var stored = await StoredWordCountAsync(exerciseId, ct);
        if (GrowthProblem(stored, stored + 1) is { } tooMany) return this.ProblemWithCode(tooMany.Error, tooMany.Detail);

        var config = ConfigOf(exercise);
        var vocab = await ResolveVocabularyAsync(body, config, ct);
        // A given id that does not exist is a missing row, not malformed input (B-329); the detail stays the same.
        if (vocab is null) return this.ProblemWithCode(body.VocabularyId is > 0 ? ApiErrors.InvalidReference : ApiErrors.ValidationError,
            "Provide an existing vocabularyId, or front and back (plus the exercise's sourceLang/targetLang) to create one.");

        // A vocabulary entry may have only one item per exercise (unique in the DB): two items on the same word
        // would create two competing ItemProgress rows, and the progress of that same word would drift apart
        // within one exercise. Without this pre-check the index would surface as a 500.
        // A store entry that is still unsaved (Id 0) is new and cannot be an item yet.
        if (vocab.Id > 0 && await Db.ExerciseItems.AnyAsync(i => i.ExerciseId == exerciseId && i.VocabularyId == vocab.Id, ct))
            return this.ProblemWithCode(ApiErrors.DuplicateVocabularyInExercise,
                "This vocabulary entry is already an item of the exercise.");

        // Appending at the end shifts no existing positions (safe); a fixed insert position would.
        if (body.OrderIndex is not null && await ExerciseInPlanAsync(exerciseId, ct)) return ShiftBlockedProblem();
        var nextOrder = body.OrderIndex ??
            (await Db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).Select(i => (int?)i.OrderIndex).MaxAsync(ct) is { } max ? max + 1 : 0);
        var item = new ExerciseItem
        {
            ExerciseId = exerciseId,
            Vocabulary = vocab,
            Hint = NormalizeHint(body.Hint),
            Explanation = NormalizeHint(body.Explanation),
            OrderIndex = nextOrder,
        };
        Db.ExerciseItems.Add(item);
        // Only after every check above passed: a rejected item must not have changed the shared store entry.
        VocabularyStoreService.ApplyTranslationAlternatives(vocab, body.TranslationAlternatives);
        await Db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetItem), new { seriesId, seriesUnitId, exerciseId, itemId = item.Id },
            MapItem(seriesId, seriesUnitId, exerciseId, item));
    }

    /// <summary>Changes an item: swap the vocabulary entry (by id or inline), adjust the hint or order.</summary>
    [HttpPatch("{exerciseId:int}/items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VocabItemResponse>> PatchItem(int seriesId, int seriesUnitId, int exerciseId, int itemId, VocabItemInput body, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;
        var item = await FindItemAsync(exerciseId, itemId, ct);
        if (item is null) return this.ProblemWithCode(ApiErrors.ItemNotFound, "The exercise item does not exist in this exercise.");

        if (body.VocabularyId is not null || body.Front is not null || body.Back is not null)
        {
            var config = ConfigOf(exercise);
            var vocab = await ResolveVocabularyAsync(body, config, ct);
            if (vocab is null) return this.ProblemWithCode(body.VocabularyId is > 0 ? ApiErrors.InvalidReference : ApiErrors.ValidationError,
                "Provide an existing vocabularyId, or front and back (plus the exercise's sourceLang/targetLang) to change the word.");
            // B-328: pointing a played item at another store entry hands its Leitner progress to a word the child never
            // practised - a replacement, locked like deleting. Compared on the RESOLVED entry, so front/back that resolve
            // to another word count as well; the same entry (hint, alternatives) stays free.
            if (vocab.Id != item.VocabularyId && await ExerciseInPlanAsync(exerciseId, ct))
                return this.ProblemWithCode(ApiErrors.ExerciseItemsLocked,
                    // B-414: the way out is the store, where the word keeps its link; nothing else is offered.
                    "The exercise is used in a study plan; an item cannot be pointed at another word (its saved progress would move to that word). Correct the word in the vocabulary store instead.");
            // The same rule as AddItem, checked before saving: the unique index would only answer with a 500 (B-334).
            if (vocab.Id > 0 && await Db.ExerciseItems.AnyAsync(i => i.ExerciseId == exerciseId && i.Id != itemId && i.VocabularyId == vocab.Id, ct))
                return this.ProblemWithCode(ApiErrors.DuplicateVocabularyInExercise,
                    "Another item of this exercise already uses this vocabulary entry.");
            item.Vocabulary = vocab;
        }
        if (body.Hint is not null) item.Hint = NormalizeHint(body.Hint);
        // Same rule as the hint: empty clears, set overwrites, left out stays (B-583).
        if (body.Explanation is not null) item.Explanation = NormalizeHint(body.Explanation);
        if (body.OrderIndex is { } order && order != item.OrderIndex)
        {
            // Reordering shifts positions → block while the exercise is played in a plan (see ExerciseInPlanAsync).
            if (await ExerciseInPlanAsync(exerciseId, ct)) return ShiftBlockedProblem();
            item.OrderIndex = order;
        }
        // Against the entry the item points to AFTER this PATCH, so a word swap plus alternatives lands on the new word.
        if (item.Vocabulary is not null) VocabularyStoreService.ApplyTranslationAlternatives(item.Vocabulary, body.TranslationAlternatives);
        await Db.SaveChangesAsync(ct);
        return MapItem(seriesId, seriesUnitId, exerciseId, item);
    }

    /// <summary>Removes an item from the exercise.</summary>
    [HttpDelete("{exerciseId:int}/items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteItem(int seriesId, int seriesUnitId, int exerciseId, int itemId, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;
        var item = await FindItemAsync(exerciseId, itemId, ct);
        if (item is null) return this.ProblemWithCode(ApiErrors.ItemNotFound, "The exercise item does not exist in this exercise.");
        // Deleting shifts later positions → block while the exercise is played in a plan (progress would stay mis-anchored).
        if (await ExerciseInPlanAsync(exerciseId, ct)) return ShiftBlockedProblem();
        Db.ExerciseItems.Remove(item);
        await Db.SaveChangesAsync(ct);
        return NoContent();
    }

    // No default for `ct` (here as in the other helpers): neither CA2016 nor the signature guard sees an
    // omitted optional argument - without a default the compiler forces you to pass it on.
    private Task<ExerciseItem?> FindItemAsync(int exerciseId, int itemId, CancellationToken ct) =>
        Db.ExerciseItems.Include(i => i.Vocabulary).FirstOrDefaultAsync(i => i.Id == itemId && i.ExerciseId == exerciseId, ct);

    private static string? NormalizeHint(string? hint) =>
        string.IsNullOrWhiteSpace(hint) ? null : hint.Trim();

    /// <summary>
    /// Determines the target vocabulary entry of an item input: prefers the given store id (must exist), otherwise
    /// finds or adds front/back inline in the store (needs the exercise's language codes). A new entry is only added,
    /// not saved, so a request rejected afterwards leaves the store untouched. Return value <c>null</c> = insufficient input.
    /// </summary>
    private async Task<Vocabulary?> ResolveVocabularyAsync(VocabItemInput body, VocabularyConfig config, CancellationToken ct)
    {
        if (body.VocabularyId is { } id)
            return await Db.Vocabularies.FindAsync([id], ct);
        if (string.IsNullOrWhiteSpace(body.Front) || string.IsNullOrWhiteSpace(body.Back)
            || string.IsNullOrWhiteSpace(config.SourceLang) || string.IsNullOrWhiteSpace(config.TargetLang))
            return null;
        return await store.GetOrCreateAsync(config.SourceLang, body.Front.Trim(), config.TargetLang, body.Back.Trim(), ct: ct);
    }
}

/// <summary>Reading comprehension exercises.</summary>
[Route(ExerciseRoutes.Base + "/reading")]
[Tags("Creator – Reading")]
public class ReadingController(PuglingDbContext db, ExerciseTypeRegistry registry) : ExerciseControllerBase<ReadingConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Reading;
}

/// <summary>Cloze exercises. Gaps may reference the vocabulary store via <see cref="Gap.VocabKey"/>.</summary>
[Route(ExerciseRoutes.Base + "/cloze")]
[Tags("Creator – Cloze")]
public class ClozeController(PuglingDbContext db, ExerciseTypeRegistry registry) : ExerciseControllerBase<ClozeConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Cloze;

    /// <summary>Ensures on create/change that all store keys referenced in gaps exist.</summary>
    protected override async Task<RequestProblem?> ValidateConfigAsync(int seriesId, ClozeConfig config, CancellationToken ct = default)
    {
        // B-650: a decoded word's store id gets the same answers as in the Birkenbihl exercise (B-387).
        if (await VocabularyIdsProblemAsync(config.Gaps.SelectMany(g => g.Decoding ?? []).Select(w => w.VocabularyId),
                "A decoded word's", ct) is { } idProblem)
            return idProblem;
        var keys = config.Gaps.Where(g => !string.IsNullOrWhiteSpace(g.VocabKey))
            .Select(g => g.VocabKey!).Distinct().ToList();
        if (keys.Count == 0) return null;
        var existing = await Db.Vocabularies.Where(v => keys.Contains(v.Key)).Select(v => v.Key).ToListAsync(ct);
        var missing = keys.Except(existing).ToList();
        return missing.Count == 0 ? null : RequestProblem.UnknownReference($"Unknown vocabulary keys in gaps: {string.Join(", ", missing)}");
    }

    /// <summary>
    /// B-650: a gap's decoding is stored with word ids 1..n in reading order and without the derived <c>_self</c> link - a
    /// form or the decode preview sends ids 0 and links, and neither is the gap's data. An empty decoding is none.
    /// </summary>
    protected override void NormalizeConfig(ClozeConfig config)
    {
        for (var i = 0; i < config.Gaps.Count; i++)
        {
            var decoding = config.Gaps[i].Decoding;
            config.Gaps[i] = config.Gaps[i] with
            {
                Decoding = decoding is { Count: > 0 }
                    ? [.. decoding.Select((w, n) => w with { WordId = n + 1, Self = null })]
                    : null,
            };
        }
    }
}

/// <summary>Essay exercises.</summary>
[Route(ExerciseRoutes.Base + "/essays")]
[Tags("Creator – Essays")]
public class EssaysController(PuglingDbContext db, ExerciseTypeRegistry registry) : ExerciseControllerBase<EssayConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Essay;
}

/// <summary>Listening comprehension exercises.</summary>
[Route(ExerciseRoutes.Base + "/listening")]
[Tags("Creator – Listening")]
public class ListeningController(PuglingDbContext db, ExerciseTypeRegistry registry) : ExerciseControllerBase<ListeningConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Listening;
}

/// <summary>Grammar exercises.</summary>
[Route(ExerciseRoutes.Base + "/grammar")]
[Tags("Creator – Grammar")]
public class GrammarController(PuglingDbContext db, ExerciseTypeRegistry registry) : ExerciseControllerBase<GrammarConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Grammar;
}

/// <summary>Matching exercises (pairs). Besides the CRUD, <see cref="Check"/> evaluates the given matches.</summary>
[Route(ExerciseRoutes.Base + "/matching")]
[Tags("Creator – Matching")]
public class MatchingController(PuglingDbContext db, ExerciseTypeRegistry registry)
    : ExerciseControllerBase<MatchingConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Matching;

    /// <summary>Evaluates the matches: per pair, the right side given for the left side counts.</summary>
    [HttpPost("{exerciseId:int}/check")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<CheckResult>> Check(int seriesId, int seriesUnitId, int exerciseId, CheckDto body, CancellationToken ct = default) =>
        RunCheckAsync(seriesId, seriesUnitId, exerciseId, body, ct);
}

/// <summary>
/// Translation exercises. Every translation pair without <see cref="TranslationItem.VocabularyId"/> is
/// automatically created in the store and linked on save; the response adds the link <c>_self</c> per pair.
/// Exception: a pair translated from German (<c>sourceLang: de</c>) stays unlinked (B-649).
/// </summary>
[Route(ExerciseRoutes.Base + "/translation")]
[Tags("Creator – Translation")]
public class TranslationController(PuglingDbContext db, ExerciseTypeRegistry registry, VocabularyStoreService store) : ExerciseControllerBase<TranslationConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Translation;

    /// <summary>
    /// Requires the language codes as soon as pairs without <see cref="TranslationItem.VocabularyId"/> need to be created, and
    /// that every set id names an existing store entry - a set id skips the store, so an unknown one would leave the pair
    /// unlinked and its <c>_self</c> link dangling (B-386).
    /// </summary>
    protected override async Task<RequestProblem?> ValidateConfigAsync(int seriesId, TranslationConfig config, CancellationToken ct = default)
    {
        if (config.Items.Any(i => i.VocabularyId is null)
            && (string.IsNullOrWhiteSpace(config.SourceLang) || string.IsNullOrWhiteSpace(config.TargetLang)))
            return RequestProblem.Invalid("sourceLang and targetLang are required for translation pairs without a vocabularyId.");
        return await VocabularyIdsProblemAsync(config.Items.Select(i => i.VocabularyId), "A translation pair's", ct);
    }

    /// <summary>
    /// Creates each not-yet-linked pair in the store (or finds it) and links it by ID - unless the source language is the
    /// child's mother tongue: the store holds words of the language being learnt (B-597), so a German sentence with its
    /// foreign translation stays in the exercise only (B-649).
    /// </summary>
    protected override async Task NormalizeConfigAsync(int seriesId, TranslationConfig config, CancellationToken ct = default)
    {
        if (string.Equals(config.SourceLang, VocabularyStoreService.MotherTongue, StringComparison.OrdinalIgnoreCase)) return;
        var pending = Enumerable.Range(0, config.Items.Count).Where(i => config.Items[i].VocabularyId is null).ToList();
        if (pending.Count == 0) return;
        var vocabs = await store.GetOrCreateManyAsync(config.SourceLang, config.TargetLang,
            pending.Select(i => (config.Items[i].Source, config.Items[i].Target)).ToList(), ct: ct);
        await Db.SaveChangesAsync(ct);
        for (var n = 0; n < pending.Count; n++)
            config.Items[pending[n]] = config.Items[pending[n]] with { VocabularyId = vocabs[n].Id };
    }

    /// <summary>Adds the derived self-link <c>_self</c> per translation pair (not persisted).</summary>
    protected override TranslationConfig ConfigForResponse(Exercise exercise)
    {
        var config = ConfigOf(exercise);
        for (var i = 0; i < config.Items.Count; i++)
            config.Items[i] = config.Items[i] with { Self = VocabLink.Self(config.Items[i].VocabularyId) };
        return config;
    }
}

// VocabCandidate/DecodedWord/DecodedSentence/BirkenbihlSentenceInput/WordOverride/DecodePreviewInput
// live in the contract project (Pugling.Contracts.Creator).


/// <summary>
/// Birkenbihl method: texts in the learning language with grammar-independent word-for-word decoding
/// plus natural translation. Pure content exercise for reading/listening – deliberately without <c>/check</c>, since the
/// method does not actively query. Besides the inherited CRUD (exercise + languages + sentences en bloc), the
/// controller offers the vocabulary-backed automation: sentences are looked up word for word in the shared vocabulary store
/// and are individually correctable (homonyms).
/// </summary>
[Route(ExerciseRoutes.Base + "/birkenbihl")]
[Tags("Creator – Birkenbihl")]
public class BirkenbihlController(PuglingDbContext db, ExerciseTypeRegistry registry, BirkenbihlDecodingService decoder, VocabularyStoreService store)
    : ExerciseControllerBase<BirkenbihlConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Birkenbihl;

    /// <summary>
    /// Checks the store ids of decoded words on create and replace (B-387) with the same answers as the word endpoint
    /// <c>PUT …/words/{wordId}</c>: an id ≤ 0 is <c>validation_error</c>, an unknown id <c>invalid_reference</c> (B-394). The language
    /// pair is deliberately not checked here: changing the exercise's languages would otherwise turn every linked word into an error.
    /// </summary>
    protected override Task<RequestProblem?> ValidateConfigAsync(int seriesId, BirkenbihlConfig config, CancellationToken ct = default) =>
        VocabularyIdsProblemAsync(config.Sentences.SelectMany(s => s.Decoding).Select(w => w.VocabularyId), "A decoded word's", ct);

    /// <summary>Adds the derived self-link <c>_self</c> per decoded word from its vocabulary ID (not persisted).</summary>
    protected override BirkenbihlConfig ConfigForResponse(Exercise exercise)
    {
        var config = ConfigOf(exercise);
        foreach (var s in config.Sentences)
            for (var i = 0; i < s.Decoding.Count; i++)
                s.Decoding[i] = s.Decoding[i] with { Self = VocabLink.Self(s.Decoding[i].VocabularyId) };
        return config;
    }

    /// <summary>
    /// Assigns missing (≤ 0) sentence/word IDs on save via the generic CRUD: the create form
    /// delivers the sentences without IDs, but the vocabulary-backed additional endpoints (<c>.../words/{wordId}</c>)
    /// need exercise-wide unique IDs. Already assigned IDs remain – so nothing collides.
    /// </summary>
    protected override void NormalizeConfig(BirkenbihlConfig config)
    {
        var sentenceId = NextSentenceSeed(config);
        var wordId = NextWordSeed(config);
        for (var i = 0; i < config.Sentences.Count; i++)
        {
            var s = config.Sentences[i];
            var decoding = s.Decoding.Select(w => w.WordId > 0 ? w : w with { WordId = wordId++ }).ToList();
            config.Sentences[i] = s.SentenceId > 0 ? s with { Decoding = decoding } : s with { SentenceId = sentenceId++, Decoding = decoding };
        }
        config.NextSentenceId = sentenceId;
        config.NextWordId = wordId;
    }

    // Next free id: takes both the counter and already used ids into account, so that configs created through
    // CRUD (without a maintained counter) stay collision-free too. At least 1 (0 = "none yet").
    private static int NextSentenceSeed(BirkenbihlConfig c) =>
        Math.Max(Math.Max(c.NextSentenceId, 1), c.Sentences.Select(s => s.SentenceId).DefaultIfEmpty(0).Max() + 1);

    private static int NextWordSeed(BirkenbihlConfig c) =>
        Math.Max(Math.Max(c.NextWordId, 1), c.Sentences.SelectMany(s => s.Decoding).Select(w => w.WordId).DefaultIfEmpty(0).Max() + 1);

    private static VocabCandidate ToCandidate(VocabHit h) =>
        new(h.Id, h.Word, h.Translation, h.PartOfSpeech.ToString(), VocabLink.Path + h.Id);

    // Only emit candidates on real ambiguity (more than one hit) - otherwise the response gets noisy.
    private static IReadOnlyList<VocabCandidate>? CandidatesOf(TokenLookup t) =>
        t.Candidates.Count > 1 ? t.Candidates.Select(ToCandidate).ToList() : null;

    // The suggestion only means something while the word has no card: once linked, the creator has decided.
    private static DecodedWord ToDecodedWord(WordPair w, TokenLookup? lookup) =>
        new(w.WordId, w.LearningWord, w.Gloss, w.VocabularyId, VocabLink.Self(w.VocabularyId),
            lookup is null ? null : CandidatesOf(lookup),
            w.VocabularyId is null && lookup?.BaseFormSuggestion is { } b ? ToCandidate(b) : null);

    /// <summary>
    /// B-648 decision 4: a word with a gloss and without a card is anchored in the store on create and replace of the
    /// whole exercise, like the translation exercise anchors its pairs - so every glossed word has a vocabulary entry. A
    /// word without a gloss stays without one; the editor shows it as incomplete and the exercise stays playable.
    /// </summary>
    protected override async Task NormalizeConfigAsync(int seriesId, BirkenbihlConfig config, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(config.LearningLang) || string.IsNullOrWhiteSpace(config.NativeLang)) return;
        var pending = config.Sentences.SelectMany((s, si) => s.Decoding.Select((w, wi) => (si, wi, w)))
            .Where(x => x.w.VocabularyId is null && !string.IsNullOrWhiteSpace(x.w.Gloss)).ToList();
        if (pending.Count == 0) return;
        var ids = await AnchorAsync(config, [.. pending.Select(x => (x.w.LearningWord, x.w.Gloss!.Trim()))], ct);
        for (var n = 0; n < pending.Count; n++)
        {
            var (si, wi, w) = pending[n];
            config.Sentences[si].Decoding[wi] = w with { VocabularyId = ids[n] };
        }
    }

    /// <summary>
    /// B-1221: the store entries of glossed words, in input order. A word first takes what the decoder's folded search
    /// finds with the same meaning - "ville"/"Stadt" is the stored "la ville"/"die Stadt", the article on either side being
    /// no difference of meaning. Only without such a hit is an entry created, spelled as the text has it: lowering a
    /// sentence start would also lower a name ("Tom"), and the store's identity ignores case anyway.
    /// </summary>
    private async Task<IReadOnlyList<int>> AnchorAsync(BirkenbihlConfig config, IReadOnlyList<(string Word, string Gloss)> words,
        CancellationToken ct)
    {
        var lookups = await decoder.LookupAsync(config.LearningLang, config.NativeLang, string.Join(' ', words.Select(w => w.Word)), ct);
        var hits = lookups.GroupBy(l => l.Surface.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First().Candidates, StringComparer.Ordinal);
        var found = words.Select(w => hits.GetValueOrDefault(w.Word.ToLowerInvariant())?
            .FirstOrDefault(h => SameMeaning(h.Translation, w.Gloss, config.NativeLang))?.Id).ToList();

        var missing = Enumerable.Range(0, words.Count).Where(n => found[n] is null).ToList();
        if (missing.Count == 0) return [.. found.Select(id => id!.Value)];
        var created = await store.GetOrCreateManyAsync(config.LearningLang, config.NativeLang, [.. missing.Select(n => words[n])], ct: ct);
        await Db.SaveChangesAsync(ct);
        for (var m = 0; m < missing.Count; m++) found[missing[m]] = created[m].Id;
        return [.. found.Select(id => id!.Value)];
    }

    private static bool SameMeaning(string translation, string gloss, string nativeLang)
    {
        static string Bare(string text, string language)
        {
            var normalized = StageMechanics.Normalize(text);
            return StageMechanics.WithoutLeadingArticle(normalized, language) ?? normalized;
        }
        return Bare(translation, nativeLang) == Bare(gloss, nativeLang);
    }

    /// <summary>
    /// Decodes a sentence automatically via the vocabulary store and <b>saves</b> it in the exercise.
    /// Every word gets an exercise-wide unique <c>wordId</c> (→ individually exchangeable later), the sentence
    /// gets a <c>sentenceId</c>. Unknown words come back with an empty gloss; ambiguous ones with candidates.
    /// </summary>
    [HttpPost("{exerciseId:int}/sentences")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DecodedSentence>> AddSentence(
        int seriesId, int seriesUnitId, int exerciseId, BirkenbihlSentenceInput body, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;
        if (string.IsNullOrWhiteSpace(body.LearningSentence)) return this.ProblemWithCode(ApiErrors.ValidationError, "The sentence in the learning language is required.");

        var config = ConfigOf(exercise);
        var lookups = await decoder.LookupAsync(config.LearningLang, config.NativeLang, body.LearningSentence, ct);

        var sentenceId = NextSentenceSeed(config);
        config.NextSentenceId = sentenceId + 1;
        var wordId = NextWordSeed(config);
        var pairs = new List<WordPair>();
        var words = new List<DecodedWord>();
        foreach (var t in lookups)
        {
            var pair = new WordPair(wordId++, t.Surface, t.Best?.Translation, t.Best?.Id);
            pairs.Add(pair);
            words.Add(ToDecodedWord(pair, t));
        }
        config.NextWordId = wordId;

        var sentence = new BirkenbihlSentence(sentenceId, body.LearningSentence.Trim(),
            (body.NaturalTranslation ?? "").Trim(), pairs);
        config.Sentences.Add(sentence);
        SetConfig(exercise, config);
        await Db.SaveChangesAsync(ct);

        var result = new DecodedSentence(sentenceId, sentence.LearningSentence, sentence.NaturalTranslation, words);
        return CreatedAtAction(nameof(Get), new { seriesId, seriesUnitId, exerciseId }, result);
    }

    /// <summary>
    /// Swaps the meaning of a single word (homonym correction). With <c>vocabularyId</c>, the gloss follows
    /// the chosen card; with only <c>gloss</c>, a free gloss without a card is set. With <c>baseForm</c>, the word is
    /// stored as an inflected form of that base form and linked (B-648).
    /// </summary>
    [HttpPut("{exerciseId:int}/words/{wordId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DecodedWord>> SetWord(
        int seriesId, int seriesUnitId, int exerciseId, int wordId, WordOverride body, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;

        var config = ConfigOf(exercise);
        var (sentence, index) = FindWord(config, wordId);
        if (index < 0) return NotFound();
        var word = sentence.Decoding[index];

        WordPair updated;
        if (body.BaseForm is { } confirmation)
        {
            if (confirmation.BaseFormId <= 0) return this.ProblemWithCode(ApiErrors.ValidationError, "baseForm.baseFormId must be > 0.");
            var baseForm = await Db.Vocabularies.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == confirmation.BaseFormId
                    && v.SourceLanguage == config.LearningLang && v.TargetLanguage == config.NativeLang, ct);
            if (baseForm is null) return this.ProblemWithCode(ApiErrors.InvalidReference, "Base form not found or its language pair does not match the exercise.");
            if (string.Equals(baseForm.Word, word.LearningWord, StringComparison.OrdinalIgnoreCase))
                return this.ProblemWithCode(ApiErrors.ValidationError, "The word is its base form; link it with vocabularyId instead.");
            // The same rule the decoder suggests by: a base form is a verb or unclassified entry without a base form of its
            // own - an inflected form would build a chain, a noun would become a verb's infinitive.
            if (baseForm.BaseFormId is not null || baseForm.PartOfSpeech is not (PartOfSpeech.Verb or PartOfSpeech.Other))
                return this.ProblemWithCode(ApiErrors.ValidationError, "The chosen entry is no base form: it must be a verb (or unclassified) without a base form of its own.");
            var (form, refusal) = await ConfirmFormAsync(config, word.LearningWord, baseForm, confirmation, body.Gloss, ct);
            if (refusal is not null) return this.ProblemWithCode(ApiErrors.ValidationError, refusal);
            updated = word with { Gloss = form!.Translation, VocabularyId = form.Id };
        }
        else if (body.VocabularyId is { } vocabId)
        {
            // Same answer as create and replace of the exercise (B-394): an id ≤ 0 is malformed input, not a missing row.
            if (vocabId <= 0) return this.ProblemWithCode(ApiErrors.ValidationError, "A decoded word's vocabularyId must be > 0 when set.");
            // The card must exist and match the exercise's language pair - otherwise a foreign gloss would be set.
            var card = await Db.Vocabularies.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == vocabId
                    && v.SourceLanguage == config.LearningLang && v.TargetLanguage == config.NativeLang, ct);
            if (card is null) return this.ProblemWithCode(ApiErrors.InvalidReference, "Vocabulary item not found or its language pair does not match the exercise.");
            updated = word with { Gloss = card.Translation, VocabularyId = card.Id };
        }
        else if (string.IsNullOrWhiteSpace(body.Gloss))
        {
            // Remove the gloss; the word stays undecoded and without a card.
            updated = word with { Gloss = null, VocabularyId = null };
        }
        else
        {
            // Free gloss: anchor it in the store anyway, so every word in use sits there and is linked.
            var gloss = body.Gloss.Trim();
            var ids = await AnchorAsync(config, [(word.LearningWord, gloss)], ct);
            updated = word with { Gloss = gloss, VocabularyId = ids[0] };
        }

        sentence.Decoding[index] = updated;
        SetConfig(exercise, config);
        await Db.SaveChangesAsync(ct);

        // Re-determine the candidates for the current spelling (useful for picking another meaning right away).
        var lookups = await decoder.LookupAsync(config.LearningLang, config.NativeLang, updated.LearningWord, ct);
        return ToDecodedWord(updated, lookups.Count > 0 ? lookups[0] : null);
    }

    /// <summary>
    /// B-648 decision 5: the inflected form as its own store entry, linked to its base form - found again on a second
    /// confirmation (same spelling and base form in the language pair), so nothing is created twice. An entry with the same
    /// word and gloss but no base form yet is the same word and gets the link. An existing entry that already belongs to
    /// another base form, is another part of speech, or is the base form itself is refused instead of being rewritten.
    /// </summary>
    private async Task<(Vocabulary? Form, string? Refusal)> ConfirmFormAsync(BirkenbihlConfig config, string learningWord, Vocabulary baseForm,
        BaseFormConfirmation confirmation, string? gloss, CancellationToken ct)
    {
        // Compared here, not in SQL (B-1221): SQLite's lower() folds ASCII only, so a form first stored at a sentence start
        // ("Était") never met "était". The forms of one base form are few.
        var form = (await Db.Vocabularies.Where(v => v.SourceLanguage == config.LearningLang
                && v.TargetLanguage == config.NativeLang && v.BaseFormId == baseForm.Id).ToListAsync(ct))
            .FirstOrDefault(v => string.Equals(v.Word, learningWord, StringComparison.OrdinalIgnoreCase));
        form ??= await store.GetOrCreateAsync(config.LearningLang, learningWord, config.NativeLang,
            string.IsNullOrWhiteSpace(gloss) ? baseForm.Translation : gloss.Trim(), PartOfSpeech.Verb, ct);
        if (form.Id == baseForm.Id)
            return (null, "The word folds to its base form; link it with vocabularyId instead.");
        if (form.BaseFormId is { } other && other != baseForm.Id)
            return (null, $"'{form.Word}' ({form.Translation}) is already a form of another base form; correct it in the vocabulary store first.");
        if (form.PartOfSpeech is not (PartOfSpeech.Verb or PartOfSpeech.Other))
            return (null, $"'{form.Word}' ({form.Translation}) is stored as {form.PartOfSpeech}; only a verb form can be linked to a base form.");
        form.BaseFormId ??= baseForm.Id;
        if (form.PartOfSpeech == PartOfSpeech.Other) form.PartOfSpeech = PartOfSpeech.Verb;
        form.Verb = new VerbInfo
        {
            IsBaseForm = false,
            Infinitive = baseForm.Word,
            Tense = Blank(confirmation.Tense) ?? form.Verb?.Tense,
            Person = Blank(confirmation.Person) ?? form.Verb?.Person,
            Number = Blank(confirmation.Number) ?? form.Verb?.Number,
        };
        await Db.SaveChangesAsync(ct);
        return (form, null);
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>All matching vocabulary cards for the current spelling of a word (for choosing the meaning).</summary>
    [HttpGet("{exerciseId:int}/words/{wordId:int}/candidates")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<VocabCandidate>>> WordCandidates(
        int seriesId, int seriesUnitId, int exerciseId, int wordId, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();

        var config = ConfigOf(exercise);
        var (sentence, index) = FindWord(config, wordId);
        if (index < 0) return NotFound();

        var lookups = await decoder.LookupAsync(config.LearningLang, config.NativeLang, sentence.Decoding[index].LearningWord, ct);
        return lookups.Count == 0 ? new List<VocabCandidate>() : lookups[0].Candidates.Select(ToCandidate).ToList();
    }

    /// <summary>Removes a sentence from the exercise.</summary>
    [HttpDelete("{exerciseId:int}/sentences/{sentenceId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSentence(
        int seriesId, int seriesUnitId, int exerciseId, int sentenceId, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;

        var config = ConfigOf(exercise);
        var removed = config.Sentences.RemoveAll(s => s.SentenceId == sentenceId);
        if (removed == 0) return NotFound();
        SetConfig(exercise, config);
        await Db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Stateless preview: decodes a sentence via the vocabulary store and returns the word tuples,
    /// <b>without</b> saving anything (IDs are <c>0</c> here). Handy to check before creating which
    /// words already exist in the store.
    /// </summary>
    [HttpPost("~/" + ApiRoutes.Creator + "/birkenbihl/decode")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DecodedSentence>> Decode(DecodePreviewInput body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.LearningSentence)) return this.ProblemWithCode(ApiErrors.ValidationError, "The sentence in the learning language is required.");

        var lookups = await decoder.LookupAsync(body.LearningLang, body.NativeLang, body.LearningSentence, ct);
        var words = lookups.Select(t =>
            new DecodedWord(0, t.Surface, t.Best?.Translation, t.Best?.Id, VocabLink.Self(t.Best?.Id), CandidatesOf(t),
                t.BaseFormSuggestion is { } b ? ToCandidate(b) : null)).ToList();
        return new DecodedSentence(0, body.LearningSentence.Trim(), (body.NaturalTranslation ?? "").Trim(), words);
    }

    // Finds a word across the exercise by its wordId; returns the sentence and the index in the decoding (-1 = not found).
    private static (BirkenbihlSentence Sentence, int Index) FindWord(BirkenbihlConfig config, int wordId)
    {
        foreach (var s in config.Sentences)
        {
            var idx = s.Decoding.FindIndex(w => w.WordId == wordId);
            if (idx >= 0) return (s, idx);
        }
        return (null!, -1);
    }
}

/// <summary>Fixed arithmetic problems (manually maintained list). <see cref="Check"/> evaluates the answers.</summary>
[Route(ExerciseRoutes.Base + "/arithmetic")]
[Tags("Creator – Arithmetic")]
public class ArithmeticController(PuglingDbContext db, ExerciseTypeRegistry registry)
    : ExerciseControllerBase<ArithmeticConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.Arithmetic;

    /// <summary>Evaluates the child's solutions against the stored problems (numeric, with tolerance).</summary>
    [HttpPost("{exerciseId:int}/check")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<CheckResult>> Check(int seriesId, int seriesUnitId, int exerciseId, CheckDto body, CancellationToken ct = default) =>
        RunCheckAsync(seriesId, seriesUnitId, exerciseId, body, ct);
}

/// <summary>
/// Quadratic equations (B-710): the author enters the coefficients, the server computes the solution set and
/// <see cref="Check"/> grades an answer as that set.
/// </summary>
[Route(ExerciseRoutes.Base + "/quadratic-equation")]
[Tags("Creator – Quadratic Equation")]
public class QuadraticEquationController(PuglingDbContext db, ExerciseTypeRegistry registry)
    : ExerciseControllerBase<QuadraticEquationConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.QuadraticEquation;

    /// <summary>Rejects a = 0, a negative tolerance and a tolerance wide enough to hit both solutions with one number.</summary>
    protected override Task<RequestProblem?> ValidateConfigAsync(int seriesId, QuadraticEquationConfig config, CancellationToken ct = default) =>
        Task.FromResult(QuadraticEquationExerciseType.Validate(config) is { } error ? RequestProblem.Invalid(error) : null);

    /// <summary>Grades the child's solution sets against the computed ones (per element within the tolerance).</summary>
    [HttpPost("{exerciseId:int}/check")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<CheckResult>> Check(int seriesId, int seriesUnitId, int exerciseId, CheckDto body, CancellationToken ct = default) =>
        RunCheckAsync(seriesId, seriesUnitId, exerciseId, body, ct);
}

/// <summary>
/// Random arithmetic problems: the rules (config) are stored, the concrete problems are delivered by
/// <see cref="Generate"/> on demand. <see cref="Check"/> regenerates the set from the same seed
/// and evaluates it – this keeps the check server-side. The controller inherits the CRUD of the rules.
/// </summary>
[Route(ExerciseRoutes.Base + "/arithmetic-drill")]
[Tags("Creator – Arithmetic Drill")]
public class ArithmeticDrillController(PuglingDbContext db, ExerciseTypeRegistry registry)
    : ExerciseControllerBase<ArithmeticDrillConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.ArithmeticDrill;

    private IGeneratingExerciseType DrillType => (IGeneratingExerciseType)Registry.Require(TypeKey);

    /// <summary>
    /// Generates a random set according to the stored rules. The used
    /// <c>Seed</c> is also returned – send it along with the later <see cref="Check"/>, so exactly this set is evaluated.
    /// </summary>
    [HttpPost("{exerciseId:int}/generate")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GeneratedDrill>> Generate(int seriesId, int seriesUnitId, int exerciseId, [FromQuery] int? seed, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (ArithmeticDrillExerciseType.Validate(ConfigOf(exercise)) is { } error) return this.ProblemWithCode(ApiErrors.ValidationError, error);

        var (effectiveSeed, problems) = DrillType.Generate(exercise.ConfigJson, seed);
        return new GeneratedDrill(exercise.Id, exercise.Title, effectiveSeed, problems);
    }

    /// <summary>Evaluates a previously generated set: the same <c>Seed</c> is regenerated and checked.</summary>
    [HttpPost("{exerciseId:int}/check")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CheckResult>> Check(int seriesId, int seriesUnitId, int exerciseId, CheckDto body, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (ArithmeticDrillExerciseType.Validate(ConfigOf(exercise)) is { } error) return this.ProblemWithCode(ApiErrors.ValidationError, error);

        return DrillType.Check(exercise.ConfigJson, body.Answers, body.Seed) is { } result
            ? result
            : this.ProblemWithCode(ApiErrors.ValidationError, "The seed of the generated problem must be provided for evaluation.");
    }
}

/// <summary>Lists to be memorized (e.g. the federal states). <see cref="Check"/> counts the given entries.</summary>
[Route(ExerciseRoutes.Base + "/list")]
[Tags("Creator – List")]
public class ListController(PuglingDbContext db, ExerciseTypeRegistry registry)
    : ExerciseControllerBase<ListConfig>(db, registry)
{
    /// <inheritdoc/>
    protected override string TypeKey => ExerciseTypeKeys.List;

    /// <summary>
    /// The instruction is mandatory here, unlike in the other types that offer one. It is the <b>only</b> text
    /// on the card: the entries are the solutions, so a list without an instruction asks the child to name
    /// something without saying what. The play path can supply the rule ("one that has not come up yet") but
    /// never the subject, and <c>ItemsOf</c> sees only the config – not even the exercise title is reachable there.
    /// </summary>
    protected override Task<RequestProblem?> ValidateConfigAsync(int seriesId, ListConfig config, CancellationToken ct = default) =>
        Task.FromResult<RequestProblem?>(string.IsNullOrWhiteSpace(config.Instruction)
            ? RequestProblem.Invalid("Instruction is required for a list: it is the only question the card can show.")
            : null);

    /// <summary>Evaluates the given entries – as a set, or position-exact with <c>Ordered</c>.</summary>
    [HttpPost("{exerciseId:int}/check")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<CheckResult>> Check(int seriesId, int seriesUnitId, int exerciseId, CheckDto body, CancellationToken ct = default) =>
        RunCheckAsync(seriesId, seriesUnitId, exerciseId, body, ct);
}
