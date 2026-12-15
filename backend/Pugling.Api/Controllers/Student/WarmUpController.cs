using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The warm-up of tomorrow's lesson (B-3200): the <c>prep</c> exercise of the day preview, played without coins, without a
/// position and without any booking (<see cref="WarmUpService"/>). Playing is the child's own; the supervisor may not.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/warm-up")]
[Tags("Student – Warm-Up")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class WarmUpController(WarmUpService warmUp) : ControllerBase
{
    /// <summary>
    /// The cards of a warm-up (<c>runId</c> is always 0: there is no run row, every card pays 0). <c>404</c> when the exercise
    /// is not the <c>prep</c> of one of tomorrow's lessons of this child.
    /// </summary>
    [HttpPost("{exerciseId:int}/runs")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExtraRunResponse>> Start(int childId, int exerciseId, CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        var outcome = await warmUp.StartAsync(childId, exerciseId, ct);
        return outcome.Value is { } run ? run : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }

    /// <summary>
    /// Grades the answers and shows the solutions. Books no coins and writes no learning state; <c>coinsAwarded</c> is always 0.
    /// </summary>
    [HttpPost("{exerciseId:int}/check")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExtraRunResult>> Check(int childId, int exerciseId, SubmitExtraRunDto dto, CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        var outcome = await warmUp.CheckAsync(childId, exerciseId, dto.Answers, ct);
        return outcome.Value is { } result ? result : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }
}
