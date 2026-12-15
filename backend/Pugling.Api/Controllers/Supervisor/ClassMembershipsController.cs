using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The classes of a child (B-1760). The <b>supervisor</b> redeems a teacher's join code for the child - never the child, never the
/// teacher - and so gives the consent: the teacher sees the child only under the alias chosen here, and the membership gives
/// the teacher no access to the child (no <see cref="SupervisorLink"/>).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/class-memberships")]
[Tags("Supervisor – Class memberships")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ClassMembershipsController(PuglingDbContext db, TimeProvider time, AssignmentService assignments) : ControllerBase
{
    private const int MaxAliasLength = 40;
    private const int SqliteUniqueViolation = 2067;
    private const int SqliteForeignKeyViolation = 787;

    /// <summary>The classes the child belongs to.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ClassMembershipResponse>>> List(int childId, [FromQuery] int take = 100, CancellationToken ct = default)
    {
        var rows = await db.ClassMemberships.AsNoTracking().Where(m => m.ChildId == childId)
            .OrderBy(m => m.JoinedAt).ThenBy(m => m.Id)
            .Take(Math.Clamp(take, 1, 200))
            .Select(m => new ClassMembershipResponse(m.Id, m.ClassId, m.Class!.Name, m.Class.Teacher!.Name, m.Alias, m.JoinedAt))
            .ToListAsync(ct);
        return rows;
    }

    /// <summary>
    /// Redeems a join code for the child. An unknown code and a code of a deleted class both answer 404, so the answer does not
    /// tell a guesser which codes exist; the route sits behind the login throttle for the same reason.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("login")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ClassMembershipResponse>> Join(int childId, JoinClassDto dto, CancellationToken ct = default)
    {
        var alias = dto.Alias?.Trim();
        if (string.IsNullOrEmpty(alias)) return this.ProblemWithCode(ApiErrors.ValidationError, "An alias is required: it is the name the teacher sees.");
        if (alias.Length > MaxAliasLength)
            return this.ProblemWithCode(ApiErrors.ValidationError, $"The alias may have at most {MaxAliasLength} characters.");

        // Case, spaces and dashes are what a parent gets wrong when copying a code.
        var code = new string((dto.JoinCode ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        var teacherClass = code.Length == 0 ? null : await db.TeacherClasses.Include(c => c.Teacher)
            .FirstOrDefaultAsync(c => c.JoinCode == code, ct);
        if (teacherClass is null) return this.ProblemWithCode(ApiErrors.NotFound, "No class belongs to this code.");

        if (await db.ClassMemberships.AnyAsync(m => m.ClassId == teacherClass.Id && m.ChildId == childId, ct))
            return this.ProblemWithCode(ApiErrors.AlreadyInClass, "The child already belongs to this class.");

        var membership = new ClassMembership
        {
            ClassId = teacherClass.Id,
            ChildId = childId,
            Alias = alias,
            JoinedByAdultId = User.AdultId()!.Value,
            JoinedAt = time.GetUtcNow().UtcDateTime,
        };
        db.ClassMemberships.Add(membership);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
        {
            // Two simultaneous joins of the same child ran into the unique (class, child) index: the loser is a duplicate, not a fault.
            return this.ProblemWithCode(ApiErrors.AlreadyInClass, "The child already belongs to this class.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteForeignKeyViolation })
        {
            // The teacher deleted the class between the lookup and the insert: it is gone, as if the code never existed.
            return this.ProblemWithCode(ApiErrors.NotFound, "No class belongs to this code.");
        }
        // B-1761: a child that joins late receives the class's earlier assignments (decision 13).
        foreach (var assignment in await db.TeacherAssignments.Where(a => a.ClassId == teacherClass.Id).ToListAsync(ct))
            await assignments.MaterializeAsync(assignment, childId, ct);
        return CreatedAtAction(nameof(List), new { childId },
            new ClassMembershipResponse(membership.Id, teacherClass.Id, teacherClass.Name, teacherClass.Teacher!.Name, alias, membership.JoinedAt));
    }

    /// <summary>Leaves the class: the teacher's view loses the child at once.</summary>
    [HttpDelete("{membershipId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Leave(int childId, int membershipId, CancellationToken ct = default)
    {
        var membership = await db.ClassMemberships.FirstOrDefaultAsync(m => m.Id == membershipId && m.ChildId == childId, ct);
        if (membership is null) return NotFound();
        db.ClassMemberships.Remove(membership);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
