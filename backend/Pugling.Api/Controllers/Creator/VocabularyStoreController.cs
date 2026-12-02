using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

/// <summary>
/// Atomic vocabulary store ("single source of truth"). Sentences and exercises later reference these entries
/// via their <c>Key</c>. The store is child-neutral (shared catalog, adult only) and built
/// so that the data work can be offloaded to an agent: create "simply" (word only),
/// specifically filter unfinished vocabulary entries, mass-create/complete via batch/lookup, and
/// navigate the form family (go→went→gone) via the base-form edge.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/vocabulary")]
[Tags("Creator – Vocabulary Store")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public class VocabularyStoreController(PuglingDbContext db, VocabularyStoreService store) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    static VocabularyResponse Map(Vocabulary v) =>
        new(v.Id, v.Key, v.Version, v.SourceLanguage, v.TargetLanguage, v.Word, v.Translation,
            v.TranslationAlternatives,
            v.PartOfSpeech, v.Noun, v.Verb, v.BaseFormId, v.BaseForm?.Key, v.BaseFormRelation,
            v.PronunciationAudioUrl,
            v.TagLinks.Select(l => l.VocabTag!.Name).OrderBy(n => n, StringComparer.Ordinal).ToList(),
            v.CreatedAt);

    /// <summary>Base query with the navigations needed for <see cref="Map"/> (base form + tags).</summary>
    private IQueryable<Vocabulary> WithGraph(IQueryable<Vocabulary> q) =>
        q.Include(v => v.BaseForm).Include(v => v.TagLinks).ThenInclude(l => l.VocabTag);

    /// <summary>
    /// List of vocabulary entries, optionally filtered. The completeness filters map the three agent criteria:
    /// <paramref name="untranslated"/> (not translated), <paramref name="incomplete"/> (incomplete),
    /// and <paramref name="linked"/> (with/without base-form link). <paramref name="tag"/> lets you
    /// filter by tags (e.g. "chapter 5"); multiple tags are OR-combined by default,
    /// <paramref name="matchAll"/> switches to AND. The total count (before paging) is in the header
    /// <c>X-Total-Count</c>.
    /// </summary>
    /// <param name="search">Full text in word/translation/key (substring).</param>
    /// <param name="word">Substring filter on the word alone (source language).</param>
    /// <param name="translation">Substring filter on the translation alone (target language).</param>
    /// <param name="partOfSpeech">Exact part of speech.</param>
    /// <param name="untranslated">true = only entries without translation.</param>
    /// <param name="incomplete">true = only incomplete entries: no translation, part of speech "Other", a noun without the
    /// details of its (source) language - article, gender and plural in fr/de/es/it, the plural in English, genitive and
    /// gender in Latin - or a verb without verb details, or an inflected verb form without its base form.</param>
    /// <param name="linked">true = only linked (base form set), false = only unlinked.</param>
    /// <param name="baseFormsOnly">true = only base forms (no inflected forms); clear alias for authoring, functionally like <c>linked=false</c>.</param>
    /// <param name="sourceLanguage">Filter on the source language.</param>
    /// <param name="targetLanguage">Filter on the target language.</param>
    /// <param name="tag">One or more tag names (repeatable).</param>
    /// <param name="matchAll">With multiple tags: true = all (AND), false = any (OR, default).</param>
    /// <param name="sort">Sort column: <c>key</c> (default), <c>word</c>, <c>translation</c>, <c>pos</c>, <c>created</c>.
    /// Short form <c>-word</c> = descending.</param>
    /// <param name="dir"><c>asc</c> (default) or <c>desc</c>; takes precedence over a <c>-</c> prefix in <paramref name="sort"/>.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500).</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    public async Task<IEnumerable<VocabularyResponse>> List(
        [FromQuery] string? search = null,
        [FromQuery] string? word = null,
        [FromQuery] string? translation = null,
        [FromQuery] PartOfSpeech? partOfSpeech = null,
        [FromQuery] bool? untranslated = null,
        [FromQuery] bool? incomplete = null,
        [FromQuery] bool? linked = null,
        [FromQuery] bool? baseFormsOnly = null,
        [FromQuery] string? sourceLanguage = null,
        [FromQuery] string? targetLanguage = null,
        [FromQuery] string[]? tag = null,
        [FromQuery] bool matchAll = false,
        [FromQuery] string? sort = null,
        [FromQuery] string? dir = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var query = db.Vocabularies.AsNoTracking().AsQueryable();

        if (partOfSpeech is not null)
            query = query.Where(v => v.PartOfSpeech == partOfSpeech);
        // LIKE, not Contains: EF maps Contains to SQLite's byte-exact instr() - see SearchPattern (B-135).
        // Word and Translation carry the NOCASE collation, and it does NOT help here: a collation acts on
        // equality, never on a substring match. That is the trap this endpoint looked immune to.
        // The two narrow filters fold too: the contract documents them as "substring filter" exactly like
        // `search` (only `partOfSpeech` says "exact"), so one endpoint must not answer two different ways
        // depending on which parameter the caller reaches for.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(v => EF.Functions.Like(v.Word, pattern, SearchPattern.Escape)
                || EF.Functions.Like(v.Translation, pattern, SearchPattern.Escape)
                || EF.Functions.Like(v.Key, pattern, SearchPattern.Escape));
        }
        if (!string.IsNullOrWhiteSpace(word))
        {
            var wordPattern = SearchPattern.Contains(word);
            query = query.Where(v => EF.Functions.Like(v.Word, wordPattern, SearchPattern.Escape));
        }
        if (!string.IsNullOrWhiteSpace(translation))
        {
            var translationPattern = SearchPattern.Contains(translation);
            query = query.Where(v => EF.Functions.Like(v.Translation, translationPattern, SearchPattern.Escape));
        }
        if (untranslated is true)
            query = query.Where(v => v.Translation == "");
        if (linked is bool wantLinked)
            query = wantLinked ? query.Where(v => v.BaseFormId != null) : query.Where(v => v.BaseFormId == null);
        if (baseFormsOnly is true)
            query = query.Where(v => v.BaseFormId == null);
        if (!string.IsNullOrWhiteSpace(sourceLanguage))
            query = query.Where(v => v.SourceLanguage == sourceLanguage);
        if (!string.IsNullOrWhiteSpace(targetLanguage))
            query = query.Where(v => v.TargetLanguage == targetLanguage);

        var tags = tag?.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (tags is { Count: > 0 })
        {
            if (matchAll)
                foreach (var name in tags)
                    query = query.Where(v => v.TagLinks.Any(l => l.VocabTag!.Name == name));
            else
                query = query.Where(v => v.TagLinks.Any(l => tags.Contains(l.VocabTag!.Name)));
        }
        if (incomplete is true)
        {
            // B-647: completeness reads noun/verb details behind a JSON converter, which EF cannot translate. A narrow
            // projection of the already filtered rows is checked in memory and narrows the query to their ids, so
            // sorting, paging and X-Total-Count stay in SQL.
            var candidates = await query.Select(v => new { v.Id, v.Translation, v.SourceLanguage, v.PartOfSpeech, v.Noun, v.Verb, v.BaseFormId })
                .ToListAsync(ct);
            var ids = candidates.Where(c => VocabularyGrammar.IsIncomplete(c.Translation, c.SourceLanguage, c.PartOfSpeech, c.Noun, c.Verb, c.BaseFormId))
                .Select(c => c.Id).ToList();
            query = query.Where(v => ids.Contains(v.Id));
        }

        var items = await WithGraph(ApplySort(query, SortingExtensions.ParseSort(sort, dir))).ToPagedListAsync(Response, skip, take, ct);
        return items.Select(Map);
    }

    /// <summary>
    /// Applies the sorting allowed via whitelist; every variant ends with <c>Id</c> as a tiebreaker,
    /// so the paging window stays deterministic. Unknown/empty keys → default by <c>Key</c>.
    /// </summary>
    private static IOrderedQueryable<Vocabulary> ApplySort(IQueryable<Vocabulary> q, (string? Key, bool Desc) sort) =>
        (sort.Key?.ToLowerInvariant(), sort.Desc) switch
        {
            ("word", false) => q.OrderBy(v => v.Word).ThenBy(v => v.Id),
            ("word", true) => q.OrderByDescending(v => v.Word).ThenBy(v => v.Id),
            ("translation", false) => q.OrderBy(v => v.Translation).ThenBy(v => v.Id),
            ("translation", true) => q.OrderByDescending(v => v.Translation).ThenBy(v => v.Id),
            ("pos", false) => q.OrderBy(v => v.PartOfSpeech).ThenBy(v => v.Id),
            ("pos", true) => q.OrderByDescending(v => v.PartOfSpeech).ThenBy(v => v.Id),
            ("created", false) => q.OrderBy(v => v.CreatedAt).ThenBy(v => v.Id),
            ("created", true) => q.OrderByDescending(v => v.CreatedAt).ThenBy(v => v.Id),
            (_, true) => q.OrderByDescending(v => v.Key).ThenBy(v => v.Id),
            _ => q.OrderBy(v => v.Key).ThenBy(v => v.Id),
        };

    /// <summary>A vocabulary entry by numeric id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VocabularyResponse>> Get(int id, CancellationToken ct = default)
    {
        var v = await WithGraph(db.Vocabularies.AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id, ct);
        return v is null ? NotFound() : Map(v);
    }

    /// <summary>A vocabulary entry by stable key (reference slug).</summary>
    [HttpGet("by-key/{key}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VocabularyResponse>> GetByKey(string key, CancellationToken ct = default)
    {
        var v = await WithGraph(db.Vocabularies.AsNoTracking()).FirstOrDefaultAsync(x => x.Key == key, ct);
        return v is null ? NotFound() : Map(v);
    }

    /// <summary>
    /// All forms of a base-form family (e.g. go → went → gone). Starting from an arbitrary form,
    /// the base form is determined (<c>BaseFormId ?? Id</c>) and delivered along with all forms referencing it –
    /// each with its <c>BaseFormRelation</c> label. The base form comes first.
    /// </summary>
    [HttpGet("{id:int}/forms")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<VocabularyResponse>>> Forms(int id, CancellationToken ct = default)
    {
        var self = await db.Vocabularies.AsNoTracking().Select(v => new { v.Id, v.BaseFormId })
            .FirstOrDefaultAsync(v => v.Id == id, ct);
        if (self is null) return NotFound();

        var baseId = self.BaseFormId ?? self.Id;
        var family = await WithGraph(db.Vocabularies.AsNoTracking())
            .Where(v => v.Id == baseId || v.BaseFormId == baseId)
            .ToListAsync(ct);

        // Base form first, then the inflected forms stably by key.
        return family
            .OrderByDescending(v => v.Id == baseId).ThenBy(v => v.Key, StringComparer.Ordinal)
            .Select(Map).ToList();
    }

    /// <summary>
    /// Creates a vocabulary entry. If the key is missing, a unique one is generated; BaseFormKey (if set) must exist.
    /// With <c>reuseExisting</c> an entry whose current content folds like the sent word and translation comes back with 200 instead
    /// (alternatives merged).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VocabularyResponse>> Create(CreateVocabularyDto dto, CancellationToken ct = default)
    {
        var outcome = await CreateCoreAsync(dto, ct);
        return outcome.Kind switch
        {
            CreateKind.Created => CreatedAtAction(nameof(Get), new { id = outcome.Vocab!.Id }, Map(outcome.Vocab)),
            CreateKind.Reused => Ok(Map(outcome.Vocab!)),
            CreateKind.Conflict => this.ProblemWithCode(ApiErrors.DuplicateKey, outcome.Error),
            CreateKind.UnknownReference => this.ProblemWithCode(ApiErrors.InvalidReference, outcome.Error),
            _ => this.ProblemWithCode(ApiErrors.ValidationError, outcome.Error),
        };
    }

    private enum CreateKind { Created, Reused, Conflict, UnknownReference, Error }
    private record CreateOutcome(CreateKind Kind, Vocabulary? Vocab, string? Key, string? Error);

    /// <summary>
    /// Shared creation logic for single POST and batch. Creates and loads base form + tags for the response.
    /// An already taken, explicitly set key returns <see cref="CreateKind.Conflict"/> (the caller
    /// decides: 409 individually or idempotent "existing" in the batch).
    /// </summary>
    private async Task<CreateOutcome> CreateCoreAsync(CreateVocabularyDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Word))
            return new(CreateKind.Error, null, null, "Word is required.");
        var explicitKey = string.IsNullOrWhiteSpace(dto.Key) ? null : dto.Key.Trim();
        var generated = VocabKey.Generate(dto.SourceLanguage, dto.Word, dto.TargetLanguage, dto.Translation ?? "");
        // Silently ignoring the flag would hand back a 409 or a new entry the caller did not ask for.
        if (dto.ReuseExisting == true && explicitKey is not null)
            return new(CreateKind.Error, null, explicitKey, "reuseExisting works only without a key; an explicit key is never reused.");
        if (VocabularyGrammar.ArticleConflict(dto.Word, dto.SourceLanguage, dto.Noun) is { } conflict)
            return new(CreateKind.Error, null, explicitKey ?? generated, conflict);

        // An explicit key that is taken answers first: a repeated batch stays "existing" even if its base form went away.
        if (explicitKey is not null && await db.Vocabularies.AnyAsync(v => v.Key == explicitKey, ct))
            return new(CreateKind.Conflict, null, explicitKey, $"Key '{explicitKey}' already exists.");

        // Before the reuse branch, so the flag never turns an invalid payload into a 200.
        int? baseFormId = null;
        if (!string.IsNullOrWhiteSpace(dto.BaseFormKey))
        {
            baseFormId = await db.Vocabularies.Where(v => v.Key == dto.BaseFormKey)
                .Select(v => (int?)v.Id).FirstOrDefaultAsync(ct);
            if (baseFormId is null) return new(CreateKind.UnknownReference, null, explicitKey ?? generated, $"BaseFormKey '{dto.BaseFormKey}' not found.");
        }

        string key;
        if (explicitKey is null)
        {
            // Only the server folds case, diacritics and ß against what every entry says now - a client cannot rebuild
            // that, so "is this word already there?" is answered here (B-277).
            if (dto.ReuseExisting == true
                && await store.FindAsync(dto.SourceLanguage, dto.Word, dto.TargetLanguage, dto.Translation ?? "", ct) is { } existing)
            {
                // Additive only, like PATCH: alternatives and tags join the entry's own, nothing else is overwritten.
                await LoadGraphAsync(existing, ct);
                existing.TranslationAlternatives = VocabularyStoreService.CleanAlternatives(
                    [.. existing.TranslationAlternatives ?? [], .. dto.TranslationAlternatives ?? []], existing.Translation);
                await ApplyTagsAsync(existing, dto.Tags, ct);
                await db.SaveChangesAsync(ct);
                return new(CreateKind.Reused, existing, existing.Key, null);
            }
            key = await store.UniqueKeyAsync(generated, ct);
        }
        else
            key = explicitKey;

        var vocab = new Vocabulary
        {
            Key = key,
            Version = string.IsNullOrWhiteSpace(dto.Version) ? "1.0" : dto.Version,
            SourceLanguage = dto.SourceLanguage,
            TargetLanguage = dto.TargetLanguage,
            Word = dto.Word,
            Translation = dto.Translation ?? "",
            TranslationAlternatives = VocabularyStoreService.CleanAlternatives(dto.TranslationAlternatives, dto.Translation ?? ""),
            PartOfSpeech = dto.PartOfSpeech ?? Contracts.PartOfSpeech.Other,
            Noun = dto.Noun,
            Verb = dto.Verb,
            BaseFormId = baseFormId,
            BaseFormRelation = string.IsNullOrWhiteSpace(dto.BaseFormRelation) ? null : dto.BaseFormRelation.Trim(),
            PronunciationAudioUrl = AudioUrlOrNull(dto.PronunciationAudioUrl),
        };
        db.Vocabularies.Add(vocab);
        await ApplyTagsAsync(vocab, dto.Tags, ct);
        await db.SaveChangesAsync(ct);

        await LoadGraphAsync(vocab, ct);
        return new(CreateKind.Created, vocab, key, null);
    }

    /// <summary>Changes a vocabulary entry (partial).</summary>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VocabularyResponse>> Update(int id, UpdateVocabularyDto dto, CancellationToken ct = default)
    {
        var (status, vocab, error) = await UpdateCoreAsync(id, dto, ct);
        return status switch
        {
            UpdateStatus.Ok => Map(vocab!),
            UpdateStatus.NotFound => NotFound(),
            UpdateStatus.UnknownReference => this.ProblemWithCode(ApiErrors.InvalidReference, error),
            _ => this.ProblemWithCode(ApiErrors.ValidationError, error),
        };
    }

    private enum UpdateStatus { Ok, NotFound, UnknownReference, Error }

    /// <summary>Shared update logic for single PATCH and batch (loads base form + tags for the response).</summary>
    private async Task<(UpdateStatus Status, Vocabulary? Vocab, string? Error)> UpdateCoreAsync(int id, UpdateVocabularyDto dto, CancellationToken ct)
    {
        var vocab = await db.Vocabularies.Include(v => v.TagLinks).ThenInclude(l => l.VocabTag)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
        if (vocab is null) return (UpdateStatus.NotFound, null, null);
        // Against the state after this PATCH (changing only the word or only the article can create the contradiction),
        // but before touching the tracked entity: the batch saves later items through the same context.
        // Only a contradiction this PATCH creates is refused: a stored entry from before B-647 may carry the German article
        // ("die" on "la ville"), and the edit form resends word and noun unchanged with every save - an unrelated edit
        // (translation, tags) must not be blocked by the stored contradiction.
        if (VocabularyGrammar.ArticleConflict(dto.Word ?? vocab.Word, dto.SourceLanguage ?? vocab.SourceLanguage,
                dto.Noun ?? vocab.Noun) is { } conflict
            && conflict != VocabularyGrammar.ArticleConflict(vocab.Word, vocab.SourceLanguage, vocab.Noun))
            return (UpdateStatus.Error, null, conflict);

        // The base form is resolved before the first change as well (B-1222): a refusal after the assignments left the
        // tracked entity half-changed, and the next entry of a batch saved it through the shared context.
        int? baseFormId = null;
        if (!string.IsNullOrWhiteSpace(dto.BaseFormKey))
        {
            if (dto.BaseFormKey == vocab.Key) return (UpdateStatus.Error, null, "A vocabulary item cannot be its own base form.");
            baseFormId = await db.Vocabularies.Where(v => v.Key == dto.BaseFormKey)
                .Select(v => (int?)v.Id).FirstOrDefaultAsync(ct);
            if (baseFormId is null) return (UpdateStatus.UnknownReference, null, $"BaseFormKey '{dto.BaseFormKey}' not found.");
        }

        if (dto.Version is not null) vocab.Version = dto.Version;
        if (dto.SourceLanguage is not null) vocab.SourceLanguage = dto.SourceLanguage;
        if (dto.TargetLanguage is not null) vocab.TargetLanguage = dto.TargetLanguage;
        if (dto.Word is not null) vocab.Word = dto.Word;
        if (dto.Translation is not null) vocab.Translation = dto.Translation;
        // Value first, switch second: a form sending both "- no alternatives -" and the old list must end up
        // empty (see the PATCH semantics in CLAUDE.md).
        if (dto.TranslationAlternatives is not null) vocab.TranslationAlternatives = dto.TranslationAlternatives;
        if (dto.ClearTranslationAlternatives) vocab.TranslationAlternatives = null;
        // Cleaned against the translation that stands AFTER this PATCH, and unconditionally: a PATCH that only
        // moves the translation onto a word already listed as an alternative would otherwise leave it there
        // twice ("also: sehr groß" under "sehr groß"). Reassigning an unchanged list costs no UPDATE - the
        // JSON value comparer compares by content.
        vocab.TranslationAlternatives = VocabularyStoreService.CleanAlternatives(vocab.TranslationAlternatives, vocab.Translation);
        if (dto.PartOfSpeech is not null) vocab.PartOfSpeech = dto.PartOfSpeech.Value;
        if (dto.Noun is not null) vocab.Noun = dto.Noun;
        if (dto.Verb is not null) vocab.Verb = dto.Verb;
        if (dto.PronunciationAudioUrl is not null) vocab.PronunciationAudioUrl = AudioUrlOrNull(dto.PronunciationAudioUrl);

        if (dto.BaseFormKey is not null)
        {
            // Blanks are no key: create treats them as "not given", so here they mean the same as "" - remove the link (B-389).
            if (string.IsNullOrWhiteSpace(dto.BaseFormKey))
            {
                vocab.BaseFormId = null;
                vocab.BaseFormRelation = null;
            }
            else
            {
                vocab.BaseFormId = baseFormId;
            }
        }
        if (dto.BaseFormRelation is not null)
            vocab.BaseFormRelation = dto.BaseFormRelation.Trim() is { Length: > 0 } r ? r : null;

        await ApplyTagsAsync(vocab, dto.Tags, ct);
        await db.SaveChangesAsync(ct);
        await LoadGraphAsync(vocab, ct);
        return (UpdateStatus.Ok, vocab, null);
    }

    /// <summary>
    /// A blank pronunciation URL means "no URL": the edit form sends a cleared field as <c>""</c>, and the store keeps a
    /// single state for "none" so no reader has to know two (B-791).
    /// </summary>
    private static string? AudioUrlOrNull(string? url) => string.IsNullOrWhiteSpace(url) ? null : url.Trim();

    /// <summary>
    /// Deletes a vocabulary entry. Not possible while it is the base form of other entries or while an exercise (vocabulary
    /// item, cloze gap, translation pair, decoded Birkenbihl word) references it - see <c>usage</c>.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var vocab = await db.Vocabularies.FindAsync([id], ct);
        if (vocab is null) return NotFound();

        if (await db.Vocabularies.AnyAsync(v => v.BaseFormId == id, ct))
            return this.ProblemWithCode(ApiErrors.VocabularyInUse, "The vocabulary item is the base form of other entries and cannot be deleted.");

        // Prevents silent "(vocabulary missing)" placeholders in exercises that reference the entry.
        if ((await ReferencingExercisesAsync(vocab.Id, vocab.Key, ct)).Count > 0)
            return this.ProblemWithCode(ApiErrors.VocabularyInUse, "The vocabulary item is used in one or more exercises and cannot be deleted.");

        db.Vocabularies.Remove(vocab);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Which exercises reference the vocabulary entry – vocabulary exercises via their <see cref="ExerciseItem"/> rows (by id),
    /// cloze texts via <see cref="Gap.VocabKey"/>, translations and Birkenbihl decodings via their <c>vocabularyId</c> in the config.
    /// Basis for the delete protection and the author view.
    /// </summary>
    [HttpGet("{id:int}/usage")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<VocabUsage>>> Usage(int id, CancellationToken ct = default)
    {
        var key = await db.Vocabularies.Where(v => v.Id == id).Select(v => v.Key).FirstOrDefaultAsync(ct);
        if (key is null) return NotFound();
        return await ReferencingExercisesAsync(id, key, ct);
    }

    /// <summary>
    /// Finds referencing exercises: vocabulary exercises via the <see cref="ExerciseItem"/> table (by vocabulary id),
    /// cloze texts by key, translations and Birkenbihl decodings by id in the ConfigJson (SQL pre-filter + precise JSON check).
    /// </summary>
    private async Task<List<VocabUsage>> ReferencingExercisesAsync(int id, string key, CancellationToken ct)
    {
        // Vocabulary exercises: the reference lives in the item table (no longer in the ConfigJson).
        var viaItems = await db.ExerciseItems.AsNoTracking()
            .Where(i => i.VocabularyId == id)
            .Select(i => new
            {
                i.Exercise!.Id,
                i.Exercise.Title,
                i.Exercise.Type,
                i.Exercise.SeriesUnitId,
                SubjectId = i.Exercise.SeriesUnit!.Series!.SubjectId,
            })
            .Distinct()
            .ToListAsync(ct);
        var used = viaItems
            .Select(e => new VocabUsage(e.Id, e.Title, e.Type.ToString(), e.SeriesUnitId, e.SubjectId))
            .ToList();

        // Cloze texts: a key reference in the ConfigJson.
        var clozeCandidates = await db.Exercises.AsNoTracking().Include(e => e.SeriesUnit!).ThenInclude(u => u.Series!)
            .Where(e => e.Type == ExerciseTypeKeys.Cloze && e.ConfigJson.Contains(key))
            .ToListAsync(ct);
        foreach (var e in clozeCandidates)
        {
            var referenced = JsonSerializer.Deserialize<ClozeConfig>(e.ConfigJson, JsonOptions)?.Gaps.Any(g => g.VocabKey == key) ?? false;
            if (referenced)
                used.Add(new VocabUsage(e.Id, e.Title, e.Type.ToString(), e.SeriesUnitId, e.SeriesUnit?.Series?.SubjectId));
        }
        // Translations, Birkenbihl decodings and cloze gap decodings (B-650): an id reference in the ConfigJson. Without it, deleting the entry would
        // leave a dead id that a client sends back unchanged - and the exercise could no longer be saved (B-386, B-387).
        // The text match only pre-filters; the deserialized config decides, so an id inside a sentence does not lock.
        var idText = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var idCandidates = await db.Exercises.AsNoTracking().Include(e => e.SeriesUnit!).ThenInclude(u => u.Series!)
            .Where(e => (e.Type == ExerciseTypeKeys.Translation || e.Type == ExerciseTypeKeys.Birkenbihl
                    || e.Type == ExerciseTypeKeys.Cloze) && e.ConfigJson.Contains(idText))
            .ToListAsync(ct);
        foreach (var e in idCandidates)
        {
            // A cloze may reference the entry by key and by a decoded word's id; it is one usage.
            if (LinkedVocabularyIds(e).Contains(id) && used.All(u => u.ExerciseId != e.Id))
                used.Add(new VocabUsage(e.Id, e.Title, e.Type.ToString(), e.SeriesUnitId, e.SeriesUnit?.Series?.SubjectId));
        }
        return used;
    }

    /// <summary>The store ids an exercise's config links by id; only the types that carry such a link return any.</summary>
    private static IEnumerable<int?> LinkedVocabularyIds(Exercise e) => e.Type switch
    {
        ExerciseTypeKeys.Translation =>
            JsonSerializer.Deserialize<TranslationConfig>(e.ConfigJson, JsonOptions)?.Items.Select(i => i.VocabularyId) ?? [],
        ExerciseTypeKeys.Birkenbihl =>
            JsonSerializer.Deserialize<BirkenbihlConfig>(e.ConfigJson, JsonOptions)?.Sentences
                .SelectMany(s => s.Decoding).Select(w => w.VocabularyId) ?? [],
        // B-650: a gap's word-for-word decoding links its words by id like the Birkenbihl decoding.
        ExerciseTypeKeys.Cloze =>
            JsonSerializer.Deserialize<ClozeConfig>(e.ConfigJson, JsonOptions)?.Gaps
                .SelectMany(g => g.Decoding ?? []).Select(w => w.VocabularyId) ?? [],
        _ => [],
    };

    // ---- Agent primitives: lookup (dedup) + batch create/append ------------------------------

    /// <summary>
    /// Existence check for the text→vocabulary extraction (dedup before the agent creates). The comparison runs
    /// case-insensitively over <c>Word</c>, optionally filtered by language pair. Additionally, it can be checked
    /// which <paramref name="request"/>.Keys already exist (e.g. to validate exercise refs).
    /// </summary>
    [HttpPost("lookup")]
    public async Task<ActionResult<LookupResponse>> Lookup(LookupRequest request, CancellationToken ct = default)
    {
        var words = (request.Words ?? [])
            .Select(w => w.Trim()).Where(w => w.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var results = new List<LookupResult>();
        if (words.Count > 0)
        {
            // No ToLower(): the column carries the NOCASE collation, so the comparison is case-insensitive by
            // itself - and *only* without an expression around the column does the index on Word apply. This
            // used to be a full table scan over the largest store, in the hottest creator path (the duplicate
            // lookup on create).
            var q = db.Vocabularies.AsNoTracking().Where(v => words.Contains(v.Word));
            if (!string.IsNullOrWhiteSpace(request.SourceLanguage))
                q = q.Where(v => v.SourceLanguage == request.SourceLanguage);
            if (!string.IsNullOrWhiteSpace(request.TargetLanguage))
                q = q.Where(v => v.TargetLanguage == request.TargetLanguage);

            var matches = await WithGraph(q).ToListAsync(ct);
            results = words.Select(w =>
            {
                var hits = matches.Where(m => string.Equals(m.Word, w, StringComparison.OrdinalIgnoreCase))
                    .Select(Map).ToList();
                return new LookupResult(w, hits.Count > 0, hits);
            }).ToList();
        }

        var keys = (request.Keys ?? []).Select(k => k.Trim()).Where(k => k.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var existingKeys = keys.Count == 0
            ? []
            : await db.Vocabularies.AsNoTracking().Where(v => keys.Contains(v.Key)).Select(v => v.Key).ToListAsync(ct);

        return new LookupResponse(results, existingKeys);
    }

    /// <summary>
    /// Creates many vocabulary entries in one call – idempotent: an already existing, explicitly set
    /// key returns status <c>existing</c> (no error), so the same batch can be safely repeated.
    /// Without a key, the server generates a unique one (status <c>created</c>) – or, with <c>reuseExisting</c>, reports
    /// the entry that says this word and translation now (status <c>existing</c>, alternatives and tags added). Language logic
    /// (tokenizing/translating) is up to the caller – the API only manages the data.
    /// </summary>
    [HttpPost("batch")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<BatchItemResult>>> CreateBatch(List<CreateVocabularyDto> items, CancellationToken ct = default)
    {
        if (items is not { Count: > 0 }) return this.ProblemWithCode(ApiErrors.ValidationError, "At least one entry is required.");

        var results = new List<BatchItemResult>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var outcome = await CreateCoreAsync(items[i], ct);
            switch (outcome.Kind)
            {
                case CreateKind.Created:
                    results.Add(new(i, BatchItemStatus.Created, outcome.Vocab!.Id, outcome.Vocab.Key, null));
                    break;
                case CreateKind.Reused:
                    results.Add(new(i, BatchItemStatus.Existing, outcome.Vocab!.Id, outcome.Vocab.Key, null));
                    break;
                case CreateKind.Conflict:
                    // Idempotent: an entry with this key already exists - report it back instead of failing.
                    var existingId = await db.Vocabularies.Where(v => v.Key == outcome.Key).Select(v => (int?)v.Id).FirstOrDefaultAsync(ct);
                    results.Add(new(i, BatchItemStatus.Existing, existingId, outcome.Key, null));
                    break;
                default:
                    results.Add(new(i, BatchItemStatus.Error, null, outcome.Key, outcome.Error));
                    break;
            }
        }
        return results;
    }

    /// <summary>Adds fields to many vocabulary entries in one call (same merge semantics as single PATCH).</summary>
    [HttpPatch("batch")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<BatchItemResult>>> UpdateBatch(List<BatchUpdateItem> items, CancellationToken ct = default)
    {
        if (items is not { Count: > 0 }) return this.ProblemWithCode(ApiErrors.ValidationError, "At least one entry is required.");

        var results = new List<BatchItemResult>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var it = items[i];
            var (status, vocab, error) = await UpdateCoreAsync(it.Id, new UpdateVocabularyDto(
                it.Version, it.SourceLanguage, it.TargetLanguage, it.Word, it.Translation, it.PartOfSpeech,
                it.Noun, it.Verb, it.BaseFormKey, it.BaseFormRelation, it.PronunciationAudioUrl, it.Tags,
                it.TranslationAlternatives, it.ClearTranslationAlternatives), ct);
            results.Add(status switch
            {
                UpdateStatus.Ok => new(i, BatchItemStatus.Updated, vocab!.Id, vocab.Key, null),
                UpdateStatus.NotFound => new(i, BatchItemStatus.NotFound, it.Id, null, $"Vocabulary item {it.Id} not found."),
                _ => new(i, BatchItemStatus.Error, it.Id, null, error),
            });
        }
        return results;
    }

    // ---- Helpers -------------------------------------------------------------------------------------

    /// <summary>Loads base form + tags of a tracked vocabulary entry for the response projection.</summary>
    private async Task LoadGraphAsync(Vocabulary vocab, CancellationToken ct)
    {
        await db.Entry(vocab).Reference(v => v.BaseForm).LoadAsync(ct);
        await db.Entry(vocab).Collection(v => v.TagLinks).Query().Include(l => l.VocabTag).LoadAsync(ct);
    }

    /// <summary>
    /// Links the vocabulary entry with the named tags (create-if-missing, exact name, additive – already
    /// linked ones are skipped). Expects the vocabulary entry's existing <c>TagLinks</c> to be loaded.
    /// </summary>
    private async Task ApplyTagsAsync(Vocabulary vocab, List<string>? tagNames, CancellationToken ct)
    {
        if (tagNames is null) return;
        var names = tagNames.Select(n => n.Trim()).Where(n => n.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (names.Count == 0) return;

        var existing = await db.VocabTags.Where(t => names.Contains(t.Name)).ToListAsync(ct);
        var byName = existing.ToDictionary(t => t.Name, StringComparer.Ordinal);
        var already = vocab.TagLinks.Where(l => l.VocabTag is not null).Select(l => l.VocabTag!.Name).ToHashSet(StringComparer.Ordinal);

        foreach (var name in names)
        {
            if (already.Contains(name)) continue;
            if (!byName.TryGetValue(name, out var tag))
            {
                tag = new VocabTag { Name = name };
                db.VocabTags.Add(tag);
                byName[name] = tag;
            }
            vocab.TagLinks.Add(new VocabTagLink { VocabTag = tag, Vocabulary = vocab });
        }
    }
}
