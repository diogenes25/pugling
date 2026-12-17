using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>Timetable of a child (subject × weekday) – maintained by the father, controls review vs. new material.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/timetable")]
[Tags("Supervisor – Timetable")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
// Ownership through the shared filter instead of inline per action (CLAUDE.md: "do not repeat it inline").
// Side effect and intent: on someone else's child the filter answers **404** instead of 403 - like every
// other child-scoped controller, so other people's child ids cannot be enumerated through status codes.
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class TimetableController(PuglingDbContext db, SchoolTimetableService schoolTimetable) : ControllerBase
{
    static EntryResponse Map(TimetableEntry t) => SchoolTimetableService.Map(t);

    /// <summary>Timetable of the child.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<EntryResponse>>> List(int childId, CancellationToken ct = default)
    {
        var entries = await db.TimetableEntries.AsNoTracking().Include(t => t.Subject)
            .Where(t => t.ChildId == childId)
            .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Subject!.Name)
            .ToListAsync(ct);
        // Within a weekday the school day's order (B-3500); the stable sort keeps the subject-name order for equal times.
        entries = [.. entries.OrderBy(t => t.DayOfWeek).ThenBy(t => LessonOrder.Key(t.TimeOfDay))];
        return entries.Select(Map).ToList();
    }

    /// <summary>Registers a subject on a weekday.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EntryResponse>> Create(int childId, CreateEntryDto dto, CancellationToken ct = default)
    {
        // The subject is checked and the entry stored under the write lock a subject's delete takes (B-1711): a subject
        // deleted in between would meet the insert at the foreign key.
        await using var writeLock = await db.Database.BeginTransactionAsync(ct);
        if (!await db.Subjects.AnyAsync(s => s.Id == dto.SubjectId, ct)) return this.ProblemWithCode(ApiErrors.InvalidReference, "Subject not found.");
        if (await db.TimetableEntries.AnyAsync(t => t.ChildId == childId && t.SubjectId == dto.SubjectId && t.DayOfWeek == dto.DayOfWeek, ct))
            return this.ProblemWithCode(ApiErrors.TimetableSlotTaken, "This subject is already scheduled on this weekday.");

        var entry = new TimetableEntry { ChildId = childId, SubjectId = dto.SubjectId, DayOfWeek = dto.DayOfWeek, TimeOfDay = dto.TimeOfDay };
        db.TimetableEntries.Add(entry);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // SQLITE_CONSTRAINT_UNIQUE only: a WebUntis import took the slot (unique child/subject/weekday). Any other save
        // error is not a taken slot and must not be reported as one.
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return this.ProblemWithCode(ApiErrors.TimetableSlotTaken, "This subject is already scheduled on this weekday.");
        }
        await writeLock.CommitAsync(ct);
        await db.Entry(entry).Reference(t => t.Subject).LoadAsync(ct);
        return CreatedAtAction(nameof(List), new { childId }, Map(entry));
    }

    /// <summary>Removes a timetable entry.</summary>
    [HttpDelete("{entryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int childId, int entryId, CancellationToken ct = default)
    {
        var entry = await db.TimetableEntries.FirstOrDefaultAsync(t => t.Id == entryId && t.ChildId == childId, ct);
        if (entry is null) return NotFound();
        db.TimetableEntries.Remove(entry);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Takes the timetable over from the child's WebUntis (B-1445): the next seven days, one entry per weekday and subject,
    /// marked <c>WebUntis</c>. A repeated import replaces only those; entries made by hand stay and are not doubled. Lessons whose
    /// subject matches no Pugling subject are listed in <c>unmatchedSubjects</c>. Without a working school access the
    /// timetable stays as it is.
    /// </summary>
    [HttpPost("school-import")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<TimetableImportResponse>> SchoolImport(int childId, CancellationToken ct)
    {
        var outcome = await schoolTimetable.ImportAsync(childId, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : outcome.Value!;
    }

    /// <summary>
    /// Takes the timetable over from an iCalendar file (B-1446), the way in when there is no WebUntis access: one entry per
    /// weekday and subject, marked <c>File</c>. A repeated import replaces only the file's entries; entries made by hand or taken
    /// from WebUntis stay. Subjects that match no Pugling subject are listed in <c>unmatchedSubjects</c>. An unreadable file
    /// answers 400 with the line and changes nothing.
    /// </summary>
    [HttpPost("file-import")]
    // The service caps the text at MaxFileLength characters; the limit keeps Kestrel from reading a far larger body first.
    [RequestSizeLimit(SchoolTimetableService.MaxFileLength * 2)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TimetableImportResponse>> FileImport(int childId, TimetableFileImportRequest dto, CancellationToken ct)
    {
        var outcome = await schoolTimetable.ImportFileAsync(childId, dto.Ics, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : outcome.Value!;
    }
}
