using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The one-off placement test of a vocabulary position (B-587, <see cref="PlacementService"/>): words typed right cold count as
/// known and skip the introduction. Pays nothing and counts for no goal. The child's own: the supervisor may not sit it.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/study-plans/{planId:int}/positions/{positionId:int}/placement")]
[Tags("Student – Placement Test")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(PlanOwnershipFilter))]
public class PositionPlacementController(PuglingDbContext db, PlacementService placement, LearningDay learningDay) : ControllerBase
{
    private Task<PlanPosition?> PositionAsync(int planId, int positionId, CancellationToken ct) =>
        db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.SeriesUnit).ThenInclude(u => u!.Series)
            .FirstOrDefaultAsync(p => p.Id == positionId && p.StudyPlanId == planId, ct);

    /// <summary>
    /// The cards of the placement test (<c>runId</c> is 0, every card pays 0, typed on the free-text stage; at most 20 words,
    /// the same sample every time). <c>409 placement_unavailable</c> once sat, for anything but a plain vocabulary position,
    /// or once words of the position are introduced; <c>409 plan_inactive</c> for a plan the child may not play.
    /// </summary>
    [HttpPost("start")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExtraRunResponse>> Start(int planId, int positionId, CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        if (await PositionAsync(planId, positionId, ct) is not { } pos) return NotFound();
        if (await db.StudyPlans.FirstAsync(p => p.Id == planId, ct) is var plan && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var outcome = await placement.StartAsync(pos, ct);
        return outcome.Value is { } run ? run : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }

    /// <summary>
    /// Grades the answers (a card without one is wrong), marks every word typed right as known and consumes the test: a
    /// second sitting answers <c>409 placement_unavailable</c>. Books no coins.
    /// </summary>
    [HttpPost("check")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExtraRunResult>> Check(int planId, int positionId, SubmitExtraRunDto dto, CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        if (await PositionAsync(planId, positionId, ct) is not { } pos) return NotFound();
        if (await db.StudyPlans.FirstAsync(p => p.Id == planId, ct) is var plan && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var outcome = await placement.CheckAsync(pos, dto.Answers, ct);
        return outcome.Value is { } result ? result : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }
}
