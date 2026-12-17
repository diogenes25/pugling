using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

/// <summary>
/// A teacher's assignments to a class (B-1761): a unit and a due day. The server materialises them as point-free positions in
/// the members' plans; the teacher sees per child (under the alias) only done / open / overdue / pending - nothing else.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/classes/{classId:int}/assignments")]
[Tags("Creator – Class assignments")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public class ClassAssignmentsController(PuglingDbContext db, AssignmentService assignments, TimeProvider time, ILogger<ClassAssignmentsController> logger) : ControllerBase
{
    // One create per class at a time: the duplicate check and the insert are two steps, and a double click would pass both
    // checks (no unique index: a new one would need a migration over possible existing duplicates). Per process, like the app.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim> CreateLocks = new();

    private Task<bool> OwnsClassAsync(int classId, CancellationToken ct)
    {
        var teacherId = User.AdultId()!.Value;
        return db.TeacherClasses.AnyAsync(c => c.Id == classId && c.TeacherId == teacherId, ct);
    }

    private async Task<AssignmentResponse> MapAsync(TeacherAssignment a, CancellationToken ct) =>
        Summary(a, await assignments.CompletionsAsync(a, ct));

    private static AssignmentResponse Summary(TeacherAssignment a, List<AssignmentCompletionResponse> rows) =>
        new(a.Id, a.ClassId, a.SeriesUnitId, a.SeriesUnit!.Label, a.Subject!.Name, a.DueDate, a.CreatedAt,
            rows.Count(r => r.Status == AssignmentStatus.Done), rows.Count(r => r.Status == AssignmentStatus.Open),
            rows.Count(r => r.Status == AssignmentStatus.Overdue), rows.Count(r => r.Status == AssignmentStatus.Pending));

    /// <summary>The class's assignments, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<AssignmentResponse>>> List(int classId, CancellationToken ct)
    {
        if (!await OwnsClassAsync(classId, ct)) return NotFound();
        var rows = await db.TeacherAssignments.Include(a => a.SeriesUnit).Include(a => a.Subject)
            .Where(a => a.ClassId == classId).OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id).Take(200).ToListAsync(ct);
        // One batch for the whole list instead of three queries per assignment.
        var all = await assignments.CompletionsManyAsync(rows, ct);
        return rows.Select(a => Summary(a, all[a.Id])).ToList();
    }

    /// <summary>Gives the class an assignment and materialises it for every member with a running plan in the unit's subject.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentResponse>> Create(int classId, CreateAssignmentDto dto, CancellationToken ct)
    {
        if (!await OwnsClassAsync(classId, ct)) return NotFound();
        var gate = CreateLocks.GetOrAdd(classId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            return await CreateLockedAsync(classId, dto, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<ActionResult<AssignmentResponse>> CreateLockedAsync(int classId, CreateAssignmentDto dto, CancellationToken ct)
    {
        var unit = await db.SeriesUnits.Include(u => u.Series).FirstOrDefaultAsync(u => u.Id == dto.SeriesUnitId, ct);
        if (unit is null) return this.ProblemWithCode(ApiErrors.ValidationError, "The unit does not exist.");
        if (unit.Series?.SubjectId is not { } subjectId)
            return this.ProblemWithCode(ApiErrors.ValidationError, "The unit's series has no subject, so no plan can receive the assignment.");
        // The same unit twice would find every exercise already in the plan and leave the children pending for good.
        if (await db.TeacherAssignments.AnyAsync(a => a.ClassId == classId && a.SeriesUnitId == unit.Id, ct))
            return this.ProblemWithCode(ApiErrors.AssignmentExists, "The class already has an assignment for this unit.");
        var assignment = new TeacherAssignment
        {
            ClassId = classId,
            SeriesUnitId = unit.Id,
            SubjectId = subjectId,
            DueDate = dto.DueDate,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };
        db.TeacherAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        try
        {
            await assignments.MaterializeAsync(assignment, null, ct);
        }
        catch
        {
            // An assignment without its positions would stay behind with the client seeing a 500: take it back (after the
            // commit, so a client abort does not decide about the clean-up).
            db.ChangeTracker.Clear();
            try
            {
                await db.TeacherAssignments.Where(a => a.Id == assignment.Id).ExecuteDeleteAsync(CancellationToken.None);
            }
            catch (Exception cleanup)
            {
                // The original failure is the one to report; a failed clean-up stays in the log only.
                logger.LogWarning(cleanup, "Could not take back assignment {AssignmentId} after its materialisation failed.", assignment.Id);
            }
            throw;
        }
        await db.Entry(assignment).Reference(a => a.SeriesUnit).LoadAsync(ct);
        await db.Entry(assignment).Reference(a => a.Subject).LoadAsync(ct);
        return CreatedAtAction(nameof(List), new { classId }, await MapAsync(assignment, ct));
    }

    /// <summary>Runs the materialisation again (idempotent): for children that got a plan after the assignment, or lost their positions.</summary>
    [HttpPost("{assignmentId:int}/materialize")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentResponse>> Materialize(int classId, int assignmentId, CancellationToken ct)
    {
        var a = await FindAsync(classId, assignmentId, ct);
        if (a is null) return NotFound();
        await assignments.MaterializeAsync(a, null, ct);
        return await MapAsync(a, ct);
    }

    /// <summary>Per member under the alias: done / open / overdue / pending with the moment of completion - and nothing more.</summary>
    [HttpGet("{assignmentId:int}/completions")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<AssignmentCompletionResponse>>> Completions(int classId, int assignmentId, CancellationToken ct)
    {
        var a = await FindAsync(classId, assignmentId, ct);
        if (a is null) return NotFound();
        return await assignments.CompletionsAsync(a, ct);
    }

    private async Task<TeacherAssignment?> FindAsync(int classId, int assignmentId, CancellationToken ct)
    {
        if (!await OwnsClassAsync(classId, ct)) return null;
        return await db.TeacherAssignments.Include(a => a.SeriesUnit).Include(a => a.Subject)
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.ClassId == classId, ct);
    }
}
