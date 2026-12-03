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
/// Cross-subject exercise search over structured metadata – the pre-filtering as a basis
/// for the (future) automatic study plan generation. Example: subject English, 9th grade,
/// upper secondary school (Gymnasium), category "grammar" → matching exercise candidates.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/exercises")]
[Tags("Creator – Exercise Catalog")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public class ExerciseCatalogController(PuglingDbContext db, ExerciseTypeRegistry registry,
    ILogger<ExerciseCatalogController> logger) : ControllerBase
{
    /// <summary>
    /// Searches exercises over the metadata. All parameters are optional and are AND-combined.
    /// Nullable bounds/school type "None" mean "always matches" and are not excluded.
    /// </summary>
    /// <param name="subjectId">Subject (reached transitively through the series of the exercise's unit).</param>
    /// <param name="seriesUnitId">Series unit (usually implies a subject).</param>
    /// <param name="seriesId">Textbook series - all its units (B-513: a series chosen without a unit filtered nothing).</param>
    /// <param name="grade">Grade level of the child; matches if it lies within [GradeMin, GradeMax].</param>
    /// <param name="schoolType">School type; matches if the exercise includes it or applies to all.</param>
    /// <param name="categoryId">Subject-dependent category.</param>
    /// <param name="type">Exercise type.</param>
    /// <param name="search">Free text in title or description (substring).</param>
    /// <param name="source">Free text in the source reference, e.g. "Green Line 1, Unit 1" (substring).
    /// Its own parameter rather than part of <paramref name="search"/>: the source names a textbook
    /// passage, and folding it into the title search would make "Unit 1" match every exercise whose
    /// title happens to mention a unit (B-18).</param>
    /// <param name="mineOnly">Only own exercises of the requesting adult (management rather than discovery).</param>
    /// <param name="grammarTopicId">Only exercises that practice this grammar topic (B-155) - the eighth facet,
    /// and the one that reaches across series and grades.</param>
    /// <param name="sort">Sort column: <c>title</c>, <c>type</c>, <c>grade</c>, <c>source</c>, <c>created</c>,
    /// <c>rating</c> (average stars; unrated exercises last in both directions).
    /// Short form <c>-title</c> = descending. Without a value: subject → series unit → order.</param>
    /// <param name="dir"><c>asc</c> (default) or <c>desc</c>; takes precedence over a <c>-</c> prefix in <paramref name="sort"/>.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    public async Task<IEnumerable<ExerciseSummary>> Search(
        [FromQuery] int? subjectId, [FromQuery] int? seriesUnitId, [FromQuery] int? grade, [FromQuery] SchoolTypes? schoolType,
        [FromQuery] int? categoryId, [FromQuery] string? type, [FromQuery] string? search,
        [FromQuery] string? source, [FromQuery] bool? mineOnly, [FromQuery] int? grammarTopicId, [FromQuery] int? seriesId,
        [FromQuery] string? sort = null, [FromQuery] string? dir = null,
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake, CancellationToken ct = default)
    {
        var fid = User.AdultId();
        var isAdmin = User.IsAdmin();
        var query = db.Exercises.AsNoTracking().AsQueryable();

        // "Mine only": exercises the creator may change (owner or write grant) - management, not discovery.
        // Without a known fid deliberately an empty set (fail closed) instead of all authorless system exercises.
        if (mineOnly == true)
            query = query.Where(e => fid != null && e.Grants.Any(g => g.CreatorId == fid
                && (g.Permission == GrantPermission.Owner || g.Permission == GrantPermission.Write)));

        if (subjectId is int sid)
            query = query.Where(e => e.SeriesUnit!.Series!.SubjectId == sid);

        if (seriesUnitId is int uid)
            query = query.Where(e => e.SeriesUnitId == uid);

        if (seriesId is int serid)
            query = query.Where(e => e.SeriesUnit!.SeriesId == serid);

        if (grade is int g)
            query = query.Where(e => (e.GradeMin == null || e.GradeMin <= g)
                && (e.GradeMax == null || e.GradeMax >= g));

        // School type filter: exercises without a value (None) apply to all; otherwise the bit must be set.
        if (schoolType is SchoolTypes st && st != SchoolTypes.None)
            query = query.Where(e => e.SchoolTypes == SchoolTypes.None || (e.SchoolTypes & st) != 0);

        if (categoryId is int cid)
            query = query.Where(e => e.CategoryId == cid);

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(e => e.Type == type);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // LIKE, not Contains: EF maps Contains to SQLite's byte-exact instr() - see SearchPattern (B-135).
            var pattern = SearchPattern.Contains(search.Trim());
            query = query.Where(e => EF.Functions.Like(e.Title, pattern, SearchPattern.Escape)
                || (e.Description != null && EF.Functions.Like(e.Description, pattern, SearchPattern.Escape)));
        }

        if (!string.IsNullOrWhiteSpace(source))
        {
            // Same LIKE reasoning as above (B-135): `Contains` would map to SQLite's byte-exact instr(),
            // so "green line" would not find "Green Line 1".
            var pattern = SearchPattern.Contains(source.Trim());
            query = query.Where(e => e.Source != null
                && EF.Functions.Like(e.Source, pattern, SearchPattern.Escape));
        }

        // Single-valued like the seven facets before it (B-155, decision 8): "present perfect OR simple past"
        // is two searches.
        if (grammarTopicId is int gt)
            query = query.Where(e => e.GrammarTopicLinks.Any(l => l.GrammarTopicId == gt));

        return await ApplySort(query, SortingExtensions.ParseSort(sort, dir))
            .Select(e => new ExerciseSummary(e.Id, e.SeriesUnit!.SeriesId, e.SeriesUnitId, e.SeriesUnit!.Series!.SubjectId, e.Type, e.Title,
                e.GradeMin, e.GradeMax, e.SchoolTypes, e.Source, e.CategoryId, e.Category!.Name,
                e.AuthorAdultId, e.Author!.Name,
                // IsOwn = may change (owner/write grant); IsOwner = may manage (owner grant). An admin sees both as true.
                isAdmin || (fid != null && e.Grants.Any(g => g.CreatorId == fid
                    && (g.Permission == GrantPermission.Owner || g.Permission == GrantPermission.Write))),
                isAdmin || (fid != null && e.Grants.Any(g => g.CreatorId == fid && g.Permission == GrantPermission.Owner)),
                e.ExecutePublic, e.Description,
                e.DefaultUseLeitner, e.DefaultRequireTypedTest,
                // The position form prefills its item count from this (PlanPositions.tsx); while it was
                // missing from the summary, that prefill silently stayed empty.
                e.DefaultItemCount,
                // Same story one field over (B-45): the points recommendation was written by creators and read
                // by nobody. The position form now prefills its target reward from it.
                e.RewardPoints,
                // What a position would ACTUALLY inherit (B-192) - the same call the create path makes,
                // so the rule exists exactly once. EF evaluates it on the client because it sits in the
                // FINAL projection; the DTO is built in memory anyway, so that costs nothing. The
                // consequence to know: `SuggestedGoalPoints` is therefore not sortable or filterable in
                // SQL. Nothing needs that today, and an earlier draft that spelled the ternary out for
                // SQL bought exactly that ability at the price of writing the rule twice.
                GoalPointsPolicy.Effective(e.RewardPoints),
                // B-12: the other creators' verdict. AVG over no rows is NULL in SQL - exactly "not rated yet".
                e.Ratings.Average(r => (double?)r.Stars), e.Ratings.Count,
                // B-424: the size of the exercise. Evaluated in memory like GoalPointsPolicy above - SQL delivers the raw
                // config and the item-row count as a correlated subquery in the same statement, no query per row.
                ItemCountOf(registry, logger, e.Id, e.Type, e.ConfigJson, db.ExerciseItems.Count(i => i.ExerciseId == e.Id)),
                // B-140: the execute rule of ExercisePermissionService.CanExecuteAsync, written for SQL - a call would
                // load the grants per row. ExerciseSharingTests compares both on every constellation.
                e.ExecutePublic || isAdmin || (fid != null && e.Grants.Any(g => g.CreatorId == fid)),
                // B-700: the build path, so a unit listing shows which exercises are prerequisites of which.
                e.BuildLevel, e.BuildTargetExerciseId,
                // B-1453: words, not cards - the unit of the lower bound on assigning, which ItemCount does not share.
                // The same count as above runs as a second subquery: EF does not share one between two client calls, an
                // intermediate Select included (it is inlined). Both are index-only counts on (ExerciseId, OrderIndex).
                WordCountOf(registry, e.Type, db.ExerciseItems.Count(i => i.ExerciseId == e.Id))))
            .ToPagedListAsync(Response, skip, take, ct);
    }

    // Static on purpose: EF refuses an instance method in a client projection (it would capture the controller).
    // An unknown type key has no atoms to count - null, like a type without a noun. Not only JsonException: a config that
    // parses but holds a null element ("questions":[null]) throws from the projection, and legacy rows were never
    // validated. One such row costs its own count, not the whole search - and is logged, or a type whose ItemsOf always
    // throws would look like an essay on every row and nobody would learn of it (B-448).
    private static int? ItemCountOf(ExerciseTypeRegistry types, ILogger logger, int exerciseId, string typeKey,
        string configJson, int itemTableRows)
    {
        try
        {
            return types.ByKey(typeKey)?.ItemCount(configJson, itemTableRows);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Umfang der Übung {ExerciseId} ({Type}) nicht lesbar – die Zeile zeigt keinen.", exerciseId, typeKey);
            return null;
        }
    }

    // Static for the same reason as ItemCountOf. Non-null exactly where a lower bound on assigning exists.
    private static int? WordCountOf(ExerciseTypeRegistry types, string typeKey, int itemTableRows) =>
        ExerciseTypeRegistry.MinWordsToAssign(types.ByKey(typeKey)) is null ? null : itemTableRows;

    /// <summary>
    /// Applies the sorting allowed via whitelist; every variant ends with <c>Id</c> as a tiebreaker,
    /// so the paging window stays deterministic. Unknown/empty keys → business default
    /// (subject → series unit → order).
    /// </summary>
    private static IOrderedQueryable<Exercise> ApplySort(IQueryable<Exercise> q, (string? Key, bool Desc) sort) =>
        (sort.Key?.ToLowerInvariant(), sort.Desc) switch
        {
            ("title", false) => q.OrderBy(e => e.Title).ThenBy(e => e.Id),
            ("title", true) => q.OrderByDescending(e => e.Title).ThenBy(e => e.Id),
            ("type", false) => q.OrderBy(e => e.Type).ThenBy(e => e.Id),
            ("type", true) => q.OrderByDescending(e => e.Type).ThenBy(e => e.Id),
            ("grade", false) => q.OrderBy(e => e.GradeMin).ThenBy(e => e.Id),
            ("grade", true) => q.OrderByDescending(e => e.GradeMin).ThenBy(e => e.Id),
            ("source", false) => q.OrderBy(e => e.Source).ThenBy(e => e.Id),
            ("source", true) => q.OrderByDescending(e => e.Source).ThenBy(e => e.Id),
            ("created", false) => q.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id),
            ("created", true) => q.OrderByDescending(e => e.CreatedAt).ThenBy(e => e.Id),
            // B-12: unrated exercises have no average and go to the END in BOTH directions: "-rating" is how a
            // supervisor looks for the best exercises, and a mirrored order would put everything unrated in
            // front of them. Made explicit through the leading key instead of left to how the provider orders NULL.
            ("rating", false) => q.OrderBy(e => e.Ratings.Any() ? 0 : 1)
                .ThenBy(e => e.Ratings.Average(r => (double?)r.Stars)).ThenBy(e => e.Id),
            ("rating", true) => q.OrderBy(e => e.Ratings.Any() ? 0 : 1)
                .ThenByDescending(e => e.Ratings.Average(r => (double?)r.Stars)).ThenBy(e => e.Id),
            // The domain default order (no per-column clickable sort key): ascending on purpose - reversing the
            // catalog tree (subject → series unit → order) would make no sense.
            _ => q.OrderBy(e => e.SeriesUnit!.Series!.SubjectId).ThenBy(e => e.SeriesUnitId).ThenBy(e => e.OrderIndex).ThenBy(e => e.Id),
        };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);


    /// <summary>A single exercise across all types by id (with config + metadata).</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExerciseDetail>> Get(int id, CancellationToken ct = default)
    {
        var e = await db.Exercises.AsNoTracking()
            .Include(x => x.SeriesUnit!).ThenInclude(u => u.Series!).ThenInclude(s => s.Subject)
            .Include(x => x.Category)
            .Include(x => x.Author)
            .Include(x => x.Grants)
            .Include(x => x.InterestLinks)
            .Include(x => x.GrammarTopicLinks)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return NotFound();

        var fid = User.AdultId();
        var isAdmin = User.IsAdmin();
        var rating = await db.ExerciseRatings.Where(r => r.ExerciseId == id)
            .GroupBy(r => r.ExerciseId)
            .Select(g => new { Average = (double?)g.Average(r => r.Stars), Count = g.Count() })
            .FirstOrDefaultAsync(ct) ?? new { Average = (double?)null, Count = 0 };
        return new ExerciseDetail(e.Id, e.SeriesUnit!.SeriesId, e.SeriesUnitId, e.SeriesUnit?.Label ?? "", e.SeriesUnit?.Series?.SubjectId,
            e.SeriesUnit?.Series?.Subject?.Name ?? "", e.Type.ToString(), e.Title, e.OrderIndex, e.RewardPoints,
            e.GradeMin, e.GradeMax, e.SchoolTypes, e.Source, e.CategoryId, e.Category?.Name,
            e.SuggestedBonus, e.DefaultStage, e.DefaultItemCount,
            e.AuthorAdultId, e.Author?.Name,
            ExercisePermissionService.CanWrite(e.Grants, fid, isAdmin), ExercisePermissionService.CanAdminister(e.Grants, fid, isAdmin),
            e.ExecutePublic, e.Grants.Count,
            JsonSerializer.Deserialize<JsonElement>(string.IsNullOrWhiteSpace(e.ConfigJson) ? "{}" : e.ConfigJson, JsonOptions),
            e.Description, e.DefaultUseLeitner, e.DefaultRequireTypedTest,
            // Ascending, same as the typed response - two dressings must compare the same way whichever
            // of the two views they were read through.
            [.. e.InterestLinks.Select(l => l.InterestTagId).OrderBy(x => x)],
            rating.Average, rating.Count,
            [.. e.GrammarTopicLinks.Select(l => l.GrammarTopicId).OrderBy(x => x)],
            // B-20: the execute rule of the search projection above, on the loaded grants.
            e.ExecutePublic || isAdmin || (fid != null && e.Grants.Any(g => g.CreatorId == fid)),
            e.BookPages, e.BuildLevel, e.BuildTargetExerciseId);
    }

    /// <summary>
    /// Publishes an exercise or <b>withdraws it</b> – the counter-move to publishing, and the
    /// only way to take material out of circulation: deleting refuses a used exercise (the FK
    /// <c>PlanPosition→Exercise</c> is <c>Restrict</c>), and rightly so – ongoing mandatory goals
    /// must not break out from under the child.
    ///
    /// Deliberately its <b>own</b> endpoint instead of the typed full <c>PUT</c>: this flag has nothing to do
    /// with the exercise type, and replacing the whole exercise including <c>ConfigJson</c> for a single toggle
    /// is the short path to silent content loss.
    ///
    /// Only the <b>owner</b> may toggle it (as with granting permissions) – a write grantee may
    /// maintain content but not decide on its distribution.
    /// </summary>
    [HttpPatch("{id:int}/sharing")]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExerciseSharingResponse>> SetSharing(int id, SetExerciseSharingDto dto, CancellationToken ct)
    {
        var e = await db.Exercises.Include(x => x.Grants).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return NotFound();
        if (!ExercisePermissionService.CanAdminister(e.Grants, User.AdultId(), User.IsAdmin()))
            return this.ProblemWithCode(ApiErrors.NotOwner, "Only an owner can share or withdraw this exercise.");

        e.ExecutePublic = dto.ExecutePublic;
        await db.SaveChangesAsync(ct);
        return new ExerciseSharingResponse(e.Id, e.ExecutePublic, e.Grants.Count);
    }

    /// <summary>
    /// Which study plans, class tests and objective milestones (of which own children) an exercise is embedded in.
    /// Study plans via the position model (<see cref="PlanPosition"/>); class tests either directly
    /// assigned OR via a shared tag; milestones only when they point at the exercise itself (B-409).
    ///
    /// In addition <see cref="UsageResponse.OtherLearnersCount"/>: the <b>number of children</b> of other
    /// supervisors who use the exercise. Without it, this response claimed "nowhere" while deletion
    /// failed with <c>409</c> – the same count now feeds both places (remark 14). For a creator without
    /// own children (teacher, AI creator app) it is the <i>only</i> meaningful information here.
    /// </summary>
    [HttpGet("{id:int}/usage")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsageResponse>> Usage(int id, CancellationToken ct)
    {
        if (!await db.Exercises.AnyAsync(e => e.Id == id, ct)) return NotFound();
        var fid = User.AdultId();

        var plans = (await db.PlanPositions.AsNoTracking()
                // The same positions the delete counts (B-848: a played prerequisite included), or the 409 would be a mystery.
                .Where(ExerciseUsageQueries.UsedBy(id))
                .Where(p => p.StudyPlan!.Child!.SupervisorLinks.Any(l => l.SupervisorId == fid))
                .Select(p => new PlanUsage(p.StudyPlanId, p.StudyPlan!.Title, p.StudyPlan.ChildId, p.StudyPlan.Child!.Name))
                .ToListAsync(ct))
            .DistinctBy(u => u.PlanId).ToList();

        // A class test counts as a user if the exercise is assigned directly or carries a tag assigned to it.
        var directTestIds = db.KlassenarbeitExercises.Where(x => x.ExerciseId == id).Select(x => x.KlassenarbeitId);
        var tagTestIds = db.KlassenarbeitTags
            .Where(kt => db.ExerciseTags.Any(et => et.ExerciseId == id && et.TagId == kt.TagId))
            .Select(kt => kt.KlassenarbeitId);
        var testIds = directTestIds.Union(tagTestIds);
        var classTests = await db.Klassenarbeiten.AsNoTracking()
            .Where(k => testIds.Contains(k.Id) && k.Child!.SupervisorLinks.Any(l => l.SupervisorId == fid))
            .Select(k => new ClassTestUsage(k.Id, k.Title, k.ChildId, k.Child!.Name))
            .ToListAsync(ct);

        // Same predicate as the goal count of CountBlockingAsync: a milestone on the exercise itself, for a child the
        // caller supervises. Unit milestones never block deleting an exercise, so they are not usages of it.
        var goals = await db.KeyResults.AsNoTracking()
            .Where(k => k.ExerciseId == id && k.Objective!.Child!.SupervisorLinks.Any(l => l.SupervisorId == fid))
            .Select(k => new GoalUsage(k.ObjectiveId, k.Objective!.Title, k.Title, k.Objective.ChildId, k.Objective.Child!.Name))
            .ToListAsync(ct);

        // The same count that deleting uses - one source, so the two answers cannot drift apart again. What we
        // hand out is the number of **children**, not of places: that is the answer to "is my material being
        // used", and places would be a meaningless number for a creator without children of their own.
        var blocking = await ExerciseUsageQueries.CountBlockingAsync(db, id, fid, ct);
        return new UsageResponse(plans, classTests, goals, blocking.HiddenLearners);
    }
}
