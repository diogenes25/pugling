using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The mock exam over the bundle of a class test (<see cref="ProbeService"/>, B-1750): a frozen random draw of its
/// checkable cards, asked one after the other, graded on submit into a percentage and a forecast grade. No coins, no
/// duty, no learning state. The supervisor may read the forecasts; writing a round is the child's own, because the first
/// round of a day is that day's forecast.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/class-tests/{id:int}/probes")]
[Tags("Student – Mock Exams")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildProbesController(ProbeService probes) : ControllerBase
{
    /// <summary>The mock exams of a class test: today's open round, if any, and per day the forecast (the day's first round).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProbeOverview>> Overview(int childId, int id, CancellationToken ct) =>
        await probes.OverviewAsync(childId, id, ct) is { } overview
            ? overview
            : this.ProblemWithCode(ApiErrors.NotFound, "Class test not found.");

    /// <summary>
    /// Starts a mock exam round, or resumes today's open one at its current card. <c>409 class_test_not_upcoming</c> for a
    /// cancelled, written or past class test; <c>400 no_checkable_content</c> when its bundle has no card the server can grade.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProbeRunResponse>> Start(int childId, int id, CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        var outcome = await probes.StartAsync(childId, id, ct);
        return outcome.Value is { } run ? run : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }

    /// <summary>
    /// Answers the card at the round's cursor and returns the next one. <c>409 probe_out_of_order</c> when the answer names
    /// another card of this round (already answered or not yet asked); an answer to a card the round no longer holds (its
    /// exercise was deleted meanwhile) lapses unstored and returns the round's current state. <c>409 probe_stale</c> for a
    /// round started on an earlier day (it is discarded).
    /// </summary>
    [HttpPost("{runId:int}/answers")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProbeRunResponse>> Answer(int childId, int id, int runId, ProbeAnswerDto dto,
        CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        // B-625: the fields of a card with several parts are graded and stored as one joined text.
        var outcome = await probes.AnswerAsync(childId, id, runId, dto.CardId,
            AnswerGrader.Joined(dto.GivenAnswer, dto.GivenParts), ct);
        return outcome.Value is { } run ? run : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }

    /// <summary>
    /// Grades a round whose cards are all answered: percentage, forecast grade and every card with its expected answer.
    /// A round is graded once (<c>409 probe_completed</c>); <c>409 probe_incomplete</c> while a card is unanswered.
    /// </summary>
    [HttpPost("{runId:int}/submit")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProbeResult>> Submit(int childId, int id, int runId, CancellationToken ct)
    {
        if (!User.IsStudent()) return Forbid();
        var outcome = await probes.SubmitAsync(childId, id, runId, ct);
        return outcome.Value is { } result ? result : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }
}
