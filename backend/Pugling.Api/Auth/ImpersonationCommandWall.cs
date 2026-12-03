using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Pugling.Api.Auth;

/// <summary>
/// The second half of the "view as child" wall (B-1442): bulk statements (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>,
/// raw <c>ExecuteSql</c>) bypass the change tracker, so <see cref="ImpersonationWall"/> never sees them. Several read paths
/// a student token reaches use them to materialize derived state - the daily evaluation replaces reopened days, the
/// subject levels freeze a class test's predicted grade - and under the view those would land in the child's world. Under
/// such a token a data-changing statement on any table but the view's own runs is suppressed (reported as zero rows),
/// which every caller already reads as "nothing to do" or "someone else won the race".
/// </summary>
public sealed partial class ImpersonationCommandWall(IHttpContextAccessor http, ILogger<ImpersonationCommandWall> logger)
    : DbCommandInterceptor
{
    // The tables of the view's own runs - the same set the change-tracker wall lets through.
    private static readonly HashSet<string> OwnRunTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "PracticeSessions", "ReviewEvents", "TestAttempts", "TestItemResults",
    };

    /// <inheritdoc />
    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result) =>
        Blocks(command) ? InterceptionResult<int>.SuppressWithResult(0) : result;

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(Blocks(command) ? InterceptionResult<int>.SuppressWithResult(0) : result);

    private bool Blocks(DbCommand command)
    {
        if (http.HttpContext?.User.IsImpersonating() != true) return false;
        if (DataChange().Match(command.CommandText) is not { Success: true } change) return false;
        var table = change.Groups["table"].Value;
        if (OwnRunTables.Contains(table)) return false;
        logger.LogDebug("Ansicht als Kind: Massenanweisung auf {Table} unterdrückt", table);
        return true;
    }

    // The first data-changing statement of the command and its table, quoted or not.
    [GeneratedRegex("""^\s*(?:UPDATE|DELETE\s+FROM|INSERT\s+(?:OR\s+\w+\s+)?INTO|REPLACE\s+INTO)\s+"?(?<table>\w+)"?""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DataChange();
}
