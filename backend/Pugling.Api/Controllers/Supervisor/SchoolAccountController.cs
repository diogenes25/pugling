using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// A child's school access (WebUntis) and the homework read through it (B-654). Only a supervisor of the child sets, changes
/// or removes the access; its password goes in and never comes back out. Homework is fetched live on every call, nothing of
/// it is stored.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}")]
[Tags("Supervisor – School")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class SchoolAccountController(SchoolHomeworkService school, SchoolHomeworkImportService import) : ControllerBase
{
    /// <summary>The child's school access without its password; <c>configured: false</c> when none is set up.</summary>
    [HttpGet("school-account")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SchoolAccountResponse>> Get(int childId, CancellationToken ct) =>
        await school.GetAsync(childId, ct);

    /// <summary>
    /// Sets up or changes the school access. The password is required on setting up; on a change an empty password keeps
    /// the stored one. The server must be a host under the allowed WebUntis domain.
    /// </summary>
    [HttpPut("school-account")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SchoolAccountResponse>> Set(int childId, SetSchoolAccountDto dto, CancellationToken ct)
    {
        var outcome = await school.SetAsync(childId, dto, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : outcome.Value!;
    }

    /// <summary>Removes the school access with its stored password.</summary>
    [HttpDelete("school-account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int childId, CancellationToken ct) =>
        await school.DeleteAsync(childId, ct) ? NoContent() : this.ProblemWithCode(ApiErrors.NotFound, "No school access set up.");

    /// <summary>
    /// The child's homework from WebUntis for the period (both days inclusive; default a week back to a month ahead), due day
    /// first. Only homework recorded for the child's student id; <c>subjectId</c> is the Pugling subject of the same name.
    /// </summary>
    [HttpGet("school-homework")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<SchoolHomeworkResponse>>> Homework(int childId, [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null, CancellationToken ct = default)
    {
        var outcome = await school.FetchAsync(childId, from, to, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : Ok(outcome.Value);
    }

    /// <summary>
    /// Ticks a WebUntis homework of the child as done - "seen, it is done" - above the school's own flag, which WebUntis often
    /// leaves unset. The homework then counts as done: it is no longer missed and the daily import does not take it over. A
    /// second tick keeps the first.
    /// </summary>
    [HttpPut("school-homework/{webUntisId:long}/check")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SchoolHomeworkCheckResponse>> Check(int childId, long webUntisId, CancellationToken ct)
    {
        if (webUntisId <= 0) return this.ProblemWithCode(ApiErrors.ValidationError, "webUntisId must be a WebUntis homework id.");
        return await school.CheckAsync(childId, webUntisId, User.AdultId(), ct);
    }

    /// <summary>Takes the supervisor's tick back; the homework then counts as WebUntis has it.</summary>
    [HttpDelete("school-homework/{webUntisId:long}/check")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Uncheck(int childId, long webUntisId, CancellationToken ct) =>
        await school.UncheckAsync(childId, webUntisId, ct)
            ? NoContent()
            : this.ProblemWithCode(ApiErrors.NotFound, "This homework has no tick.");

    /// <summary>
    /// Takes the child's school homework over now (B-1260), as the daily timer does on school days from two o'clock: one
    /// homework per subject, due today, from the WebUntis entries not taken over before. A second call finds nothing new.
    /// </summary>
    [HttpPost("school-homework/import")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<SchoolHomeworkImportResponse>> Import(int childId, CancellationToken ct)
    {
        var outcome = await import.ImportAsync(childId, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : outcome.Value!;
    }
}
