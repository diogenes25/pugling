using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's own curve (B-1206): the words it made stick per evaluated day. The child app is deliberately narrower than the
/// supervisor's evaluation (B-644 decision 13) - no error kinds, no wrong answers, nothing of a sibling; the ownership filter keeps
/// each child to its own figures. A supervisor may read it for a supervised child, like the other student views.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/progress-curve")]
[Tags("Student – Progress")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildProgressCurveController(DailyEvaluationService evaluations) : ControllerBase
{
    /// <summary>
    /// The consolidated words per evaluated day of the last four weeks, summed over the subjects, oldest first. Closed days are
    /// evaluated on this read if they were not yet.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProgressCurveResponse>> Get(int childId, CancellationToken ct) =>
        await evaluations.CurveAsync(childId, ct);
}
