using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

// ExercisePayload<TConfig>/ExerciseResponse<TConfig> live in the contract project (Pugling.Contracts.Creator).

/// <summary>
/// Shared CRUD logic for all exercise types under a textbook series unit.
/// Concrete controllers set only the route + <see cref="Type"/>; the type-specific
/// configuration (<typeparamref name="TConfig"/>) is stored as JSON and
/// transferred fully typed in the API.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public abstract class ExerciseControllerBase<TConfig>(PuglingDbContext db, ExerciseTypeRegistry registry) : ControllerBase
    where TConfig : class, new()
{
    /// <summary>Exercise type key managed by this controller (= <see cref="IExerciseType.Key"/>, value of <see cref="Exercise.Type"/>).</summary>
    protected abstract string TypeKey { get; }

    /// <summary>Registry of the exercise types – for derived additional endpoints (/check, /generate).</summary>
    protected ExerciseTypeRegistry Registry => registry;

    /// <summary>
    /// Evaluates answers at the catalog endpoint via the type's <see cref="IExerciseType.Check"/> (a single
    /// source of truth). Derived controllers whose type offers a direct check expose their
    /// thin <c>/check</c> action on top of it.
    /// </summary>
    protected async Task<ActionResult<CheckResult>> RunCheckAsync(int seriesId, int seriesUnitId, int exerciseId, CheckDto body, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        return registry.Require(TypeKey).Check(exercise.ConfigJson, body.Answers, body.Seed) is { } result
            ? result
            : this.ProblemWithCode(ApiErrors.ValidationError, "This exercise type does not support answer checking.");
    }

    /// <summary>
    /// Checks the store ids a config sets explicitly. A set id skips the store, so an unknown one would leave the entry
    /// unlinked and its <c>_self</c> link dangling (B-386, B-387): <c>≤ 0</c> is malformed input (<c>validation_error</c>), an id
    /// without a store entry an unknown reference (<c>invalid_reference</c>, B-329). <paramref name="owner"/> names the entry
    /// in the message, e.g. "A translation pair's".
    /// </summary>
    protected async Task<RequestProblem?> VocabularyIdsProblemAsync(IEnumerable<int?> ids, string owner, CancellationToken ct)
    {
        var set = ids.OfType<int>().ToList();
        if (set.Any(i => i <= 0))
            return RequestProblem.Invalid($"{owner} vocabularyId must be > 0 when set.");
        var distinct = set.Distinct().ToList();
        if (distinct.Count == 0) return null;
        var existing = await Db.Vocabularies.Where(v => distinct.Contains(v.Id)).Select(v => v.Id).ToListAsync(ct);
        var missing = distinct.Except(existing).ToList();
        return missing.Count == 0 ? null : RequestProblem.UnknownReference($"Unknown vocabulary item IDs: {string.Join(", ", missing)}");
    }

    /// <summary>
    /// Type-specific validation of the config on create/change. Default: none. Derived controllers
    /// override this to e.g. check store references (vocabulary keys); return value = the problem with its code (an
    /// unknown id or key is <c>invalid_reference</c>, anything else <c>validation_error</c>, B-329) or <c>null</c> if fine.
    /// </summary>
    protected virtual Task<RequestProblem?> ValidateConfigAsync(int seriesId, TConfig config, CancellationToken ct = default) =>
        Task.FromResult<RequestProblem?>(null);

    /// <summary>
    /// A size limit the replacement or creation would break (default: none). Unlike <see cref="ValidateConfigAsync"/> it
    /// sees the stored exercise - <c>null</c> on POST - because a limit on growth needs the size before the change:
    /// vocabulary exercises refuse to grow above ten words but let a longer existing one be saved unchanged (B-596).
    /// </summary>
    protected virtual Task<RequestProblem?> SizeProblemAsync(Exercise? existing, TConfig config, CancellationToken ct) =>
        Task.FromResult<RequestProblem?>(null);

    /// <summary>
    /// Normalizes the config before saving (default: unchanged). Derived controllers override this
    /// to establish server-side invariants – e.g. assigning exercise-wide unique IDs when the
    /// caller (like the create form) does not maintain them itself.
    /// </summary>
    protected virtual void NormalizeConfig(TConfig config) { }

    /// <summary>
    /// Asynchronous normalization before saving (default: nothing). Derived controllers override this
    /// when the invariant needs DB access – e.g. vocabulary exercises that create inline used words in the store
    /// and link them with their store ID. Runs after <see cref="NormalizeConfig"/> and may use <c>SaveChanges</c>, on create
    /// and on replace alike: an edited entry arrives without its id, and replace must link it just as create does (B-392).
    /// </summary>
    protected virtual Task NormalizeConfigAsync(int seriesId, TConfig config, CancellationToken ct = default) => Task.CompletedTask;

    /// <summary>
    /// Shapes the config for the response (default: as stored). Derived controllers override this
    /// to fill derived, non-persisted fields – e.g. the HATEOAS link <c>_self</c> per vocabulary entry from
    /// its ID. Purely computational (no DB access), since it is called per row of the list.
    /// </summary>
    protected virtual TConfig ConfigForResponse(Exercise exercise) => ConfigOf(exercise);

    /// <summary>
    /// Runs after saving on create/change (default: nothing). Derived controllers override this
    /// when they – beyond the pure ConfigJson – need to maintain dependent rows that need the just-assigned
    /// <see cref="Exercise.Id"/> (e.g. vocabulary exercises that materialize their items into their own table).
    /// <paramref name="isCreate"/> distinguishes POST (initial creation) from PUT (replacement).
    /// </summary>
    protected virtual Task AfterSaveAsync(Exercise exercise, TConfig config, bool isCreate, CancellationToken ct = default) => Task.CompletedTask;

    /// <summary>
    /// A conflict that forbids this replacement. Checked on PUT after validation and before anything is written, so a
    /// rejected PUT leaves the whole exercise untouched. Vocabulary exercises override it (their items live in a table).
    ///
    /// The default guards the inline types (B-328): <see cref="PositionItemProgress.ItemIndex"/> follows the position in
    /// the type's <c>ItemsOf</c> list, so a SHORTER list in an exercise a plan plays would move saved progress onto other
    /// entries. Changing an entry in place (a typo in a sentence) stays possible - the inline types have no store, the
    /// correction happens in the entry itself.
    /// Known limit: the check compares counts only. Without stable ids a list of the same or greater length is let
    /// through whatever happened inside it - a reorder, an insert in the middle, or a delete plus an append all still
    /// shift saved progress unnoticed. It catches the shrinking list, nothing more.
    /// </summary>
    protected virtual async Task<ObjectResult?> UpdateConflictAsync(Exercise exercise, TConfig config, CancellationToken ct)
    {
        if (registry.ByKey(TypeKey) is not { } type) return null;
        var before = type.ItemsOf(exercise.ConfigJson).Count;
        var after = type.ItemsOf(JsonSerializer.Serialize(config, JsonOptions)).Count;
        // Count-only by decision (B-328, decision 3): a non-shrinking list passes even if it was reordered or spliced.
        if (after >= before || !await ExerciseInPlanAsync(exercise.Id, ct)) return null;
        return this.ProblemWithCode(ApiErrors.ExerciseItemsLocked,
            // B-414: names the lock only - promising "appending is allowed" would cover inserts that shift progress too.
            "The exercise is used in a study plan; its list of entries cannot get shorter (it would shift saved progress).");
    }

    /// <summary>
    /// Is the exercise played in a study plan? Then <see cref="PositionItemProgress"/> anchors the Leitner progress per
    /// position on the (positional) item order - index-shifting mutations would bend stored progress onto the wrong entry.
    /// A prerequisite counts once a build path has played it (B-848): its progress is anchored the same way.
    /// </summary>
    protected async Task<bool> ExerciseInPlanAsync(int exerciseId, CancellationToken ct) =>
        await db.PlanPositions.AnyAsync(p => p.ExerciseId == exerciseId, ct)
        || await db.PositionItemProgress.AnyAsync(p => p.ExerciseId == exerciseId, ct);

    /// <summary>The 409 for an item mutation that would shift a played vocabulary exercise's item order.</summary>
    protected ObjectResult ShiftBlockedProblem() =>
        this.ProblemWithCode(ApiErrors.ExerciseItemsLocked,
            // B-414: "adding to the end" is part of this lock's own rule; taking the exercise out of its plans is not offered,
            // because a played position cannot be removed (position_has_data).
            "The exercise is used in a study plan; items cannot be removed or reordered (it would shift saved progress). Adding to the end is allowed.");

    /// <summary>DbContext for derived controllers with additional endpoints beyond pure CRUD.</summary>
    protected PuglingDbContext Db => db;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // No default for `ct` in the helpers: it would make the call site look correct while the client's
    // cancellation fizzles out - and neither CA2016 nor the signature guard sees an omitted optional
    // argument. Without a default the compiler forces you to pass it on.
    private Task<bool> SeriesUnitExists(int seriesId, int seriesUnitId, CancellationToken ct) =>
        db.SeriesUnits.AnyAsync(u => u.Id == seriesUnitId && u.SeriesId == seriesId, ct);

    /// <summary>
    /// The subject a series is allowed to carry exercises under (B-106 T-01): a series without a set
    /// <see cref="TextbookSeries.SubjectId"/> may not host any exercise - <c>null</c> reads as "series has
    /// no subject", not as "no restriction".
    /// </summary>
    private Task<int?> SeriesSubjectIdAsync(int seriesId, CancellationToken ct) =>
        db.TextbookSeries.Where(s => s.Id == seriesId).Select(s => (int?)s.SubjectId).FirstOrDefaultAsync(ct);

    /// <summary>Checks that a set category belongs to the exercise's subject (prevents foreign subjects).</summary>
    private Task<bool> CategoryValid(int? subjectId, int? categoryId, CancellationToken ct) =>
        categoryId is null
            ? Task.FromResult(true)
            : subjectId is null
                ? Task.FromResult(false)
                : db.ExerciseCategories.AnyAsync(c => c.Id == categoryId && c.SubjectId == subjectId, ct);

    /// <summary>
    /// The default pair of the exercise (B-552): "typed tests only" on a self-assessed effective default stage is never
    /// gradable. A new position takes the switch from it and, without a stage of its own, the stage too. Changing the default
    /// stage later is not checked against existing positions (B-552, decision 6) - their plan page shows them red. Judged by the same rule as the position
    /// (<see cref="RequireTypedTestValidation.UnreachableProblemText"/>), worded for the creator's two fields.
    /// </summary>
    private static string? DefaultPairProblem(IExerciseType? type, bool defaultRequireTypedTest, int? defaultStage) =>
        type is not null
            && RequireTypedTestValidation.UnreachableProblemText(type, defaultRequireTypedTest, defaultStage ?? type.DefaultStage, null) is not null
            ? "defaultRequireTypedTest cannot be combined with a self-assessed default stage: a test there is never graded, so a position inheriting both could never be met. Set a typed defaultStage or switch defaultRequireTypedTest off."
            : null;

    /// <summary>
    /// Validates the dressing tags (B-46) and returns the problem (<c>invalid_reference</c>), or <c>null</c> when there is none.
    /// An unknown id is rejected rather than skipped: a caller who mistypes one would otherwise be told
    /// <c>201</c> and believe the exercise carries a dressing it does not have - the same reason
    /// <c>unknown_field</c> exists at all.
    /// </summary>
    private async Task<RequestProblem?> InterestTagsProblemAsync(IReadOnlyList<int>? tagIds, CancellationToken ct)
    {
        if (tagIds is null || tagIds.Count == 0) return null;
        var wanted = tagIds.Distinct().ToList();
        var known = await db.InterestTags.Where(t => wanted.Contains(t.Id)).Select(t => t.Id).ToListAsync(ct);
        var unknown = wanted.Except(known).OrderBy(id => id).ToList();
        return unknown.Count == 0
            ? null
            : RequestProblem.UnknownReference($"Unknown interest tag id(s): {string.Join(", ", unknown)}.");
    }

    /// <summary>
    /// Sets the dressing tags as the <b>complete</b> set (B-46). Replacement, not merge: everything else in
    /// <c>Create</c>/<c>Update</c> treats the payload as a full representation, and a merge would leave no
    /// way at all to take a tag off again.
    ///
    /// The stale rows go through <c>RemoveRange</c> instead of just leaving the navigation. Orphan deletion
    /// would work (required FK, cascade), but only for a loaded, tracked collection - and <c>Create</c>
    /// builds an untracked entity. One rule that holds on both paths beats two that each hold on one.
    /// </summary>
    private void SetInterestLinks(Exercise exercise, IReadOnlyList<int>? tagIds)
    {
        var wanted = (tagIds ?? []).Distinct().ToHashSet();
        var stale = exercise.InterestLinks.Where(l => !wanted.Contains(l.InterestTagId)).ToList();
        db.ExerciseInterestLinks.RemoveRange(stale);
        foreach (var link in stale) exercise.InterestLinks.Remove(link);
        foreach (var tagId in wanted.Where(id => exercise.InterestLinks.All(l => l.InterestTagId != id)))
            exercise.InterestLinks.Add(new ExerciseInterestLink { InterestTagId = tagId });
    }

    /// <summary>
    /// Checks the <b>write permission</b> (change) on an exercise: the catalog is global (every creator may find
    /// any exercise and adopt it into their study plans), but only whoever holds an owner or write grant may
    /// change it. Requires the exercise's grants to be loaded (<see cref="FindAsync"/> loads them along).
    /// Returns a <see cref="ProblemDetails"/> with status <c>403</c> if the permission is missing, otherwise <c>null</c>.
    /// </summary>
    protected ObjectResult? EnsureCanWrite(Exercise exercise) =>
        ExercisePermissionService.CanWrite(exercise.Grants, User.AdultId(), User.IsAdmin())
            ? null
            : this.ProblemWithCode(ApiErrors.NotAuthor, "You need owner or write permission to modify this exercise.");

    /// <summary>
    /// Checks the <b>administration permission</b> (owner only): deleting, granting/revoking permissions, toggling visibility.
    /// Requires loaded grants (see <see cref="FindAsync"/>).
    /// </summary>
    protected ObjectResult? EnsureCanAdminister(Exercise exercise) =>
        ExercisePermissionService.CanAdminister(exercise.Grants, User.AdultId(), User.IsAdmin())
            ? null
            : this.ProblemWithCode(ApiErrors.NotOwner, "Only an owner can delete this exercise or manage its permissions.");

    /// <summary>Loads an exercise of this type incl. its grants (for permission checking/display); basis for derived additional endpoints.</summary>
    protected Task<Exercise?> FindAsync(int seriesId, int seriesUnitId, int exerciseId, CancellationToken ct) =>
        db.Exercises.Include(e => e.Category).Include(e => e.Grants).Include(e => e.InterestLinks).Include(e => e.GrammarTopicLinks)
            .FirstOrDefaultAsync(e => e.Id == exerciseId && e.SeriesUnitId == seriesUnitId
                && e.Type == TypeKey && e.SeriesUnit!.SeriesId == seriesId, ct);

    /// <summary>Deserializes the typed configuration of an exercise (never null; falls back to default).</summary>
    protected TConfig ConfigOf(Exercise exercise) =>
        JsonSerializer.Deserialize<TConfig>(exercise.ConfigJson, JsonOptions) ?? new TConfig();

    /// <summary>Trims a page reference; blank means none (B-588).</summary>
    private static string? NormalizeBookPages(string? bookPages) =>
        string.IsNullOrWhiteSpace(bookPages) ? null : bookPages.Trim();

    /// <summary>
    /// Rejects a page reference longer than <see cref="Exercise.BookPagesMaxLength"/> after trimming - the field
    /// names pages as printed, it is no place for a note. Both write paths call it, before the first assignment.
    /// </summary>
    private static string? BookPagesProblem(string? bookPages) =>
        NormalizeBookPages(bookPages) is { Length: > Exercise.BookPagesMaxLength }
            ? $"bookPages must be at most {Exercise.BookPagesMaxLength} characters."
            : null;

    /// <summary>Writes the typed configuration back into the exercise (JSON) – for derived additional endpoints.</summary>
    protected void SetConfig(Exercise exercise, TConfig config) =>
        exercise.ConfigJson = JsonSerializer.Serialize(config, JsonOptions);

    /// <summary>Projects an exercise; <paramref name="fid"/> is determined once per request (not per row). Expects loaded <see cref="Exercise.Grants"/>.</summary>
    protected ExerciseResponse<TConfig> Map(Exercise e, int? fid)
    {
        var isAdmin = User.IsAdmin();
        return new(e.Id, e.SeriesUnitId, e.Type.ToString(), e.Title, e.OrderIndex, e.RewardPoints, e.CreatedAt, ConfigForResponse(e), e.SuggestedBonus,
            e.GradeMin, e.GradeMax, e.SchoolTypes, e.Source, e.CategoryId, e.Category?.Name,
            e.AuthorAdultId, ExercisePermissionService.CanWrite(e.Grants, fid, isAdmin), ExercisePermissionService.CanAdminister(e.Grants, fid, isAdmin),
            e.ExecutePublic, e.Grants.Count, e.Description,
            e.DefaultUseLeitner, e.DefaultRequireTypedTest, e.DefaultStage, e.DefaultItemCount,
            // Ascending, so two exercises' dressings compare without sorting first. Expects the links
            // loaded - both read paths and both write paths do that.
            [.. e.InterestLinks.Select(l => l.InterestTagId).OrderBy(id => id)],
            [.. e.GrammarTopicLinks.Select(l => l.GrammarTopicId).OrderBy(id => id)],
            e.BookPages, e.BuildLevel, e.BuildTargetExerciseId);
    }

    /// <summary>
    /// Makes the build-path check and the write one step (B-860): two edits that are each valid (<c>X → T</c> and
    /// <c>T → Y</c>) would otherwise both pass the check and store a chain. On SQLite the EF transaction begins
    /// IMMEDIATE, so it takes the write lock up front; the second edit waits at the begin and then checks against the
    /// first one's saved state. Only a write that sets a target takes it - a chain or a cycle needs two such writes, and
    /// the lock puts them one after the other - plus every delete, which checks that nothing uses the exercise and no
    /// prerequisite points at it (B-1530, B-1602). <paramref name="lockFor"/> is the build target of a write or the exercise being deleted; <c>null</c>
    /// (a write without a target) needs no lock and returns <c>null</c>.
    /// </summary>
    private async Task<IDbContextTransaction?> BuildPathLockAsync(int? lockFor, CancellationToken ct) =>
        lockFor is null ? null : await db.Database.BeginTransactionAsync(ct);

    /// <summary>
    /// Validates the build path (B-700) and returns the problem, or <c>null</c>. <paramref name="selfId"/> is the
    /// exercise being replaced (<c>null</c> on create). The path is one level deep and stays inside one unit: a
    /// prerequisite of another unit would be the stuff of another lesson, and a chain over two levels has no place
    /// in the position that plays it. The write right on the prerequisite is the caller's check; the target only
    /// needs to be readable, which every exercise is.
    /// </summary>
    private async Task<RequestProblem?> BuildPathProblemAsync(
        int seriesUnitId, int? selfId, int? level, int? targetId, CancellationToken ct)
    {
        if (level is null && targetId is null) return null;
        if (level is null || targetId is null)
            return RequestProblem.Invalid("buildLevel and buildTargetExerciseId are set together or not at all.");
        if (level is < 1 or > Exercise.BuildLevelMaxPrerequisite)
            return RequestProblem.Invalid($"buildLevel of a prerequisite must be between 1 and {Exercise.BuildLevelMaxPrerequisite}; the target exercise is the top level.");
        if (targetId == selfId) return RequestProblem.Invalid("An exercise cannot be a prerequisite of itself.");
        var target = await db.Exercises.AsNoTracking().Where(e => e.Id == targetId)
            .Select(e => new { e.SeriesUnitId, e.BuildTargetExerciseId }).FirstOrDefaultAsync(ct);
        if (target is null) return RequestProblem.UnknownReference($"Unknown target exercise id: {targetId}.");
        if (target.SeriesUnitId != seriesUnitId)
            return RequestProblem.Invalid("A prerequisite must be in the same unit as its target exercise.");
        if (target.BuildTargetExerciseId is not null)
            return RequestProblem.Invalid("The target exercise is itself a prerequisite; a build path is one level deep.");
        if (selfId is not null && await db.Exercises.AnyAsync(e => e.BuildTargetExerciseId == selfId, ct))
            return RequestProblem.Invalid("This exercise has prerequisites of its own; a build path is one level deep.");
        return null;
    }

    /// <summary>
    /// Validates the grammar topics (B-155) and returns the problem, or <c>null</c>. Two rules: every id must
    /// exist (an unknown one is rejected, not skipped - the same reason as for the dressing), and every topic must
    /// belong to the series' subject - a French topic on an English exercise would be a silent hit in the filter.
    /// </summary>
    private async Task<RequestProblem?> GrammarTopicsProblemAsync(int seriesId, IReadOnlyList<int>? topicIds, CancellationToken ct)
    {
        if (topicIds is null || topicIds.Count == 0) return null;
        var wanted = topicIds.Distinct().ToList();
        var known = await db.GrammarTopics.Where(t => wanted.Contains(t.Id))
            .Select(t => new { t.Id, t.SubjectId }).ToListAsync(ct);
        var unknown = wanted.Except(known.Select(k => k.Id)).OrderBy(id => id).ToList();
        if (unknown.Count > 0) return RequestProblem.UnknownReference($"Unknown grammar topic id(s): {string.Join(", ", unknown)}.");

        var subjectId = await db.TextbookSeries.Where(s => s.Id == seriesId).Select(s => s.SubjectId).FirstOrDefaultAsync(ct);
        // Fail closed, but with the true reason: a series without a subject can carry no topic at all.
        if (subjectId is null) return RequestProblem.Invalid("This series has no subject; it cannot carry grammar topics.");
        var foreign = known.Where(k => k.SubjectId != subjectId).Select(k => k.Id).OrderBy(id => id).ToList();
        return foreign.Count == 0
            ? null
            : RequestProblem.Invalid($"Grammar topic(s) {string.Join(", ", foreign)} belong to another subject than this series.");
    }

    /// <summary>Sets the grammar topics as the complete set (B-155) - replacement, not merge, like the dressing.</summary>
    private void SetGrammarLinks(Exercise exercise, IReadOnlyList<int>? topicIds)
    {
        var wanted = (topicIds ?? []).Distinct().ToHashSet();
        var stale = exercise.GrammarTopicLinks.Where(l => !wanted.Contains(l.GrammarTopicId)).ToList();
        db.ExerciseGrammarTopics.RemoveRange(stale);
        foreach (var link in stale) exercise.GrammarTopicLinks.Remove(link);
        foreach (var topicId in wanted.Where(id => exercise.GrammarTopicLinks.All(l => l.GrammarTopicId != id)))
            exercise.GrammarTopicLinks.Add(new ExerciseGrammarTopic { GrammarTopicId = topicId });
    }

    /// <summary>List of the exercises of this type in the series unit.</summary>
    /// <param name="seriesId">Series the unit belongs to.</param>
    /// <param name="seriesUnitId">Series unit whose exercises are read.</param>
    /// <param name="isOwn">Optional permission filter on write permission (owner/write grant; admin counts as <c>true</c>).</param>
    /// <param name="isOwner">Optional permission filter on administration permission (owner grant; admin counts as <c>true</c>).</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ExerciseResponse<TConfig>>>> List(
        int seriesId, int seriesUnitId,
        [FromQuery] bool? isOwn = null,
        [FromQuery] bool? isOwner = null,
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        if (!await SeriesUnitExists(seriesId, seriesUnitId, ct)) return NotFound();
        var fid = User.AdultId();
        var isAdmin = User.IsAdmin();

        var query = db.Exercises
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Grants)
            .Include(e => e.InterestLinks).Include(e => e.GrammarTopicLinks)
            .Where(e => e.SeriesUnitId == seriesUnitId && e.Type == TypeKey);

        // isOwn/isOwner mirror the response fields and allow lists of "what may I change/manage".
        // An admin has both implicitly; so *true* filters return the normal list for an admin, *false* an empty one.
        if (isOwn is not null)
        {
            if (isOwn.Value)
            {
                if (!isAdmin)
                    query = query.Where(e => fid != null && e.Grants.Any(g => g.CreatorId == fid
                        && (g.Permission == GrantPermission.Owner || g.Permission == GrantPermission.Write)));
            }
            else
            {
                query = isAdmin
                    ? query.Where(_ => false)
                    : query.Where(e => fid == null || !e.Grants.Any(g => g.CreatorId == fid
                        && (g.Permission == GrantPermission.Owner || g.Permission == GrantPermission.Write)));
            }
        }

        if (isOwner is not null)
        {
            if (isOwner.Value)
            {
                if (!isAdmin)
                    query = query.Where(e => fid != null && e.Grants.Any(g => g.CreatorId == fid
                        && g.Permission == GrantPermission.Owner));
            }
            else
            {
                query = isAdmin
                    ? query.Where(_ => false)
                    : query.Where(e => fid == null || !e.Grants.Any(g => g.CreatorId == fid
                        && g.Permission == GrantPermission.Owner));
            }
        }

        var exercises = await query
            .OrderBy(e => e.OrderIndex).ThenBy(e => e.Id)
            .ToPagedListAsync(Response, skip, take, ct);
        return exercises.Select(e => Map(e, fid)).ToList();
    }

    /// <summary>A single exercise.</summary>
    [HttpGet("{exerciseId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExerciseResponse<TConfig>>> Get(int seriesId, int seriesUnitId, int exerciseId, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        return exercise is null ? NotFound() : Map(exercise, User.AdultId());
    }

    /// <summary>Creates an exercise of this type in the series unit.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExerciseResponse<TConfig>>> Create(int seriesId, int seriesUnitId, ExercisePayload<TConfig> body, CancellationToken ct = default)
    {
        if (!await SeriesUnitExists(seriesId, seriesUnitId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(body.Title)) return this.ProblemWithCode(ApiErrors.ValidationError, "Title is required.");
        // A series without a subject may not host any exercise (B-106 T-01) - checked before the category,
        // because a missing subject makes *any* category reference foreign, not just a wrong one.
        var subjectId = await SeriesSubjectIdAsync(seriesId, ct);
        if (subjectId is null)
            return this.ProblemWithCode(ApiErrors.SeriesWithoutSubject, "This textbook series has no subject assigned yet; set one before adding exercises.");
        if (!await CategoryValid(subjectId, body.CategoryId, ct)) return this.ProblemWithCode(ApiErrors.InvalidReference, "Unknown category for this subject.");
        var exerciseType = registry.ByKey(TypeKey);
        // The default stage reaches the child too: PositionPlayService.StageForDay falls back to it whenever the
        // position names no stage of its own - the normal case for most types (see StageValidation).
        if (StageValidation.ProblemText(exerciseType, body.DefaultStage) is { } createStageErr)
            return this.ProblemWithCode(ApiErrors.ValidationError, createStageErr);
        // Same failure class, one level up (B-108): PlanPositionsController already rejects an unfulfillable
        // requireTypedTest at the position, but only when a supervisor later assigns THIS default - the
        // creator who set it never saw the problem. Check it here too, at the place the default is set.
        if (RequireTypedTestValidation.ProblemText(exerciseType, body.DefaultRequireTypedTest) is { } createTypedErr)
            return this.ProblemWithCode(ApiErrors.ValidationError, createTypedErr);
        // B-552: the pair itself must be reachable - every position that leaves both open inherits it.
        if (DefaultPairProblem(exerciseType, body.DefaultRequireTypedTest, body.DefaultStage) is { } createPairErr)
            return this.ProblemWithCode(ApiErrors.TypedTestUnreachable, createPairErr);
        if (BookPagesProblem(body.BookPages) is { } createPagesErr)
            return this.ProblemWithCode(ApiErrors.ValidationError, createPagesErr);
        var config = body.Config ?? new TConfig();
        if (await InterestTagsProblemAsync(body.InterestTagIds, ct) is { } createTagErr)
            return this.ProblemWithCode(createTagErr.Error, createTagErr.Detail);
        if (await GrammarTopicsProblemAsync(seriesId, body.GrammarTopicIds, ct) is { } createTopicErr)
            return this.ProblemWithCode(createTopicErr.Error, createTopicErr.Detail);
        await using var createBuildLock = await BuildPathLockAsync(body.BuildTargetExerciseId, ct);
        if (await BuildPathProblemAsync(seriesUnitId, null, body.BuildLevel, body.BuildTargetExerciseId, ct) is { } createBuildErr)
            return this.ProblemWithCode(createBuildErr.Error, createBuildErr.Detail);
        if (await ValidateConfigAsync(seriesId, config, ct) is { } createErr) return this.ProblemWithCode(createErr.Error, createErr.Detail);
        if (await SizeProblemAsync(null, config, ct) is { } createSizeErr) return this.ProblemWithCode(createSizeErr.Error, createSizeErr.Detail);
        NormalizeConfig(config);
        await NormalizeConfigAsync(seriesId, config, ct);

        var exercise = new Exercise
        {
            SeriesUnitId = seriesUnitId,
            Type = TypeKey,
            Title = body.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim(),
            OrderIndex = body.OrderIndex,
            RewardPoints = body.RewardPoints,
            ConfigJson = JsonSerializer.Serialize(config, JsonOptions),
            SuggestedBonus = body.SuggestedBonus,
            GradeMin = body.GradeMin,
            GradeMax = body.GradeMax,
            SchoolTypes = body.SchoolTypes,
            Source = string.IsNullOrWhiteSpace(body.Source) ? null : body.Source.Trim(),
            BookPages = NormalizeBookPages(body.BookPages),
            BuildLevel = body.BuildLevel,
            BuildTargetExerciseId = body.BuildTargetExerciseId,
            CategoryId = body.CategoryId,
            DefaultUseLeitner = body.DefaultUseLeitner,
            DefaultRequireTypedTest = body.DefaultRequireTypedTest,
            DefaultStage = body.DefaultStage,
            DefaultItemCount = body.DefaultItemCount,
            ExecutePublic = body.ExecutePublic,
            // Author = the creating creator (attribution). The edit/delete right runs through the owner grant
            // created below (RWX model), so ownership can be transferred/shared later.
            AuthorAdultId = User.AdultId(),
        };
        // Before `Add`, so the links go in with the generated id in the same insert - no second round trip
        // and no window in which the exercise exists without its dressing.
        SetInterestLinks(exercise, body.InterestTagIds);
        SetGrammarLinks(exercise, body.GrammarTopicIds);
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync(ct);
        if (createBuildLock is not null) await createBuildLock.CommitAsync(ct);

        // The creator becomes the first owner (edit/delete/manage right). Without a fid (no creator profile)
        // the exercise stays ownerless like a system exercise - but then reachable only through [Authorize] anyway.
        if (User.AdultId() is int authorId)
        {
            var ownerGrant = new ExerciseGrant
            {
                ExerciseId = exercise.Id,
                CreatorId = authorId,
                Permission = GrantPermission.Owner,
                GrantedByAdultId = authorId,
            };
            db.ExerciseGrants.Add(ownerGrant);
            await db.SaveChangesAsync(ct);
            // No `exercise.Grants.Add(ownerGrant)`: EF's relationship fixup has already attached the grant to
            // the loaded navigation on save. Attaching it twice counted it twice - the POST response reported
            // `grantCount: 2` while GET and /grants correctly returned 1.
        }

        await AfterSaveAsync(exercise, config, isCreate: true, ct);

        // Reload the category for CategoryName in the response (cheap; only on create).
        if (exercise.CategoryId is not null)
            exercise.Category = await db.ExerciseCategories.FindAsync([exercise.CategoryId], ct);

        return CreatedAtAction(nameof(Get), new { seriesId, seriesUnitId, exerciseId = exercise.Id }, Map(exercise, User.AdultId()));
    }

    /// <summary>Replaces an exercise completely (incl. config).</summary>
    [HttpPut("{exerciseId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExerciseResponse<TConfig>>> Update(int seriesId, int seriesUnitId, int exerciseId, ExercisePayload<TConfig> body, CancellationToken ct = default)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanWrite(exercise) is { } forbidden) return forbidden;
        if (string.IsNullOrWhiteSpace(body.Title)) return this.ProblemWithCode(ApiErrors.ValidationError, "Title is required.");
        var subjectId = await SeriesSubjectIdAsync(seriesId, ct);
        if (!await CategoryValid(subjectId, body.CategoryId, ct)) return this.ProblemWithCode(ApiErrors.InvalidReference, "Unknown category for this subject.");
        // Execute visibility is an owner right (controlled sharing) - a write grantee must not toggle it.
        if (body.ExecutePublic != exercise.ExecutePublic && EnsureCanAdminister(exercise) is { } adminForbidden) return adminForbidden;
        // Same check as in Create, and before the first assignment - a rejected PUT must not half-write.
        var exerciseType = registry.ByKey(TypeKey);
        if (StageValidation.ProblemText(exerciseType, body.DefaultStage) is { } updateStageErr)
            return this.ProblemWithCode(ApiErrors.ValidationError, updateStageErr);
        if (RequireTypedTestValidation.ProblemText(exerciseType, body.DefaultRequireTypedTest) is { } updateTypedErr)
            return this.ProblemWithCode(ApiErrors.ValidationError, updateTypedErr);
        if (DefaultPairProblem(exerciseType, body.DefaultRequireTypedTest, body.DefaultStage) is { } updatePairErr)
            return this.ProblemWithCode(ApiErrors.TypedTestUnreachable, updatePairErr);
        if (BookPagesProblem(body.BookPages) is { } updatePagesErr)
            return this.ProblemWithCode(ApiErrors.ValidationError, updatePagesErr);
        var config = body.Config ?? new TConfig();
        if (await InterestTagsProblemAsync(body.InterestTagIds, ct) is { } updateTagErr)
            return this.ProblemWithCode(updateTagErr.Error, updateTagErr.Detail);
        if (await GrammarTopicsProblemAsync(seriesId, body.GrammarTopicIds, ct) is { } updateTopicErr)
            return this.ProblemWithCode(updateTopicErr.Error, updateTopicErr.Detail);
        await using var updateBuildLock = await BuildPathLockAsync(body.BuildTargetExerciseId, ct);
        if (await BuildPathProblemAsync(seriesUnitId, exerciseId, body.BuildLevel, body.BuildTargetExerciseId, ct) is { } updateBuildErr)
            return this.ProblemWithCode(updateBuildErr.Error, updateBuildErr.Detail);
        if (await ValidateConfigAsync(seriesId, config, ct) is { } updateErr) return this.ProblemWithCode(updateErr.Error, updateErr.Detail);
        if (await SizeProblemAsync(exercise, config, ct) is { } updateSizeErr) return this.ProblemWithCode(updateSizeErr.Error, updateSizeErr.Detail);
        NormalizeConfig(config);
        if (await UpdateConflictAsync(exercise, config, ct) is { } conflict) return conflict;
        // After the conflict check: this step may already write store entries, and a rejected PUT must not half-write.
        await NormalizeConfigAsync(seriesId, config, ct);

        exercise.ExecutePublic = body.ExecutePublic;
        exercise.Title = body.Title.Trim();
        exercise.Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim();
        exercise.OrderIndex = body.OrderIndex;
        exercise.RewardPoints = body.RewardPoints;
        exercise.ConfigJson = JsonSerializer.Serialize(config, JsonOptions);
        exercise.SuggestedBonus = body.SuggestedBonus;
        exercise.GradeMin = body.GradeMin;
        exercise.GradeMax = body.GradeMax;
        exercise.SchoolTypes = body.SchoolTypes;
        exercise.Source = string.IsNullOrWhiteSpace(body.Source) ? null : body.Source.Trim();
        exercise.BookPages = NormalizeBookPages(body.BookPages);
        exercise.BuildLevel = body.BuildLevel;
        exercise.BuildTargetExerciseId = body.BuildTargetExerciseId;
        exercise.CategoryId = body.CategoryId;
        exercise.DefaultUseLeitner = body.DefaultUseLeitner;
        exercise.DefaultRequireTypedTest = body.DefaultRequireTypedTest;
        exercise.DefaultStage = body.DefaultStage;
        exercise.DefaultItemCount = body.DefaultItemCount;
        SetInterestLinks(exercise, body.InterestTagIds);
        SetGrammarLinks(exercise, body.GrammarTopicIds);
        await db.SaveChangesAsync(ct);
        if (updateBuildLock is not null) await updateBuildLock.CommitAsync(ct);
        await AfterSaveAsync(exercise, config, isCreate: false, ct);

        // Refresh the navigation after a possibly changed CategoryId so that CategoryName is right.
        exercise.Category = exercise.CategoryId is null
            ? null
            : await db.ExerciseCategories.FindAsync([exercise.CategoryId], ct);

        return Map(exercise, User.AdultId());
    }

    /// <summary>Deletes an exercise. Not possible while it is embedded in a study plan, a class test or an objective milestone.</summary>
    [HttpDelete("{exerciseId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int seriesId, int seriesUnitId, int exerciseId, CancellationToken ct)
    {
        var exercise = await FindAsync(seriesId, seriesUnitId, exerciseId, ct);
        if (exercise is null) return NotFound();
        if (EnsureCanAdminister(exercise) is { } forbidden) return forbidden;
        // Both checks and the delete run under one write lock (B-1530, B-1602): a position or a prerequisite stored between
        // a check and the delete would leave it to the foreign key - a 500 instead of the 409s below. Adding a position
        // takes the same lock (PlanPositionsController.Create), so it either lands before the count or finds the exercise gone.
        await using var deleteLock = await BuildPathLockAsync(exerciseId, ct);
        /*
         * Protect exercises in use: the FK PlanPosition→Exercise is Restrict (a 500 instead of a clear error
         * otherwise). The count comes from the same source as the usage display, and the message names the uses
         * the caller **cannot see** - a display saying "nowhere" next to a 409 here left the author no way to
         * resolve the contradiction (remark 14).
         */
        var usage = await ExerciseUsageQueries.CountBlockingAsync(db, exerciseId, User.AdultId(), ct);
        if (usage.Any)
            return this.ProblemWithCode(ApiErrors.ExerciseInUse, ExerciseUsageQueries.Explain(usage));
        // A target with prerequisites stays (B-700): deleting it would cut a learning path that may belong to other
        // authors. The detail names the lock only; the way out depends on who owns each prerequisite.
        var prerequisiteIds = await db.Exercises.Where(e => e.BuildTargetExerciseId == exerciseId)
            .OrderBy(e => e.Id).Select(e => e.Id).ToListAsync(ct);
        if (prerequisiteIds.Count > 0)
            return this.ProblemWithCode(ApiErrors.ExerciseIsBuildTarget,
                $"This exercise is the build target of prerequisite exercise(s) {string.Join(", ", prerequisiteIds)}.");
        db.Exercises.Remove(exercise);
        await db.SaveChangesAsync(ct);
        if (deleteLock is not null) await deleteLock.CommitAsync(ct);
        return NoContent();
    }
}
