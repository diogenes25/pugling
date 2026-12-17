using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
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
/// <para>
/// The same holds for an insert whose referenced row was deleted in between (B-1784): SQLite refuses it with the foreign-key
/// code 787. Writers that check their references under the write lock never get there; this answers the ones that do not
/// (yet). Unique (2067, 1555) and trigger aborts (1811) are left to the 500 - unhandled, they are a bug, not a race.
/// A 787 that is no race - an unchecked client id, a delete missing its in-use check against a restricting key - lands
/// here too: look for it among the warnings, not the errors. Only <c>SaveChanges</c> writers are covered; a bulk
/// <c>ExecuteUpdate</c>/<c>ExecuteDelete</c> throws a bare <see cref="SqliteException"/> and still ends as a 500.
/// </para>
/// </summary>
public sealed class ConcurrencyExceptionHandler(IProblemDetailsService problems, ILogger<ConcurrencyExceptionHandler> logger)
    : IExceptionHandler
{
    private const int SqliteForeignKeyViolation = 787;

    /// <summary>
    /// B-3300: two answers at once to the same word both won its card; the unique index (child, word) let one through. The card
    /// is a side effect of the answer, so the loser says "try again" (the retry finds the card) instead of a 500. Only this
    /// one index: any other unique violation stays a bug.
    /// </summary>
    private static bool IsCardRace(Exception exception) =>
        exception is DbUpdateException { InnerException: SqliteException { SqliteExtendedErrorCode: 2067 } inner }
        && inner.Message.Contains("CollectedCards.", StringComparison.Ordinal);

    /// <summary>
    /// Handles <see cref="DbUpdateConcurrencyException"/> and a foreign-key abort; every other exception goes on to the 500 path.
    /// </summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var lostRace = exception is DbUpdateConcurrencyException
            || exception is DbUpdateException { InnerException: SqliteException { SqliteExtendedErrorCode: SqliteForeignKeyViolation } }
            || IsCardRace(exception);
        if (!lostRace || httpContext.Response.HasStarted) return false;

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
