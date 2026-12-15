using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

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
}
