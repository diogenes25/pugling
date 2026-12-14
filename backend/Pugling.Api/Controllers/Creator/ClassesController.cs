using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Creator;

/// <summary>
/// A teacher's classes (B-1760). A class is the addressee of later assignments (B-1761) and nothing more: it gives the
/// teacher no access to any child. The teacher sees how many children joined, not who.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/classes")]
[Tags("Creator – Classes")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public class ClassesController(PuglingDbContext db, TimeProvider time) : ControllerBase
{
    private const int MaxNameLength = 80;
    private const int CodeLength = 8;

    // Without 0/O/1/I: a code is read out and typed in by parents. 32^8 is about 10^12 - guessing is hopeless behind the
    // login throttle of the redeem route.
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private static ClassResponse Map(TeacherClass c, int members) => new(c.Id, c.Name, c.JoinCode, members, c.CreatedAt);

    /// <summary>The teacher's own classes, newest first.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ClassResponse>>> List([FromQuery] int take = 100, CancellationToken ct = default)
    {
        var teacherId = User.AdultId()!.Value;
        var rows = await db.TeacherClasses.AsNoTracking().Where(c => c.TeacherId == teacherId)
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Take(Math.Clamp(take, 1, 200))
            .Select(c => new { Class = c, Members = c.Memberships.Count })
            .ToListAsync(ct);
        return rows.Select(r => Map(r.Class, r.Members)).ToList();
    }

    /// <summary>Creates a class and issues its join code.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ClassResponse>> Create(CreateClassDto dto, CancellationToken ct = default)
    {
        var name = dto.Name?.Trim();
        if (string.IsNullOrEmpty(name)) return this.ProblemWithCode(ApiErrors.ValidationError, "A class needs a name.");
        if (name.Length > MaxNameLength)
            return this.ProblemWithCode(ApiErrors.ValidationError, $"The name may have at most {MaxNameLength} characters.");

        var teacherClass = new TeacherClass
        {
            TeacherId = User.AdultId()!.Value,
            Name = name,
            JoinCode = await NewCodeAsync(ct),
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };
        db.TeacherClasses.Add(teacherClass);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(List), Map(teacherClass, 0));
    }

    /// <summary>
    /// Issues a new join code; the old one stops working at once. Members stay - the code only opens the door.
    /// </summary>
    [HttpPost("{classId:int}/join-code")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClassResponse>> RenewCode(int classId, CancellationToken ct = default)
    {
        var teacherId = User.AdultId()!.Value;
        var teacherClass = await db.TeacherClasses.FirstOrDefaultAsync(c => c.Id == classId && c.TeacherId == teacherId, ct);
        if (teacherClass is null) return NotFound();
        teacherClass.JoinCode = await NewCodeAsync(ct);
        await db.SaveChangesAsync(ct);
        return Map(teacherClass, await db.ClassMemberships.CountAsync(m => m.ClassId == classId, ct));
    }

    /// <summary>Deletes the class with its memberships; the children and their families are untouched.</summary>
    [HttpDelete("{classId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int classId, CancellationToken ct = default)
    {
        var teacherId = User.AdultId()!.Value;
        var teacherClass = await db.TeacherClasses.FirstOrDefaultAsync(c => c.Id == classId && c.TeacherId == teacherId, ct);
        if (teacherClass is null) return NotFound();
        db.TeacherClasses.Remove(teacherClass);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>A fresh code no class holds; a collision at 32^8 is a one-in-a-trillion event, the loop is for correctness.</summary>
    private async Task<string> NewCodeAsync(CancellationToken ct)
    {
        while (true)
        {
            var code = string.Create(CodeLength, 0, (span, _) =>
            {
                for (var i = 0; i < span.Length; i++) span[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
            });
            if (!await db.TeacherClasses.AnyAsync(c => c.JoinCode == code, ct)) return code;
        }
    }
}
