using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's read paths to its class tests (B-750/B-751): which ones are coming up, and how sure it already is in
/// their vocabulary. Planning stays with the supervisor (<c>supervisor/class-tests</c>); the child sees no grade here.
/// The supervisor may read along for his child, like the other student views.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/class-tests")]
[Tags("Student – Class Tests")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildClassTestsController(PuglingDbContext db, ClassTestReadinessService readiness, ProbeService probes,
    LearningDay learningDay) : ControllerBase
{
    /// <summary>
    /// The child's upcoming class tests, earliest first: planned ones dated today or later. Cancelled, written and
    /// overdue tests are not listed - the child should not count down to a test that no longer comes.
    /// </summary>
    [HttpGet("upcoming")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<UpcomingClassTestResponse>>> Upcoming(int childId, CancellationToken ct)
    {
        var today = learningDay.Today;
        var tests = await readiness.Upcoming(childId, today)
            .Select(k => new { k.Id, k.Title, k.SubjectId, SubjectName = k.Subject != null ? k.Subject.Name : null, k.ScheduledDate })
            .ToListAsync(ct);
        return tests.Select(k => new UpcomingClassTestResponse(k.Id, k.Title, k.SubjectId, k.SubjectName, k.ScheduledDate,
            k.ScheduledDate.DayNumber - today.DayNumber)).ToList();
    }

    /// <summary>
    /// How sure the child is in the vocabulary of the class test's bundle: of all distinct words of the bundle (practised
    /// or not), how many are not weak. A bundle without vocabulary has no measure (both counts null). It also says
    /// whether a mock exam over the bundle would find a card to ask (B-1754).
    /// </summary>
    [HttpGet("{id:int}/readiness")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClassTestReadinessResponse>> Readiness(int childId, int id, CancellationToken ct)
    {
        if (!await db.Klassenarbeiten.AnyAsync(k => k.Id == id && k.ChildId == childId, ct))
            return this.ProblemWithCode(ApiErrors.NotFound, "Class test not found.");

        var ready = await readiness.ComputeAsync(childId, id, ct);
        return ready with { HasCheckableCards = await probes.HasCheckableCardAsync(id, ct) };
    }
}
