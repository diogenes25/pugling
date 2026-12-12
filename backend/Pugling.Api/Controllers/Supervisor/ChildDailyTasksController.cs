using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The supervisor's interventions on a child's daily plan: striking a task (B-1203) and adding one (B-1204). Supervisor-only and
/// owner-only - a creator-only account gets 403, a foreign supervisor 404.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/daily-tasks")]
[Tags("Supervisor – Daily plans")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildDailyTasksController(DailyTaskStrikeService strike, DailyTaskAddService add, PuglingDbContext db) : ControllerBase
{
    /// <summary>
    /// The positions the supervisor may add to the child's enforced plan of today, each with the dose the planner would give it - due
    /// reviews, and new words within what the day's ceiling leaves - and whether adding it succeeds now; plus what a task left open
    /// costs and, from 6 p.m. German time, the hint to confirm. A day without an enforced plan (planner off or in shadow mode, before
    /// 6 a.m., no duty today) answers <c>409 task_not_enforced</c>.
    /// </summary>
    [HttpGet("candidates")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DailyTaskCandidatesResponse>> Candidates(int childId, CancellationToken ct) =>
        await add.CandidatesAsync(childId, ct) is { } candidates
            ? candidates
            : this.ProblemWithCode(ApiErrors.TaskNotEnforced, "Today has no enforced plan to add a task to.");

    /// <summary>
    /// Adds a position of an active plan to the child's enforced plan of today as the calling supervisor's task, at the end of the
    /// list (B-1204). It asks the planner's dose - every due review, new words only from what the day's ceiling leaves - and counts
    /// like every task: duty, streak, the penalty when left open at the end of the day, and it can be struck. A position this child
    /// has in no active plan answers <c>404 not_found</c>, one owing no duty today <c>400 validation_error</c>, a day without an
    /// enforced plan <c>409 task_not_enforced</c>, a position with a task in force today <c>409 task_exists_for_position</c> (a
    /// struck one does not count: the new task stands beside it), a task with neither due reviews nor new words
    /// <c>409 task_has_nothing_to_do</c>.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DailyTaskResponse>> Add(int childId, AddDailyTaskDto dto, CancellationToken ct)
    {
        if (User.AdultId() is not { } adultId) return Forbid();
        var result = await add.AddAsync(childId, dto.PlanPositionId, adultId, ct);
        if (result is not { Refusal: TaskAddRefusal.None, Task: { } task })
            return result.Refusal switch
            {
                TaskAddRefusal.NotFound => this.ProblemWithCode(ApiErrors.NotFound, "Position not found in an active plan of this child."),
                TaskAddRefusal.NoDuty => this.ProblemWithCode(ApiErrors.ValidationError, "The position owes no duty today."),
                TaskAddRefusal.NotEnforced => this.ProblemWithCode(ApiErrors.TaskNotEnforced, "Today has no enforced plan to add a task to."),
                TaskAddRefusal.ExistsForPosition => this.ProblemWithCode(ApiErrors.TaskExistsForPosition,
                    "The position already has a task in force today."),
                TaskAddRefusal.NothingToDo => this.ProblemWithCode(ApiErrors.TaskHasNothingToDo,
                    "The task would have neither due reviews nor new words today."),
                var other => throw new InvalidOperationException($"Unknown refusal {other}."),
            };
        var subject = task.SubjectId is { } sid
            ? await db.Subjects.AsNoTracking().Where(s => s.Id == sid).Select(s => s.Name).FirstOrDefaultAsync(ct) ?? ""
            : "";
        var name = await db.Adults.AsNoTracking().Where(a => a.Id == adultId).Select(a => a.Name).FirstOrDefaultAsync(ct);
        var strikable = await strike.StrikableAsync(childId, [task.Id], ct);
        return StatusCode(StatusCodes.Status201Created,
            ChildDailyPlansController.MapTask(task, subject, name, strikable.Contains(task.Id), adultId));
    }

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
