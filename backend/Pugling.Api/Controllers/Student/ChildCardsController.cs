using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's card album (B-1157): the words it has mastered as collected cards, by unit with "N of M". Owned by the child
/// (<see cref="ChildOwnershipFilter"/>: father = own child, child = themself).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/cards")]
[Tags("Student – Cards")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildCardsController(CardService cards) : ControllerBase
{
    /// <summary>The album: the units in which the child holds a card, with their progress and cards, and the total.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardAlbum>> Album(int childId, CancellationToken ct) => await cards.AlbumAsync(childId, ct);

    /// <summary>
    /// Claims the one-off coins of a completed album page. Only the child itself claims (the coins are its own moment, like the
    /// daily chest). <c>409 card_set_incomplete</c> when the page is not complete, <c>409 card_set_claimed</c> when it was
    /// claimed already (also by a parallel tap), <c>409 concurrency_conflict</c> when another wallet write collided.
    /// </summary>
    [HttpPost("units/{unitId:int}/set-bonus")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CardSetBonusClaimed>> ClaimSetBonus(int childId, int unitId, CancellationToken ct)
    {
        // The child itself, not just any student (see DailyBoxController.Open).
        if (!User.IsStudent() || User.ChildId() != childId) return Forbid();
        var outcome = await cards.ClaimSetBonusAsync(childId, unitId, ct);
        return outcome.Value is { } claimed ? claimed : this.ProblemWithCode(outcome.Error!.Value, outcome.Detail!);
    }
}
