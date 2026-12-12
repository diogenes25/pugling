using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Pugling.Api.Errors;

/// <summary>
/// Answers a save that found its row changed or gone with <c>409 concurrency_conflict</c> instead of a 500 (B-1731).
///
/// <para>
/// EF throws <see cref="DbUpdateConcurrencyException"/> when an update or delete affects no row: a parallel request
/// deleted the row between this request's read and its save, or bumped a concurrency stamp. Paths that expect a stamp
/// conflict (wallet, shop, hand-in) catch it themselves and never reach this handler. Everything else used to end as an
/// unhandled 500 for what is only a lost race - the same answer the stamped paths give ("changed meanwhile, reload") is
/// true for both causes, so this is the one place that gives it.
/// </para>
/// </summary>
public sealed class ConcurrencyExceptionHandler(IProblemDetailsService problems, ILogger<ConcurrencyExceptionHandler> logger)
    : IExceptionHandler
{
    /// <summary>Handles <see cref="DbUpdateConcurrencyException"/> only; every other exception goes on to the 500 path.</summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException || httpContext.Response.HasStarted) return false;

        // A warning, not an error: a lost race is expected under parallel use, but it should stay visible in the log.
        logger.LogWarning(exception, "Gleichzeitige Änderung bei {Method} {Path}: Zeile geändert oder gelöscht.",
            httpContext.Request.Method, httpContext.Request.Path);
        var problem = new ProblemDetails
        {
            Detail = "The entry was changed or deleted at the same time. Reload it and try again.",
        };
        ProblemDetailsStamping.StampSpecific(problem, ApiErrors.ConcurrencyConflict);
        ProblemDetailsStamping.ApplyTraceId(problem, httpContext);
        httpContext.Response.StatusCode = ApiErrors.ConcurrencyConflict.Status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
