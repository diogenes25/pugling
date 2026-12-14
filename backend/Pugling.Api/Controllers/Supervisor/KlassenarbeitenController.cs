using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// Class tests of a child: the father plans them, assigns relevant exercises (directly or via
/// tags) and records the grade after the test is written. Child and father can use this to practice
/// specifically for an upcoming test or repeat exercises from poorly graded tests.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/class-tests")]
[Tags("Supervisor – Class Tests")]
[Produces("application/json")]
[Authorize]
public class KlassenarbeitenController(PuglingDbContext db, AuthAccess access, ExercisePermissionService perms, LearningDay learningDay,
    ClassTestPrepService prep, SubjectLevelService levels, ProbeService probes, IOptions<GradingOptions> grading,
    ClassTestScanService scans, MediaImageProcessor images, MediaOptions mediaOptions) : ControllerBase
{
    /// <summary>Threshold from which a grade counts as "bad" (German scale, higher = worse).</summary>
    private const decimal DefaultBadGrade = 4.0m;

    /// <summary>The class test as the supervisor reads it, with what its preparation duty asks (B-752/B-757).</summary>
    private async Task<KlassenarbeitResponse> MapAsync(Klassenarbeit k, CancellationToken ct) =>
        Map(k, await prep.SummaryAsync(k, learningDay.Today, ct), (await probes.LatestForecastsAsync([k], ct)).GetValueOrDefault(k.Id));

    private KlassenarbeitResponse Map(Klassenarbeit k, ClassTestPrepSummary duty, ProbeService.LatestForecast probe) =>
        new(
            k.Id, k.ChildId, k.SubjectId, k.Subject?.Name, k.Title, k.Topic, k.ScheduledDate, k.Status,
            k.Grade, k.GradeComment, k.Exercises.Count,
            k.Tags.Where(t => t.Tag is not null)
                .Select(t => new TagRef(t.Tag!.Id, t.Tag!.Name, t.Tag!.Color))
                .OrderBy(t => t.Name).ToList(),
            k.CreatedAt,
            k.PrepWindowDays, prep.DefaultWindowDays,
            duty.CardsPerDay, duty.BlockedReason, duty.NotExecutableCount, k.PredictedLevel,
            probe.Grade, probe.Days, k.GradeThresholds, grading.Value.Thresholds);

    /// <summary>Every row of a list; the rows share the plan lookups of their preparation duty (B-1575).</summary>
    private async Task<List<KlassenarbeitResponse>> MapAllAsync(IReadOnlyList<Klassenarbeit> tests, CancellationToken ct)
    {
        var duties = await prep.SummariesAsync(tests, learningDay.Today, ct);
        // One query for the mock exams of every row, not one per row (B-1752).
        var forecasts = await probes.LatestForecastsAsync(tests, ct);
        return [.. tests.Select((k, i) => Map(k, duties[i], forecasts.GetValueOrDefault(k.Id)))];
    }

    /// <summary>
    /// Saves a bundle grown by a tag and reconciles the child's preparation duties in the same transaction: a test planned
    /// inside its window owes from today on, not from the child's next login - a child that stays logged in would
    /// otherwise lose those days and get the bundle squeezed into the rest. Creating a test and assigning exercises do the
    /// same inside the write lock they already hold (B-1690).
    /// </summary>
    private async Task SaveAndReconcileAsync(int childId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await prep.ReconcileAsync(childId, learningDay.Today, ct);
        await tx.CommitAsync(ct);
    }

    private static string? ValidatePrepWindow(int? days) =>
        days is < 0 or > ClassTestPrepService.MaxWindowDays
            ? $"prepWindowDays must be between 0 and {ClassTestPrepService.MaxWindowDays} (0 = no preparation duty; omit it for the default)."
            : null;

    private IQueryable<Klassenarbeit> WithRelations() => db.Klassenarbeiten
        .Include(k => k.Subject)
        .Include(k => k.Exercises)
        .Include(k => k.Tags).ThenInclude(t => t.Tag);

    private async Task<Klassenarbeit?> FindOwnedAsync(int id, CancellationToken ct)
    {
        var k = await WithRelations().FirstOrDefaultAsync(k => k.Id == id, ct);
        if (k is null) return null;
        return await access.OwnsChildAsync(User, k.ChildId, ct) ? k : null;
    }

    private static string? ValidateGrade(decimal? grade) =>
        grade is { } g && (g < 1.0m || g > 6.0m) ? "Grade must be between 1.0 and 6.0." : null;

    // ---- Read ----

    /// <summary>Class tests of a child, optionally filtered by status/subject (own only).</summary>
    /// <param name="childId">Child whose class tests are being read.</param>
    /// <param name="status">Optional status filter.</param>
    /// <param name="subjectId">Optional subject filter.</param>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Maximum number of hits (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<KlassenarbeitResponse>>> List(
        [FromQuery] int childId, [FromQuery] KlassenarbeitStatus? status, [FromQuery] int? subjectId,
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake, CancellationToken ct = default)
    {
        if (!await access.OwnsChildAsync(User, childId, ct)) return Forbid();

        var query = WithRelations().AsNoTracking().Where(k => k.ChildId == childId);
        if (status is not null) query = query.Where(k => k.Status == status);
        if (subjectId is not null) query = query.Where(k => k.SubjectId == subjectId);

        var list = await query.OrderBy(k => k.ScheduledDate).ThenBy(k => k.Id).ToPagedListAsync(Response, skip, take, ct);
        return await MapAllAsync(list, ct);
    }

    /// <summary>A class test incl. the directly assigned exercises (own only).</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KlassenarbeitDetail>> Get(int id, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();

        var exIds = k.Exercises.Select(x => x.ExerciseId).ToList();
        var exercises = await LoadExercisesAsync(e => exIds.Contains(e.Id), ct);
        return new KlassenarbeitDetail(await MapAsync(k, ct), exercises);
    }

    // ---- Create / change (supervisor only) ----

    /// <summary>Plans a class test (or records one already written). Father only, own children only.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<KlassenarbeitDetail>> Create(CreateClassTestDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) return this.ProblemWithCode(ApiErrors.ValidationError, "Title is required.");
        if (!await access.OwnsChildAsync(User, dto.ChildId, ct)) return Forbid();
        if (ValidateGrade(dto.Grade) is { } gradeError) return this.ProblemWithCode(ApiErrors.ValidationError, gradeError);
        if (ValidatePrepWindow(dto.PrepWindowDays) is { } windowError) return this.ProblemWithCode(ApiErrors.ValidationError, windowError);
        // Subject and bundle are checked and stored under the write lock a delete of the subject or an exercise takes
        // (B-1690, B-1711): a delete between the check and the insert would leave it to the foreign key - a 500 instead of a 400.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (dto.SubjectId is { } sid && !await db.Subjects.AnyAsync(s => s.Id == sid, ct))
            return this.ProblemWithCode(ApiErrors.InvalidReference, "Subject not found.");

        var k = new Klassenarbeit
        {
            ChildId = dto.ChildId,
            Title = dto.Title.Trim(),
            Topic = dto.Topic?.Trim(),
            SubjectId = dto.SubjectId,
            ScheduledDate = dto.ScheduledDate,
            Status = dto.Status ?? (dto.Grade is not null ? KlassenarbeitStatus.Written : KlassenarbeitStatus.Planned),
            Grade = dto.Grade,
            GradeComment = dto.GradeComment?.Trim(),
            PrepWindowDays = dto.PrepWindowDays,
        };

        if (await BuildExerciseLinksAsync(dto.ChildId, dto.ExerciseIds, k.Exercises, ct) is { } exErr) return exErr;
        if (await BuildTagLinksAsync(dto.ChildId, dto.TagIds, k.Tags, ct) is { } tagErr) return this.ProblemWithCode(ApiErrors.InvalidReference, tagErr);

        db.Klassenarbeiten.Add(k);
        await db.SaveChangesAsync(ct);
        await prep.ReconcileAsync(k.ChildId, learningDay.Today, ct);
        // B-745: a test recorded with its grade on the test day takes its snapshot and applies the grade at once.
        if (k.Grade is not null)
        {
            await levels.ApplyExamAsync(k, learningDay.Today, ct);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);

        var created = (await FindOwnedAsync(k.Id, ct))!;
        var exIds = created.Exercises.Select(x => x.ExerciseId).ToList();
        return CreatedAtAction(nameof(Get), new { id = k.Id },
            new KlassenarbeitDetail(await MapAsync(created, ct), await LoadExercisesAsync(e => exIds.Contains(e.Id), ct)));
    }

    /// <summary>Partially changes a class test – among other things, records the grade and sets the status. Father only.</summary>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KlassenarbeitResponse>> Update(int id, UpdateClassTestDto dto, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        // B-758: what the preparation duty follows - compared after the change, so a mere re-save moves nothing.
        var prepBefore = (k.ScheduledDate, k.Status, k.PrepWindowDays, k.SubjectId);
        // B-745: only a changed grade - or a graded test that just became written - moves the level, so sending the same
        // grade twice applies it once.
        // A corrected subject moves the grade's effect with it (merge review, finding B).
        var (gradeBefore, statusBefore, subjectBefore) = (k.Grade, k.Status, k.SubjectId);

        if (dto.Title is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.Title)) return this.ProblemWithCode(ApiErrors.ValidationError, "Title must not be empty.");
            k.Title = dto.Title.Trim();
        }
        if (dto.Topic is not null) k.Topic = dto.Topic.Trim() is { Length: > 0 } t ? t : null;
        // One transaction: a failed reconcile must not leave the test changed and its duty behind. It begins before the
        // subject check, under the write lock a subject's delete takes (B-1711) - a delete in between would leave the
        // update to the foreign key, a 500 instead of the 400.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (dto.SubjectId is { } sid)
        {
            if (!await db.Subjects.AnyAsync(s => s.Id == sid, ct)) return this.ProblemWithCode(ApiErrors.InvalidReference, "Subject not found.");
            // B-744: a prediction belongs to the subject it was taken in. A corrected subject drops it - on the test day
            // the next access takes it anew, later the test stays without one rather than compare against a foreign level.
            if (k.SubjectId != sid)
            {
                k.PredictedLevel = null;
                // B-1572: the preparation duty belongs to the subject's plan. A started test restarts in the new subject
                // (from today on, never retroactively); the reconcile below closes the duty in the old one.
                k.PrepStartedOn = null;
                k.PrepLeftOutExerciseIds = null;
            }
            k.SubjectId = sid;
        }
        if (dto.ScheduledDate is not null) k.ScheduledDate = dto.ScheduledDate.Value;
        if (dto.GradeComment is not null) k.GradeComment = dto.GradeComment.Trim() is { Length: > 0 } c ? c : null;

        if (dto.ClearGrade)
        {
            k.Grade = null;
        }
        else if (dto.Grade is not null)
        {
            if (ValidateGrade(dto.Grade) is { } gradeError) return this.ProblemWithCode(ApiErrors.ValidationError, gradeError);
            k.Grade = dto.Grade;
        }

        // Value first, then the switch: "back to the default" wins when a form sends both.
        if (ValidatePrepWindow(dto.PrepWindowDays) is { } windowError) return this.ProblemWithCode(ApiErrors.ValidationError, windowError);
        if (dto.PrepWindowDays is not null) k.PrepWindowDays = dto.PrepWindowDays;
        if (dto.ClearPrepWindow) k.PrepWindowDays = null;

        // B-1753: the same check the configured default passes at startup, so a key the form accepts can always grade.
        if (dto.GradeThresholds is not null && !GradeKey.IsValid(dto.GradeThresholds))
            return this.ProblemWithCode(ApiErrors.ValidationError,
                "gradeThresholds needs five strictly falling bounds above 0 and at most 100, the bound for grade 1 first.");
        if (dto.GradeThresholds is not null) k.GradeThresholds = [.. dto.GradeThresholds];
        if (dto.ClearGradeThresholds) k.GradeThresholds = null;

        // A grade entered afterwards means: written. An explicitly set status takes precedence.
        if (dto.Status is not null) k.Status = dto.Status.Value;
        else if (k.Grade is not null && k.Status == KlassenarbeitStatus.Planned) k.Status = KlassenarbeitStatus.Written;

        var subjectChanged = subjectBefore != k.SubjectId;
        // Asked before saving, while the stored test still belongs to its old subject.
        var releasesAnchor = subjectBefore is { } oldSubject && subjectChanged
            && await levels.GradeSetsLevelAsync(k.Id, oldSubject, ct);
        await db.SaveChangesAsync(ct);
        if (prepBefore != (k.ScheduledDate, k.Status, k.PrepWindowDays, k.SubjectId))
            await prep.ReconcileAsync(k.ChildId, learningDay.Today, ct);
        // A cleared grade is no change the level follows (B-745 decision 8); a moved one counts like a newly entered one.
        var appliesGrade = k.Grade is not null
            && (k.Grade != gradeBefore || subjectChanged
                || (statusBefore != KlassenarbeitStatus.Written && k.Status == KlassenarbeitStatus.Written));
        if (appliesGrade)
            await levels.ApplyExamAsync(k, learningDay.Today, ct);
        // After the apply: its day evaluation detaches every level row when it loses a race (B-1401).
        if (releasesAnchor)
            await levels.ReleaseExamAnchorAsync(k.ChildId, subjectBefore!.Value, learningDay.Today, ct);
        if (releasesAnchor || appliesGrade)
            await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await MapAsync(k, ct);
    }

    /// <summary>Deletes a class test (assignments and tag links disappear with it). Father only.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // B-758: a deleted test ends its preparation duty like a cancelled one - closed first, while its positions still
        // point at it (the delete sets that link to null, and an unlinked position is no longer reconciled). B-1694: a test
        // never started can carry positions the supervisor linked to it, and they close the same way.
        if (k.Status == KlassenarbeitStatus.Planned
            && (k.PrepStartedOn is not null || await db.PlanPositions.AnyAsync(p => p.SourceKlassenarbeitId == k.Id, ct)))
        {
            k.Status = KlassenarbeitStatus.Cancelled;
            await db.SaveChangesAsync(ct);
            await prep.ReconcileAsync(k.ChildId, learningDay.Today, ct);
        }
        // B-1572: a position another test still covers moves to that test, or the delete would orphan it.
        await prep.HandOverAsync(k, learningDay.Today, ct);
        var scanFiles = await scans.FilesOfAsync(k.Id, ct);
        db.Klassenarbeiten.Remove(k);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        // After the commit: the rows went with the test (cascade), nothing may keep the scanned pages.
        scans.DeleteFiles(k.ChildId, scanFiles);
        return NoContent();
    }

    // ---- Assign exercises (supervisor only) ----

    /// <summary>Assigns exercises directly to the class test (already assigned ones are skipped). Father only.</summary>
    [HttpPost("{id:int}/exercises")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KlassenarbeitDetail>> AssignExercises(int id, AssignExercisesDto dto, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        if (dto.ExerciseIds is not { Count: > 0 }) return this.ProblemWithCode(ApiErrors.ValidationError, "At least one exercise is required.");
        // Checked and stored under the delete's write lock, as on create (B-1690).
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            // The class test and its bundle as stored now, not as read before the lock (B-1742): a delete in between would
            // leave the links pointing at nothing (a 500), and a link another tab removed would still count as assigned.
            // A parallel assign of the same exercise would otherwise pass the "already assigned" check twice, too.
            db.ChangeTracker.Clear();
            k = await WithRelations().FirstOrDefaultAsync(x => x.Id == id, ct);
            if (k is null) return NotFound();
            if (await BuildExerciseLinksAsync(k.ChildId, dto.ExerciseIds, k.Exercises, ct) is { } error) return error;
            await db.SaveChangesAsync(ct);
            await prep.ReconcileAsync(k.ChildId, learningDay.Today, ct);
            await tx.CommitAsync(ct);
        }
        var exIds = k.Exercises.Select(x => x.ExerciseId).ToList();
        return new KlassenarbeitDetail(await MapAsync(k, ct), await LoadExercisesAsync(e => exIds.Contains(e.Id), ct));
    }

    /// <summary>Removes the direct assignment of an exercise. Father only.</summary>
    [HttpDelete("{id:int}/exercises/{exerciseId:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnassignExercise(int id, int exerciseId, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        var link = k.Exercises.FirstOrDefault(x => x.ExerciseId == exerciseId);
        if (link is null) return NotFound();
        db.KlassenarbeitExercises.Remove(link);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ---- Scanned pages (B-3202) ----

    /// <summary>
    /// The scanned pages of the corrected test, in upload order (B-3202). Files older than 90 days are deleted first; their
    /// rows stay with <c>deletedAt</c>. Supervisor of the child only - the child never reads a scan.
    /// </summary>
    [HttpGet("{id:int}/scans")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<KlassenarbeitScanResponse>>> ListScans(int id, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        return Ok(await scans.ListAsync(k, ct));
    }

    /// <summary>
    /// Adds one to five photographed pages (multipart, field <c>pages</c>) to the test, at most ten per test (B-3202). Each file
    /// is decoded and re-encoded (metadata such as the location is dropped) and must stay under the media upload limit; the
    /// files are stored next to the database, never under a public URL. Answers the new pages.
    /// </summary>
    [HttpPost("{id:int}/scans")]
    [Authorize(Roles = Roles.Supervisor)]
    [Consumes("multipart/form-data")]
    [HomeworkUploadLimit]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<KlassenarbeitScanResponse>>> AddScans(int id, [FromForm] ClassTestScanForm form,
        CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        var files = form.Pages ?? [];
        // An early way out before decoding five files at the upload limit; the rule across calls holds in AddAsync.
        if (files.Count > HomeworkService.MaxPhotosPerHandIn)
            return this.ProblemWithCode(ApiErrors.ClassTestScanLimit, $"At most {HomeworkService.MaxPhotosPerHandIn} pages per upload.");
        var pages = new List<RenderedVariant>(files.Count);
        foreach (var file in files)
        {
            if (file.Length == 0) return this.ProblemWithCode(ApiErrors.MediaNotAnImage, $"The file '{file.FileName}' is empty.");
            if (file.Length > mediaOptions.MaxUploadBytes)
                return this.ProblemWithCode(ApiErrors.MediaUploadTooLarge,
                    $"The file '{file.FileName}' exceeds the limit of {mediaOptions.MaxUploadBytes / (1024 * 1024)} MB.");
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            try
            {
                pages.Add(images.ProcessDocument(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), ClassTestScanService.LongestEdge));
            }
            catch (ArgumentException e)
            {
                return this.ProblemWithCode(ApiErrors.MediaNotAnImage, $"'{file.FileName}': {e.Message}");
            }
        }
        var outcome = await scans.AddAsync(k, pages, ct);
        if (outcome.Error is { } error) return this.ProblemWithCode(error, outcome.Detail);
        return StatusCode(StatusCodes.Status201Created, outcome.Value);
    }

    /// <summary>
    /// One scanned page as an image (B-3202), for a supervisor of the child only and never public (<c>no-store</c>). A page
    /// past its retention period answers <c>410 class_test_scan_deleted</c>.
    /// </summary>
    [HttpGet("{id:int}/scans/{scanId:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [Produces("image/webp", "application/problem+json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "image/webp")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<IActionResult> GetScan(int id, int scanId, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        var read = await scans.ReadAsync(k, scanId, ct);
        if (read.Error is { } error) return this.ProblemWithCode(error, read.Detail);
        Response.Headers.CacheControl = "no-store";
        return File(read.Value!, "image/webp");
    }

    /// <summary>Removes one scanned page with its file.</summary>
    [HttpDelete("{id:int}/scans/{scanId:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteScan(int id, int scanId, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        return await scans.DeleteAsync(k, scanId, ct) ? NoContent() : NotFound();
    }

    /// <summary>Links a tag to the class test: all exercises marked this way count as relevant. Father only.</summary>
    [HttpPost("{id:int}/tags/{tagId:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KlassenarbeitResponse>> LinkTag(int id, int tagId, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        // The class test and the tag are checked under the write lock their deletes take (B-1742): read before it, a delete
        // in between leaves the link pointing at nothing - a 500.
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            db.ChangeTracker.Clear();
            k = await WithRelations().FirstOrDefaultAsync(x => x.Id == id, ct);
            if (k is null) return NotFound();
            if (!await db.Tags.AnyAsync(t => t.Id == tagId && t.ChildId == k.ChildId, ct))
                return this.ProblemWithCode(ApiErrors.InvalidReference, "The tag does not belong to this child.");
            if (k.Tags.All(t => t.TagId != tagId))
            {
                k.Tags.Add(new KlassenarbeitTag { TagId = tagId });
                await db.SaveChangesAsync(ct);
                await prep.ReconcileAsync(k.ChildId, learningDay.Today, ct);
            }
            await tx.CommitAsync(ct);
        }
        // Read again for the tag names; a delete right after the commit makes this a 404, not a null dereference.
        var linked = await FindOwnedAsync(id, ct);
        return linked is null ? NotFound() : await MapAsync(linked, ct);
    }

    /// <summary>Removes the link of a tag with the class test. Father only.</summary>
    [HttpDelete("{id:int}/tags/{tagId:int}")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnlinkTag(int id, int tagId, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();
        var link = k.Tags.FirstOrDefault(t => t.TagId == tagId);
        if (link is null) return NotFound();
        db.KlassenarbeitTags.Remove(link);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ---- Practice / repeat ----

    /// <summary>
    /// All exercises relevant to the class test: directly assigned AND marked via linked tags
    /// (without duplicates). Basis for targeted practice for an upcoming test.
    /// </summary>
    [HttpGet("{id:int}/practice")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PracticeResponse>> Practice(int id, CancellationToken ct = default)
    {
        var k = await FindOwnedAsync(id, ct);
        if (k is null) return NotFound();

        var exercises = await LoadRelevantExercisesAsync(new[] { id }, ct);
        var today = learningDay.Today;
        return new PracticeResponse(k.Id, k.Title, k.ScheduledDate, k.ScheduledDate.DayNumber - today.DayNumber, exercises);
    }

    /// <summary>
    /// Collects the relevant exercises of all written class tests of a child whose grade
    /// is at least <paramref name="minBadGrade"/> (default 4.0) – for targeted review.
    /// </summary>
    [HttpGet("repeat")]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RepeatResponse>> Repeat(
        [FromQuery] int childId, [FromQuery] decimal? minBadGrade, CancellationToken ct = default)
    {
        if (!await access.OwnsChildAsync(User, childId, ct)) return Forbid();
        var threshold = minBadGrade ?? DefaultBadGrade;

        var sources = await WithRelations()
            .Where(k => k.ChildId == childId && k.Status == KlassenarbeitStatus.Written
                        && k.Grade != null && k.Grade >= threshold)
            .OrderByDescending(k => k.ScheduledDate)
            .ToListAsync(ct);

        var exercises = sources.Count == 0
            ? new List<ExerciseBrief>()
            : await LoadRelevantExercisesAsync(sources.Select(k => k.Id).ToList(), ct);

        return new RepeatResponse(threshold, await MapAllAsync(sources, ct), exercises);
    }

    // ---- Helpers ----

    /// <summary>Loads exercises by predicate incl. series unit/subject, sorted and without tracking.</summary>
    private async Task<List<ExerciseBrief>> LoadExercisesAsync(
        System.Linq.Expressions.Expression<Func<Exercise, bool>> predicate, CancellationToken ct)
    {
        var exercises = await db.Exercises
            .Where(predicate)
            .Include(e => e.SeriesUnit!).ThenInclude(u => u.Series!).ThenInclude(s => s.Subject)
            .OrderBy(e => e.SeriesUnit!.Series!.SubjectId).ThenBy(e => e.SeriesUnitId).ThenBy(e => e.OrderIndex)
            .AsNoTracking()
            .ToListAsync(ct);
        return exercises.Select(ExerciseBriefMapping.From).ToList();
    }

    /// <summary>The bundle of the given class tests (<see cref="ClassTestBundle"/>) as exercise briefs.</summary>
    private async Task<List<ExerciseBrief>> LoadRelevantExercisesAsync(IReadOnlyCollection<int> klassenarbeitIds, CancellationToken ct)
    {
        var ids = await ClassTestBundle.ExerciseIdsAsync(db, klassenarbeitIds, ct);
        return await LoadExercisesAsync(e => ids.Contains(e.Id), ct);
    }

    /// <summary>Checks the exercise ids (existence + execute permission) and attaches new assignments; returns an error result or null.</summary>
    private async Task<ObjectResult?> BuildExerciseLinksAsync(
        int childId, List<int>? exerciseIds, List<KlassenarbeitExercise> target, CancellationToken ct)
    {
        if (exerciseIds is not { Count: > 0 }) return null;
        var ids = exerciseIds.Distinct().ToList();
        var known = await db.Exercises.Where(e => ids.Contains(e.Id)).ToListAsync(ct);
        var missing = ids.Except(known.Select(e => e.Id)).ToList();
        if (missing.Count > 0) return this.ProblemWithCode(ApiErrors.InvalidReference, $"Unknown exercise IDs: {string.Join(", ", missing)}");

        // Execute gate: only publicly executable or specifically granted exercises may go into the test.
        foreach (var exercise in known)
            if (!await perms.CanExecuteAsync(User, exercise, ct))
                return this.ProblemWithCode(ApiErrors.ExerciseNotExecutable,
                    $"Exercise {exercise.Id} is not publicly assignable; you need execute permission from its owner.");

        var already = target.Select(x => x.ExerciseId).ToHashSet();
        foreach (var exId in ids.Where(exId => already.Add(exId)))
            target.Add(new KlassenarbeitExercise { ExerciseId = exId });
        return null;
    }

    /// <summary>Checks the tag ids (must belong to the child) and attaches new links.</summary>
    private async Task<string?> BuildTagLinksAsync(
        int childId, List<int>? tagIds, List<KlassenarbeitTag> target, CancellationToken ct)
    {
        if (tagIds is not { Count: > 0 }) return null;
        var ids = tagIds.Distinct().ToList();
        var known = await db.Tags.Where(t => ids.Contains(t.Id) && t.ChildId == childId).Select(t => t.Id).ToListAsync(ct);
        var invalid = ids.Except(known).ToList();
        if (invalid.Count > 0) return $"Tags do not belong to this child or do not exist: {string.Join(", ", invalid)}";

        var already = target.Select(x => x.TagId).ToHashSet();
        foreach (var tagId in ids.Where(tagId => already.Add(tagId)))
            target.Add(new KlassenarbeitTag { TagId = tagId });
        return null;
    }
}
