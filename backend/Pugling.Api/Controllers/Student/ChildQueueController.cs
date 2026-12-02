using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's queue (B-220): what is due today, this week and already overdue, and what doing nothing costs. A second read
/// model next to <c>today</c>, fed by the same day computation, so both name the same goals as met. The supervisor may read
/// it for his child, like the other student views.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/queue")]
[Tags("Student – Today")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildQueueController(ChildQueueService queue, LearningDay learningDay, DailyPlanner planner) : ControllerBase
{
    /// <summary>
    /// The child's queue in three groups - today, this week, overdue - each ordered by the coin penalty of doing nothing,
    /// highest first, then by subject. Open duties of all active plans, due cards per position, open missions and overdue
    /// objectives; a met goal and a closed period are not in it. The entry kinds are an open set: skip an unknown one.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QueueResponse>> Get(int childId, CancellationToken ct)
    {
        var today = learningDay.Today;
        // Like `today` (B-734): whichever of the two the start page reads first makes the day's plan, so both judge it alike.
        await planner.TryEnsureTodayAsync(childId, ct);
        return await queue.ComputeAsync(childId, today, ct);
    }
}
