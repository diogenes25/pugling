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
public class ClassAssignmentsController(PuglingDbContext db, AssignmentService assignments, TimeProvider time) : ControllerBase
{
    private Task<bool> OwnsClassAsync(int classId, CancellationToken ct)
    {
        var teacherId = User.AdultId()!.Value;
        return db.TeacherClasses.AnyAsync(c => c.Id == classId && c.TeacherId == teacherId, ct);
    }

    private async Task<AssignmentResponse> MapAsync(TeacherAssignment a, CancellationToken ct)
    {
        var rows = await assignments.CompletionsAsync(a, ct);
        return new(a.Id, a.ClassId, a.SeriesUnitId, a.SeriesUnit!.Label, a.Subject!.Name, a.DueDate, a.CreatedAt,
            rows.Count(r => r.Status == AssignmentStatus.Done), rows.Count(r => r.Status == AssignmentStatus.Open),
            rows.Count(r => r.Status == AssignmentStatus.Overdue), rows.Count(r => r.Status == AssignmentStatus.Pending));
    }

    /// <summary>The class's assignments, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<AssignmentResponse>>> List(int classId, CancellationToken ct)
    {
        if (!await OwnsClassAsync(classId, ct)) return NotFound();
        var rows = await db.TeacherAssignments.Include(a => a.SeriesUnit).Include(a => a.Subject)
            .Where(a => a.ClassId == classId).OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id).Take(200).ToListAsync(ct);
        var result = new List<AssignmentResponse>();
        foreach (var a in rows) result.Add(await MapAsync(a, ct));
        return result;
    }

    /// <summary>Gives the class an assignment and materialises it for every member with a running plan in the unit's subject.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentResponse>> Create(int classId, CreateAssignmentDto dto, CancellationToken ct)
    {
        if (!await OwnsClassAsync(classId, ct)) return NotFound();
        var unit = await db.SeriesUnits.Include(u => u.Series).FirstOrDefaultAsync(u => u.Id == dto.SeriesUnitId, ct);
        if (unit is null) return this.ProblemWithCode(ApiErrors.ValidationError, "The unit does not exist.");
        if (unit.Series?.SubjectId is not { } subjectId)
            return this.ProblemWithCode(ApiErrors.ValidationError, "The unit's series has no subject, so no plan can receive the assignment.");
        var assignment = new TeacherAssignment
        {
            ClassId = classId, SeriesUnitId = unit.Id, SubjectId = subjectId, DueDate = dto.DueDate,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };
        db.TeacherAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        await assignments.MaterializeAsync(assignment, null, ct);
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
