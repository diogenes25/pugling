using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The father's start view on the phone: per own child whether it is on track with its daily duty, how its homework
/// stands and when the next class test is. The computation lives in <see cref="ChildrenGlanceService"/>.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/at-a-glance")]
[Tags("Supervisor – Children")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
public class ChildrenGlanceController(ChildrenGlanceService glance, LearningDay learningDay) : ControllerBase
{
    /// <summary>
    /// All own children at a glance on today's learning day, ordered by name. The duty is judged on the seven finished
    /// days before today; homework counts Pugling's own homework (also the one taken over from school), not WebUntis live.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ChildrenGlance>> Get(CancellationToken ct) =>
        await glance.BuildAsync(User.AdultId()!.Value, learningDay.Today, ct);
}
