using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// "View as child" (B-1442): a supervisor opens the child's own surface and plays its exercises and tests exactly as the
/// child would today - without the child's PIN and without leaving any trace in the child's world (no coins, no learning
/// state, no duty, no streak). The token issued here carries the student role and is read-only by construction; the
/// supervisor's own catch-up with their own token stays a separate, booking path.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/impersonation")]
[Tags("Supervisor – View as child")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
// Someone else's child answers 404 through the shared filter, like every child-scoped controller.
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildImpersonationController(PuglingDbContext db, TokenService tokens,
    ILogger<ChildImpersonationController> logger) : ControllerBase
{
    /// <summary>
    /// Issues a one-hour "view as child" token for the child. The response has the shape of a login: <c>role</c> is
    /// <c>Student</c> and <c>id</c> the child, so the child's surface runs unchanged; the token is not renewed.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoginResponse>> Issue(int childId, CancellationToken ct)
    {
        // The account is the token's subject: the subject check ends the view the moment it is deleted.
        if (User.AccountId() is not { } accountId
            || await db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == accountId, ct) is not { } account)
            return this.ProblemWithCode(ApiErrors.NotFound, "Account not found.");
        if (await db.Children.AsNoTracking().Where(c => c.Id == childId).Select(c => c.Name).FirstOrDefaultAsync(ct) is not { } name)
            return this.ProblemWithCode(ApiErrors.NotFound, "Child not found.");

        var (token, expiresAt) = tokens.IssueImpersonation(account, childId, name);
        // With several supervisors per child, the log is what tells who looked (decision 7) - no table, no contract.
        logger.LogInformation("Ansicht als Kind ausgestellt: Konto {AccountId} sieht als Kind {ChildId} bis {ExpiresAt:o}",
            accountId, childId, expiresAt);
        return StatusCode(StatusCodes.Status201Created, new LoginResponse(token, Roles.Student, childId, name, expiresAt));
    }
}
