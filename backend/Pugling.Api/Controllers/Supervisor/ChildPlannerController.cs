using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The cutoff day of a child's day planner (B-737): the one step that switches the planner from shadow to enforced. Supervisor-only
/// and owner-only - a creator-only account gets 403, a foreign supervisor 404.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/planner")]
[Tags("Supervisor – Daily plans")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildPlannerController(PlannerCutoffService cutoff) : ControllerBase
{
    /// <summary>
    /// Sets the cutoff day: deletes the child's study plans, positions, practice sessions, test attempts, per-word learning
    /// state and history, daily plans and day evaluations, and switches the planner to enforced - in one transaction. Coins, gems,
    /// skins, shop purchases, the point ledger, class tests, the timetable and the reward history stay. The streak starts at 0.
    /// Not undoable through the API: the request must carry the child's name as confirmation. Today's plan is made at once; with
    /// no study plan left it is empty and owes nothing, so the planner's duty starts with the plans the supervisor creates next.
    /// A second call answers <c>409 planner_already_live</c> and changes nothing.
    /// </summary>
    [HttpPost("cutoff")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PlannerCutoffResponse>> Cutoff(int childId, PlannerCutoffDto dto, CancellationToken ct)
    {
        var outcome = await cutoff.RunAsync(childId, dto.Confirmation, ct);
        return outcome.Refusal switch
        {
            PlannerCutoffRefusal.None => outcome.Result!,
            PlannerCutoffRefusal.ConfirmationMismatch => this.ProblemWithCode(ApiErrors.ValidationError,
                "Type the child's name as 'confirmation' to set the cutoff day."),
            PlannerCutoffRefusal.LimitsMissing => this.ProblemWithCode(ApiErrors.ValidationError,
                "The enforced planner needs the floor and ceiling of daily tasks and new words; set them on the child first."),
            PlannerCutoffRefusal.AlreadyLive => this.ProblemWithCode(ApiErrors.PlannerAlreadyLive,
                "The cutoff day is set and the planner is enforced; the reset runs only once."),
            _ => throw new InvalidOperationException($"Unknown refusal {outcome.Refusal}."),
        };
    }
}
