using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

/// <summary>
/// School subjects in the shared study plan catalog. Ownership as with the textbook series: <b>any creator
/// may read and use</b> every subject, only the owner may rename or delete it (B-13). Creating stays open to
/// everyone – a creator must be able to open a subject without waiting for a clearance.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/subjects")]
[Tags("Creator – Subjects")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public class SubjectsController(PuglingDbContext db) : ControllerBase
{
    /// <summary>
    /// Projection with the ownership flag. Written out <b>inline</b> instead of calling
    /// <see cref="ClaimsPrincipalExtensions.IsOwnedBy"/>: EF would have to translate the method call and
    /// would break at runtime. Missing <c>fid</c> ⇒ <c>false</c> (fail-closed, same rule as there) – and so
    /// is a subject without an owner, which is why the null check sits on the caller's id, not on the row's.
    /// </summary>
    private static IQueryable<SubjectResponse> Project(IQueryable<Subject> q, int? fid) =>
        q.Select(s => new SubjectResponse(s.Id, s.Name, s.CreatedAt, s.Categories.Count,
            s.OwnerAdultId, fid != null && s.OwnerAdultId == fid));

    /// <summary>List of all subjects.</summary>
    /// <param name="skip">Number of entries to skip (paging).</param>
    /// <param name="take">Optional page size (0..500). Without it the whole list is returned; the total count is always in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    public async Task<IEnumerable<SubjectResponse>> List(
        [FromQuery] int skip = 0, [FromQuery] int? take = null, CancellationToken ct = default) =>
        await Project(db.Subjects.AsNoTracking().OrderBy(s => s.Name).ThenBy(s => s.Id), User.CreatorId())
            .ToOptionallyPagedListAsync(Response, skip, take, ct);

    /// <summary>A single subject.</summary>
    [HttpGet("{subjectId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectResponse>> Get(int subjectId, CancellationToken ct = default)
    {
        var subject = await Project(db.Subjects.AsNoTracking().Where(s => s.Id == subjectId), User.CreatorId())
            .FirstOrDefaultAsync(ct);
        return subject is null ? NotFound() : subject;
    }

    /// <summary>Creates a subject; the calling creator becomes its owner.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubjectResponse>> Create(CreateSubjectDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return this.ProblemWithCode(ApiErrors.ValidationError, "Name is required.");

        var fid = User.CreatorId();
        // The owner comes from the token, never from the payload - otherwise a creator could hand a subject
        // to somebody else. A missing `fid` is not guarded here (B-158, point 3): a Creator profile always
        // carries an AdultId (AccountService is the only writer of profiles and sets it there), so the
        // ownerless case cannot be reached through this action, and the textbook series takes the same
        // stance - a guard for an unreachable state would be untestable code.
        var subject = new Subject { Name = dto.Name.Trim(), OwnerAdultId = fid };
        db.Subjects.Add(subject);
        await db.SaveChangesAsync(ct);

        // Read back through the shared projection like the textbook series (B-158): a second hand-built
        // response would be the drift that Update just got rid of.
        return CreatedAtAction(nameof(Get), new { subjectId = subject.Id },
            await Project(db.Subjects.AsNoTracking().Where(s => s.Id == subject.Id), fid).FirstAsync(ct));
    }

    /// <summary>Changes a subject (partial, owner only).</summary>
    [HttpPatch("{subjectId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectResponse>> Update(int subjectId, UpdateSubjectDto dto, CancellationToken ct = default)
    {
        var subject = await db.Subjects.FirstOrDefaultAsync(s => s.Id == subjectId, ct);
        if (subject is null) return NotFound();
        var fid = User.CreatorId();
        if (!ClaimsPrincipalExtensions.IsOwnedBy(subject.OwnerAdultId, fid))
            return this.ProblemWithCode(ApiErrors.NotOwner, "Only the owner may change this subject.");

        if (dto.Name is not null)
        {
            // Same guard as Create and the textbook series (B-158): without it a PATCH of whitespace renamed
            // the subject to "" with 200.
            var name = dto.Name.Trim();
            if (name.Length == 0) return this.ProblemWithCode(ApiErrors.ValidationError, "Name must not be empty.");
            subject.Name = name;
        }

        // One transaction: a rename that reached the subject but not its copies would be exactly the
        // contradiction B-145 removes, only rarer.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var renamed = db.Entry(subject).Property(s => s.Name).IsModified;
        await db.SaveChangesAsync(ct);
        if (renamed)
            await SubjectNaming.PropagateRenameAsync(db, subjectId, subject.Name, ct);
        await tx.CommitAsync(ct);

        // One projection for every response (B-158, Create included): a hand-built response here would
        // silently miss any field later added to Project - held by
        // FachEigentumTests.PatchAntwort_IstDieselbeProjektionWieGet.
        return await Project(db.Subjects.AsNoTracking().Where(s => s.Id == subjectId), fid).FirstAsync(ct);
    }

    /// <summary>
    /// Deletes a subject along with its exercise categories (owner only), unless a row that cannot live
    /// without it points at it.
    ///
    /// The line runs along whether the reference is REQUIRED, not along who owns the row (B-144). Every
    /// optional <c>SubjectId</c> only loses its assignment - textbook series, textbooks, creator profiles,
    /// study plans and class tests are <c>SetNull</c>, and the last three belong to a child just as much
    /// as the two below do. Of the three mandatory ones, the cheap one cascades: an exercise category is
    /// catalog-internal and meaningless without its subject (its exercises survive - <c>CategoryId</c> is
    /// <c>SetNull</c> in turn). The other two are <c>Restrict</c> and block the delete with 409
    /// <c>subject_in_use</c>, because the cascade would take a child's work with it: a key result's
    /// milestone together with the payout it earned, and a timetable entry (typed by hand or taken over from WebUntis).
    ///
    /// Stating the rule as "child data blocks" would be the trap it was written to close: it reads as a
    /// promise for the next child-owned entity, and one added with a <c>SetNull</c> subject would quietly
    /// fall on the other side of the line.
    ///
    /// One catalog rule blocks as well (B-404): a series of this subject that hosts exercises. The series'
    /// <c>SetNull</c> would otherwise produce a series without a subject that carries exercises - the state
    /// that creating an exercise (B-106 T-01) and clearing a series' subject (B-401) both refuse. A series
    /// without exercises keeps losing only its assignment and shows the old name as free text (B-142).
    /// Known limit: units with grammar topics of this subject and exercises of other series that carry one
    /// of its categories do not block; those links still go with the cascade.
    ///
    /// The pre-check is not redundant next to <c>DeleteBehavior.Restrict</c>, and vice versa. Without the
    /// check the database would raise the conflict as a bare 500 with a half-saved state instead of a
    /// readable 409. Without <c>Restrict</c> this check would be the only thing between a child's
    /// milestones and their deletion - and it only guards the one path that runs through here.
    /// </summary>
    [HttpDelete("{subjectId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int subjectId, CancellationToken ct = default)
    {
        var subject = await db.Subjects.FindAsync([subjectId], ct);
        if (subject is null) return NotFound();
        // Before the usage check, as with the textbook series: who may act is decided ahead of whether the
        // action is possible - otherwise a stranger learns from the 409 what a child's plans contain.
        // Held by FachEigentumTests.FremderCreator_BekommtNotOwner_AuchWennDasFachBenutztIst - swapping
        // these two blocks kept every other test green, which is why that case exists.
        if (!ClaimsPrincipalExtensions.IsOwnedBy(subject.OwnerAdultId, User.CreatorId()))
            return this.ProblemWithCode(ApiErrors.NotOwner, "Only the owner may delete this subject.");

        // The uses are checked and the subject removed under the write lock every writer of a use takes - a milestone, a class
        // test, a timetable entry (B-1711): a use stored in between would meet the delete at the foreign key - a 500 instead
        // of the 409.
        await using var deleteLock = await db.Database.BeginTransactionAsync(ct);
        // A parallel delete may have won the lock: removing the loaded entity again would hit zero rows - a 500, not a 404.
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId, ct)) return NotFound();
        // `AnyAsync` rather than a count on purpose: the message names the kind of use without a number,
        // because knowing there are three of them does not make the subject deletable.
        if (await db.KeyResults.AnyAsync(k => k.SubjectId == subjectId, ct)
            || await db.TimetableEntries.AnyAsync(t => t.SubjectId == subjectId, ct))
            return this.ProblemWithCode(ApiErrors.SubjectInUse,
                "This subject is used in a child's objectives or timetable. Remove those entries first.");

        // B-404: the same rule as clearing a series' subject (B-401) and creating an exercise (B-106 T-01) -
        // a series without a subject may not host exercises. Without this third door the delete would leave
        // exactly that state behind and take the exercises' categories with it by cascade.
        if (await db.Exercises.AnyAsync(e => e.SeriesUnit!.Series!.SubjectId == subjectId, ct))
            // B-414: only the lock is named - moving the series or removing its exercises can be locked in turn
            // (series_subject_in_use, owner-only, exercise_in_use), so neither is offered as a way out (as in B-401).
            return this.ProblemWithCode(ApiErrors.SubjectInUse, "This subject carries a textbook series with exercises.");

        db.Subjects.Remove(subject);
        await db.SaveChangesAsync(ct);
        await deleteLock.CommitAsync(ct);
        return NoContent();
    }
}
