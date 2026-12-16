using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Pugling.Api.Tests;

/// <summary>
/// Plays a parallel delete into the window between a request's check and its write (B-1712, B-1713). Once a command
/// matching <paramref name="checkSeen"/> ran, the delete starts at the first later moment the request writes or holds the
/// write lock: a transaction that begins, a command that already runs inside one, or a writing command. It then gets up
/// to three seconds to finish. A request that checks outside the lock lets the delete through, and its write meets the
/// foreign key; one that checks under the lock makes the delete wait until it commits. Reads after the check that run
/// outside any transaction are skipped on purpose - firing there would let the request see the delete and answer
/// correctly by luck, not by the lock.
/// Register on a host of its own (<c>WithWebHostBuilder</c>) and set <see cref="Armed"/> right before the request.
/// <see cref="FireOnAnyCommand"/> opens the window at the first command after the check instead - for a read the request
/// makes after its commit (B-1783), where no lock is meant to hold.
/// </summary>
public sealed class DeleteInWriteWindow(Func<DbCommand, bool> checkSeen, Func<Task<HttpResponseMessage>> delete)
    : DbCommandInterceptor, IDbTransactionInterceptor
{
    private bool _sawCheck;

    /// <summary>
    /// What opened the window, for a failure message (B-1852): the command that counted as the check and the one that fired
    /// the delete. A case that answers 404 because the delete ran too early names the wrong trigger here.
    /// </summary>
    public string Trace { get; private set; } = "window never saw the check";

    private static string Short(string text)
    {
        var flat = text.ReplaceLineEndings(" ");
        return flat[..Math.Min(flat.Length, 120)];
    }

    public bool Armed { get; set; }

    /// <summary>Fire at the next command of any kind, not only one that writes or runs inside a transaction.</summary>
    public bool FireOnAnyCommand { get; init; }

    /// <summary>The delete once it started; <c>null</c> means the window never opened and the case proves nothing.</summary>
    public Task<HttpResponseMessage>? Deleting { get; private set; }

    private async Task FireAsync(string trigger)
    {
        Trace += $" | fired by: {trigger} (thread {Environment.CurrentManagedThreadId})";
        Deleting = Task.Run(delete, CancellationToken.None);
        await Task.WhenAny(Deleting, Task.Delay(TimeSpan.FromSeconds(3), CancellationToken.None));
    }

    // A single-statement save runs without a transaction of its own (EF's default), so the write itself is a moment too.
    private static bool IsWrite(DbCommand command) =>
        command.CommandText.TrimStart().StartsWith("INSERT", StringComparison.OrdinalIgnoreCase)
        || command.CommandText.TrimStart().StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase)
        || command.CommandText.TrimStart().StartsWith("DELETE", StringComparison.OrdinalIgnoreCase);

    private async Task OnCommandAsync(DbCommand command)
    {
        if (!Armed || Deleting is not null) return;
        if (_sawCheck)
        {
            if (FireOnAnyCommand || command.Transaction is not null || IsWrite(command))
                await FireAsync($"{Short(command.CommandText)} [tx={command.Transaction is not null}]");
        }
        else if (checkSeen(command))
        {
            _sawCheck = true;
            Trace = $"check: {Short(command.CommandText)} [tx={command.Transaction is not null}]";
        }
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        await OnCommandAsync(command);
        return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await OnCommandAsync(command);
        return await base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        await OnCommandAsync(command);
        return await base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    async ValueTask<InterceptionResult<DbTransaction>> IDbTransactionInterceptor.TransactionStartingAsync(DbConnection connection,
        TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken)
    {
        if (Armed && Deleting is null && _sawCheck) await FireAsync("transaction starting");
        return result;
    }
}
