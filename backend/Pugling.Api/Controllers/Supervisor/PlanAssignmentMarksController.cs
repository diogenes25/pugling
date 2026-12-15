using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>Which positions of a plan stem from a teacher's class assignment (B-1762) - the father sees the origin in the plan.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/study-plans/{planId:int}/assignment-marks")]
[Tags("Supervisor – Plan Positions")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(PlanOwnershipFilter))]
public class PlanAssignmentMarksController(AssignmentService assignments) : ControllerBase
{
    /// <summary>The marked positions of the plan with class and due day; empty if none stems from a teacher.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PlanAssignmentMark>>> List(int planId, CancellationToken ct) =>
        Ok(await assignments.MarksOfPlanAsync(planId, ct));
}
