using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The supervisor's interventions on a child's daily plan (B-1203). Supervisor-only and owner-only - a creator-only account gets 403,
/// a foreign supervisor 404.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/daily-tasks")]
[Tags("Supervisor – Daily plans")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildDailyTasksController(DailyTaskStrikeService strike) : ControllerBase
{
    /// <summary>
    /// Strikes a task of today's plan the child has not started: no answer, session, test or tower run at its position today and its
    /// goal not met. From then on the task owes nothing - no duty, no penalty, no dose - and it stays in the plan marked as struck, so
    /// the evaluation tells the planner's set from the supervisor's change. Booked coins and penalties are untouched. A started task
    /// answers <c>409 task_started</c>, a task of another day <c>409 task_not_today</c>, a task of a shadow plan
    /// <c>409 task_not_enforced</c>, a struck one <c>409 task_struck</c>, a task this child does not have <c>404 not_found</c>.
    /// </summary>
    [HttpDelete("{taskId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Strike(int childId, int taskId, CancellationToken ct) =>
        await strike.StrikeAsync(childId, taskId, ct) switch
        {
            TaskStrikeRefusal.None => NoContent(),
            TaskStrikeRefusal.NotFound => this.ProblemWithCode(ApiErrors.NotFound, "Daily task not found."),
            TaskStrikeRefusal.NotToday => this.ProblemWithCode(ApiErrors.TaskNotToday, "Only tasks of today's plan can be struck."),
            TaskStrikeRefusal.NotEnforced => this.ProblemWithCode(ApiErrors.TaskNotEnforced,
                "Only tasks of an enforced plan can be struck; a shadow plan owes nothing."),
            TaskStrikeRefusal.AlreadyStruck => this.ProblemWithCode(ApiErrors.TaskStruck, "The task is struck already."),
            TaskStrikeRefusal.Started => this.ProblemWithCode(ApiErrors.TaskStarted,
                "The child has started this task today; a started task stays in the plan."),
            var other => throw new InvalidOperationException($"Unknown refusal {other}."),
        };
}
