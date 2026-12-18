using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The offline pack (B-6101): the child's playable vocabulary positions with their words, so the device can play without
/// the server (B-5210). The child itself only - the pack carries the solutions of the game.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/offline")]
[Tags("Student – Offline Pack")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class OfflinePackController(OfflinePackService packs) : ControllerBase
{
    /// <summary>
    /// Builds a pack valid for 72 hours: every vocabulary position of an active plan with at least five words, each word
    /// with its sealed reference, the learnt word, its meaning and the spellings the device may accept. A deliberate
    /// exception to the solution-field gate: a device that plays offline must hold the answers, so the pack is never given
    /// to the supervisor's view as the child, and the sync grades every answer again. <c>403</c> for anyone but the child itself.
    /// </summary>
    [HttpGet("pack")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OfflinePackResponse>> Pack(int childId, CancellationToken ct)
    {
        if (!User.IsStudent() || User.IsImpersonating() || User.ChildId() != childId) return Forbid();
        return await packs.BuildAsync(childId, ct);
    }
}
