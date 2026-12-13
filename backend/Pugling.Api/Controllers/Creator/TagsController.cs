using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

/// <summary>
/// Tags per child for marking catalog exercises. Both adult AND student may tag
/// (e.g. "relevant for the next class test"); ownership runs through the child.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/tags")]
[Tags("Creator – Tags")]
[Produces("application/json")]
[Authorize]
public class TagsController(PuglingDbContext db, AuthAccess access, LearningDay learningDay) : ControllerBase
{
    // Attribution of "who tagged": student → child, every adult (creator and/or supervisor) → supervisor.
    // Do not check IsSupervisor alone - a pure creator (teacher accounts) is an adult as well.
    private TaggedBy CurrentRole() => User.IsStudent() ? TaggedBy.Sohn : TaggedBy.Vater;

    private static TagResponse Map(Tag t) =>
        new(t.Id, t.ChildId, t.Name, t.Color, t.CreatedBy, t.ExerciseTags.Count, t.VocabularyTags.Count, t.CreatedAt);

    /// <summary>
    /// Projects tags directly into the response. The two counters are computed as <c>COUNT</c> in the
    /// database – the list endpoints previously loaded *all* link rows via two <c>Include</c>s,
    /// only to count them in memory (and got them back tracked on top of that).
    /// </summary>
    private static IQueryable<TagResponse> Project(IQueryable<Tag> q) =>
        q.Select(t => new TagResponse(t.Id, t.ChildId, t.Name, t.Color, t.CreatedBy,
            t.ExerciseTags.Count, t.VocabularyTags.Count, t.CreatedAt));

    /// <summary>Loads a tag along with its links (exercises + vocabulary), provided the user may access the associated child.</summary>
    private async Task<Tag?> FindOwnedAsync(int tagId, CancellationToken ct)
    {
        var tag = await db.Tags.Include(t => t.ExerciseTags).Include(t => t.VocabularyTags)
            .FirstOrDefaultAsync(t => t.Id == tagId, ct);
        if (tag is null) return null;
        return await access.OwnsChildAsync(User, tag.ChildId, ct) ? tag : null;
    }

    /// <summary>
    /// The one lock for every way a student shrinks the exercises of a tag (B-940): while a planned class test is linked
    /// to the tag, its exercises are the test's material and the preparation duty reads them live. Returns the error
    /// result, or null when the change may proceed. Adults are never locked - the supervisor re-plans on purpose.
    /// A planned test whose day has passed no longer locks: nothing is prepared for it any more, and a test nobody
    /// marked as written would otherwise hold the child's tag for good.
    /// </summary>
    private async Task<ObjectResult?> ClassTestLockAsync(Tag tag, CancellationToken ct)
    {
        if (!User.IsStudent()) return null;
        var today = learningDay.Today;
        var test = await db.KlassenarbeitTags.AsNoTracking()
            .Where(kt => kt.TagId == tag.Id && kt.Klassenarbeit!.Status == KlassenarbeitStatus.Planned
                && kt.Klassenarbeit.ScheduledDate >= today)
            .OrderBy(kt => kt.Klassenarbeit!.ScheduledDate)
            .Select(kt => new { kt.Klassenarbeit!.Title, kt.Klassenarbeit.ScheduledDate })
            .FirstOrDefaultAsync(ct);
        // The ways out named are the only ones that lift the lock: the child cannot unlink the tag from the test itself.
        return test is null ? null : this.ProblemWithCode(ApiErrors.TagLockedByClassTest,
            $"The tag belongs to the class test '{test.Title}' on {test.ScheduledDate.ToString("O", CultureInfo.InvariantCulture)}. "
            + "It stays as it is until the test day has passed, the test is written or cancelled, or a supervisor removes the tag from the test.");
    }

