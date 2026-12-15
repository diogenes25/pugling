using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// "Tomorrow at school" (B-1447): the subjects of the child's next day with their topic. A read path only; the supervisor
/// may read along for his child, like the other student views.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/day-preview")]
[Tags("Student – Day Preview")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildDayPreviewController(DayPreviewService preview) : ControllerBase
{
    /// <summary>
    /// Tomorrow's lessons (or today's with <c>today=true</c>, the morning reminder of the warm-up, B-2301), by time text and
    /// subject name, each with the school's topic, else the current unit of the child's book in that subject. Empty when the
    /// day has no lesson in the timetable.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DayPreviewResponse>> Tomorrow(int childId, CancellationToken ct,
        [FromQuery] bool today = false) =>
        today ? await preview.TodayAsync(childId, ct) : await preview.TomorrowAsync(childId, ct);
}
