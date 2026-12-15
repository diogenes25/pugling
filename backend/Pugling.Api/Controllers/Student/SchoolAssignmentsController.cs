using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's teacher assignments (B-1762): the positions a class assignment put into its plans, grouped by assignment and
/// marked as coming from school. A separate read next to the daily mission, so the mission's own response stays as it is.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/school-assignments")]
[Tags("Student – School assignments")]
[Produces("application/json")]
[Authorize]
public class SchoolAssignmentsController(AssignmentService assignments) : ControllerBase
{
    /// <summary>The own school assignments, nearest due day first. Only the child's token reads them here.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<SchoolAssignmentResponse>>> List(CancellationToken ct)
    {
        if (!User.IsStudent() || User.ChildId() is not { } childId)
            return this.ProblemWithCode(ApiErrors.Forbidden, "Only the child reads its school assignments here.");
        return Ok(await assignments.ForChildAsync(childId, ct));
    }
}