    /// <summary>All tags of a child (student: own only, adult: own children only).</summary>
    /// <param name="childId">Child whose tags are listed.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Optional page size (0..500). Without it the whole list is returned; the total count is always in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<TagResponse>>> List(
        [FromQuery] int childId, [FromQuery] int skip = 0, [FromQuery] int? take = null, CancellationToken ct = default)
    {
        if (!await access.OwnsChildAsync(User, childId, ct)) return Forbid();
        return await Project(db.Tags.Where(t => t.ChildId == childId).OrderBy(t => t.Name).ThenBy(t => t.Id))
            .ToOptionallyPagedListAsync(Response, skip, take, ct);
    }

    /// <summary>Creates a tag for a child (name unique per child).</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TagResponse>> Create(CreateTagDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return this.ProblemWithCode(ApiErrors.ValidationError, "Name is required.");
        if (!await access.OwnsChildAsync(User, dto.ChildId, ct)) return Forbid();

        var name = dto.Name.Trim();
        if (await db.Tags.AnyAsync(t => t.ChildId == dto.ChildId && t.Name == name, ct))
            return this.ProblemWithCode(ApiErrors.DuplicateTagName, "A tag with this name already exists for this child.");

        var tag = new Tag
        {
            ChildId = dto.ChildId,
            Name = name,
            Color = dto.Color?.Trim(),
            CreatedBy = CurrentRole(),
        };
        db.Tags.Add(tag);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetExercises), new { tagId = tag.Id }, Map(tag));
    }

    /// <summary>Renames a tag or changes its color.</summary>
    [HttpPatch("{tagId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TagResponse>> Update(int tagId, UpdateTagDto dto, CancellationToken ct = default)
    {
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();

        if (dto.Name is not null)
        {
            var name = dto.Name.Trim();
            if (name.Length == 0) return this.ProblemWithCode(ApiErrors.ValidationError, "Name must not be empty.");
            if (name != tag.Name && await db.Tags.AnyAsync(t => t.ChildId == tag.ChildId && t.Name == name, ct))
                return this.ProblemWithCode(ApiErrors.DuplicateTagName, "A tag with this name already exists for this child.");
            tag.Name = name;
        }
        if (dto.Color is not null) tag.Color = dto.Color.Trim() is { Length: > 0 } c ? c : null;

        await db.SaveChangesAsync(ct);
        return Map(tag);
    }

    /// <summary>Deletes a tag (automatically removes all markings and class test links).</summary>
    [HttpDelete("{tagId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int tagId, CancellationToken ct = default)
    {
        // The class-test lock is read under the write lock a link to a class test takes (B-1782): checked before it, a link
        // committing in between would be answered 200 and then vanish with the tag.
        await using var writeLock = await db.Database.BeginTransactionAsync(ct);
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();
        if (await ClassTestLockAsync(tag, ct) is { } locked) return locked;
        db.Tags.Remove(tag);
        await db.SaveChangesAsync(ct);
        await writeLock.CommitAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Which of the given exercises are assigned to this child – as a plan position or as a *directly*
    /// assigned exercise of one of its class tests.
    ///
    /// The tag-linked exercises of a class test are deliberately left out, although
    /// <c>LoadRelevantExercisesAsync</c> counts them as relevant: taking them would make the check
    /// circular, because marking would be what makes an exercise assigned.
    /// </summary>
    private async Task<HashSet<int>> AssignedExerciseIdsAsync(int childId, List<int> ids, CancellationToken ct)
    {
        var fromPlans = await db.PlanPositions
            .Where(p => p.StudyPlan!.ChildId == childId && ids.Contains(p.ExerciseId))
            .Select(p => p.ExerciseId).ToListAsync(ct);
        var fromClassTests = await db.KlassenarbeitExercises
            .Where(x => x.Klassenarbeit!.ChildId == childId && ids.Contains(x.ExerciseId))
            .Select(x => x.ExerciseId).ToListAsync(ct);
        return fromPlans.Concat(fromClassTests).ToHashSet();
    }

    /// <summary>Marks one or more catalog exercises with this tag (already marked ones are skipped).</summary>
    [HttpPost("{tagId:int}/exercises")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TagResponse>> TagExercises(int tagId, TagExercisesDto dto, CancellationToken ct = default)
    {
        // The tag and the exercises are checked under the write lock their deletes take (B-1733): checked before it, a
        // delete in between makes the marking meet the foreign key - a 500.
        await using var writeLock = await db.Database.BeginTransactionAsync(ct);
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();
        if (dto.ExerciseIds is not { Count: > 0 }) return this.ProblemWithCode(ApiErrors.ValidationError, "At least one exercise is required.");

        // Only what is actually new is checked. An already marked exercise must not fail the request: after
        // E3 a tag of the child may legitimately contain foreign material that its SUPERVISOR put there, and
        // a selection form resends the whole set - the child would then get a 403 for a no-op.
        var already = tag.ExerciseTags.Select(x => x.ExerciseId).ToHashSet();
        var fresh = dto.ExerciseIds.Distinct().Where(id => !already.Contains(id)).ToList();
        if (fresh.Count == 0) return Map(tag);

        // A student may only mark what it has been assigned. Exercise ids are consecutive numbers, so an
        // existence check alone let the child reach every exercise of the catalog - and the tag list then
        // named title, chapter and subject of material it must not even know about. Adults keep the full
        // reach: a supervisor marks foreign material on purpose when planning a class test.
        //
        // Deliberately BEFORE the existence check: the other order answers 400 for an unknown id and 403 for
        // an existing one, which tells the child by binary search where the catalog ends. "Does not exist"
        // and "not yours" must be indistinguishable, as they are in FindOwnedAsync above.
        if (User.IsStudent())
        {
            var assigned = await AssignedExerciseIdsAsync(tag.ChildId, fresh, ct);
            var unassigned = fresh.Where(id => !assigned.Contains(id)).ToList();
            if (unassigned.Count > 0)
                return this.ProblemWithCode(ApiErrors.ExerciseNotAssigned,
                    $"Exercises not assigned to this child: {string.Join(", ", unassigned)}");
        }

        var existing = await db.Exercises.Where(e => fresh.Contains(e.Id)).Select(e => e.Id).ToListAsync(ct);
        var missing = fresh.Except(existing).ToList();
        if (missing.Count > 0) return this.ProblemWithCode(ApiErrors.InvalidReference, $"Unknown exercise IDs: {string.Join(", ", missing)}");

        foreach (var id in fresh)
            tag.ExerciseTags.Add(new ExerciseTag { ExerciseId = id });

        await db.SaveChangesAsync(ct);
        await writeLock.CommitAsync(ct);
        return Map(tag);
    }

    /// <summary>Removes the marking of an exercise with this tag.</summary>
    [HttpDelete("{tagId:int}/exercises/{exerciseId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UntagExercise(int tagId, int exerciseId, CancellationToken ct = default)
    {
        // Under the write lock like Delete (B-1782): a link committing between the class-test check and this delete freezes
        // a preparation bundle that still holds the exercise the child was told it removed.
        await using var writeLock = await db.Database.BeginTransactionAsync(ct);
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();
        var link = tag.ExerciseTags.FirstOrDefault(x => x.ExerciseId == exerciseId);
        if (link is null) return NotFound();
        if (await ClassTestLockAsync(tag, ct) is { } locked) return locked;
        db.ExerciseTags.Remove(link);
        await db.SaveChangesAsync(ct);
        await writeLock.CommitAsync(ct);
        return NoContent();
    }

    /// <summary>All exercises marked with this tag.</summary>
    /// <param name="tagId">Tag whose exercises are read.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("{tagId:int}/exercises")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ExerciseBrief>>> GetExercises(
        int tagId, [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();

        // Filter from `Exercises`, **not** from `ExerciseTags` through `.Select(x => x.Exercise!)`:
        // EF Core allows `Include` only on an entity root; after a projection it throws at runtime.
        // The route therefore returned 500 on every call - noticed only when C3 called it for the first time.
        var exercises = await db.Exercises
            .Where(e => db.ExerciseTags.Any(x => x.TagId == tagId && x.ExerciseId == e.Id))
            .Include(e => e.SeriesUnit!).ThenInclude(u => u.Series!).ThenInclude(s => s.Subject)
            .OrderBy(e => e.SeriesUnit!.Series!.SubjectId).ThenBy(e => e.SeriesUnitId).ThenBy(e => e.OrderIndex).ThenBy(e => e.Id)
            .AsNoTracking()
            .ToPagedListAsync(Response, skip, take, ct);
        return exercises.Select(ExerciseBriefMapping.From).ToList();
    }

    /// <summary>The tags with which a specific exercise is marked in the context of a child.</summary>
    [HttpGet("for-exercise/{exerciseId:int}")]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<TagResponse>>> ForExercise(
        int exerciseId, [FromQuery] int childId, CancellationToken ct = default)
    {
        if (!await access.OwnsChildAsync(User, childId, ct)) return Forbid();
        return await Project(db.Tags
            .Where(t => t.ChildId == childId && t.ExerciseTags.Any(x => x.ExerciseId == exerciseId))
            .OrderBy(t => t.Name)).ToListAsync(ct);
    }

    // ---- Tagging vocabulary (child-scoped) -----------------------------------------------------------

    /// <summary>
    /// Which of the given store vocabulary entries are assigned to this child. A word is never assigned
    /// directly – the relation is derived: <c>Vocabulary ← ExerciseItem → Exercise → (plan position | class test)</c>.
    ///
    /// The exercise leg deliberately runs through <see cref="AssignedExerciseIdsAsync"/> instead of repeating
    /// its query: two definitions of "assigned" drift apart, and then the stale one applies.
    ///
    /// Known gap: config-level store references have no <c>ExerciseItem</c> row and are therefore not
    /// joinable here, so they count as unassigned – a Birkenbihl decoded word (<c>DecodedWord.VocabularyId</c>)
    /// and a cloze gap (<c>Gap.VocabKey</c>, resolved by key in <c>ExerciseContentResolver</c>). That fails
    /// closed, and it is inert while no student surface marks vocabulary at all.
    /// </summary>
    private async Task<HashSet<int>> AssignedVocabularyIdsAsync(int childId, List<int> ids, CancellationToken ct)
    {
        var pairs = await db.ExerciseItems
            .Where(i => ids.Contains(i.VocabularyId))
            .Select(i => new { i.VocabularyId, i.ExerciseId })
            .Distinct()
            .ToListAsync(ct);
        if (pairs.Count == 0) return [];

        var assignedExercises = await AssignedExerciseIdsAsync(
            childId, pairs.Select(p => p.ExerciseId).Distinct().ToList(), ct);
        return pairs.Where(p => assignedExercises.Contains(p.ExerciseId)).Select(p => p.VocabularyId).ToHashSet();
    }

    /// <summary>Marks one or more store vocabulary entries with this tag (already marked ones are skipped).</summary>
    [HttpPost("{tagId:int}/vocabulary")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TagResponse>> TagVocabulary(int tagId, TagVocabularyDto dto, CancellationToken ct = default)
    {
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();
        if (dto.VocabularyIds is not { Count: > 0 }) return this.ProblemWithCode(ApiErrors.ValidationError, "At least one vocabulary item is required.");

        // Only what is actually new is checked - and that is why `fresh` is computed BEFORE both checks and
        // not, as before, after the existence check: a tag of the child may legitimately contain foreign
        // material that its SUPERVISOR put there, and a selection form resends the whole set. Checking the
        // full set would answer a no-op with 403. (Same shape as TagExercises above.)
        var already = tag.VocabularyTags.Select(x => x.VocabularyId).ToHashSet();
        var fresh = dto.VocabularyIds.Distinct().Where(id => !already.Contains(id)).ToList();
        if (fresh.Count == 0) return Map(tag);

        // A student may only mark words that occur in material assigned to it. Vocabulary ids are consecutive
        // numbers, so an existence check alone turned this endpoint into a dictionary: two calls read every
        // word/translation pair of the store across all subjects. Adults keep the full reach - a supervisor
        // marks foreign material on purpose when planning.
        //
        // Deliberately BEFORE the existence check, exactly as in TagExercises: the other order answers 400
        // for an unknown id and 403 for an existing one, which tells the child by binary search where the
        // store ends. "Does not exist" and "not yours" must be indistinguishable.
        if (User.IsStudent())
        {
            var assigned = await AssignedVocabularyIdsAsync(tag.ChildId, fresh, ct);
            var unassigned = fresh.Where(id => !assigned.Contains(id)).ToList();
            if (unassigned.Count > 0)
                return this.ProblemWithCode(ApiErrors.VocabularyNotAssigned,
                    $"Vocabulary items not assigned to this child: {string.Join(", ", unassigned)}");
        }

        var existing = await db.Vocabularies.Where(v => fresh.Contains(v.Id)).Select(v => v.Id).ToListAsync(ct);
        var missing = fresh.Except(existing).ToList();
        if (missing.Count > 0) return this.ProblemWithCode(ApiErrors.InvalidReference, $"Unknown vocabulary item IDs: {string.Join(", ", missing)}");

        foreach (var id in fresh)
            tag.VocabularyTags.Add(new VocabularyTag { VocabularyId = id });

        await db.SaveChangesAsync(ct);
        return Map(tag);
    }

    /// <summary>Removes the marking of a vocabulary entry with this tag (the tag itself remains).</summary>
    [HttpDelete("{tagId:int}/vocabulary/{vocabularyId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UntagVocabulary(int tagId, int vocabularyId, CancellationToken ct = default)
    {
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();
        var link = tag.VocabularyTags.FirstOrDefault(x => x.VocabularyId == vocabularyId);
        if (link is null) return NotFound();
        db.VocabularyTags.Remove(link);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>All vocabulary entries marked with this tag (alphabetically by key). Adults only.</summary>
    /// <param name="tagId">Tag whose vocabulary entries are read.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    //
    // Why this one action is adult-only while its immediate neighbours POST and DELETE stay callable by a
    // student: every row names word AND translation, and Key repeats the pair a second time (it is built from
    // both). A student marking a word does not need to read back its translation - it has vocabulary-progress
    // for its own learning state. The route stays under `creator/` because the tag itself is genuinely dual;
    // it is not the resource that becomes adult-only, only this one window into it. Kept out of the <summary>
    // deliberately: that string is the endpoint's one-liner in the OpenAPI document, not a place for rationale.
    [HttpGet("{tagId:int}/vocabulary")]
    [Authorize(Roles = Roles.AnyAdult)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<TaggedVocabularyDto>>> GetVocabulary(
        int tagId, [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var tag = await FindOwnedAsync(tagId, ct);
        if (tag is null) return NotFound();

        return await db.VocabularyTags
            .Where(x => x.TagId == tagId)
            .Select(x => x.Vocabulary!)
            .OrderBy(v => v.Key).ThenBy(v => v.Id)
            .Select(v => new TaggedVocabularyDto(v.Id, v.Key, v.Word, v.Translation))
            .AsNoTracking()
            .ToPagedListAsync(Response, skip, take, ct);
    }

    /// <summary>The tags with which a specific vocabulary entry is marked in the context of a child.</summary>
    [HttpGet("for-vocabulary/{vocabularyId:int}")]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<TagResponse>>> ForVocabulary(
        int vocabularyId, [FromQuery] int childId, CancellationToken ct = default)
    {
        if (!await access.OwnsChildAsync(User, childId, ct)) return Forbid();
        return await Project(db.Tags
            .Where(t => t.ChildId == childId && t.VocabularyTags.Any(x => x.VocabularyId == vocabularyId))
            .OrderBy(t => t.Name)).ToListAsync(ct);
    }
}
