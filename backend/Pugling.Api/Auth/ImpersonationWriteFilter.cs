using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Pugling.Api.Errors;

namespace Pugling.Api.Auth;

/// <summary>
/// Marks a write action that a "view as child" token (B-1442) may call. Only play actions whose run is stamped
/// <c>Impersonated</c> and whose bookings the <see cref="ImpersonationWall"/> drops qualify; the list is pinned by
/// <c>ConventionGuardTests</c>, so marking another action turns a gate red instead of opening a booking path.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AdmitsImpersonationAttribute : Attribute;

/// <summary>
/// Rejects every write under a "view as child" token (B-1442) unless the action carries
/// <see cref="AdmitsImpersonationAttribute"/>. A token with the student role reaches every endpoint that is only
/// <c>[Authorize]</c> - remarks, auth, the shop - so the rule is "closed unless admitted": a new endpoint cannot be
/// forgotten open. Reads stay allowed; the supervisor is meant to see everything the child sees.
/// </summary>
public sealed class ImpersonationWriteFilter : IActionFilter, IOrderedFilter
{
    /// <summary>Before model validation and every other action filter: a refused write needs no valid body.</summary>
    public int Order => -3000;

    /// <inheritdoc />
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var http = context.HttpContext;
        if (!http.User.IsImpersonating() || IsRead(http.Request.Method)) return;
        if (context.ActionDescriptor is ControllerActionDescriptor action
            && action.MethodInfo.IsDefined(typeof(AdmitsImpersonationAttribute), inherit: false))
            return;
        context.Result = ControllerBaseErrorExtensions.ProblemResult(http, ApiErrors.ImpersonationReadOnly,
            "This action is not available in the view as child: it would change the child's data.");
    }

    /// <inheritdoc />
    public void OnActionExecuted(ActionExecutedContext context) { }

    private static bool IsRead(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
}
