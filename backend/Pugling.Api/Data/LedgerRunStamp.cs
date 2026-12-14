using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pugling.Api.Models;

namespace Pugling.Api.Data;

/// <summary>
/// The round the current request drives (B-1154): a practice session or a test attempt, with the child it belongs to.
/// Scoped per request; a play controller announces the round once it has loaded and checked it, and
/// <see cref="LedgerRunStamp"/> reads it at every save of that request.
/// </summary>
public sealed class LedgerRunScope
{
    /// <summary>The child whose credits are stamped; credits of anyone else stay unstamped.</summary>
    public int? ChildId { get; private set; }

    /// <summary>The practice round this request drives, if any.</summary>
    public int? PracticeSessionId { get; private set; }

    /// <summary>The test attempt this request drives, if any.</summary>
    public int? TestAttemptId { get; private set; }

    /// <summary>Announces a practice round: every credit of <paramref name="childId"/> saved from here on belongs to it.</summary>
    public void Practice(int sessionId, int childId) => (PracticeSessionId, TestAttemptId, ChildId) = (sessionId, null, childId);

    /// <summary>Announces a test attempt: every credit of <paramref name="childId"/> saved from here on belongs to it.</summary>
    public void Test(int attemptId, int childId) => (PracticeSessionId, TestAttemptId, ChildId) = (null, attemptId, childId);
}

/// <summary>
/// Stamps the round of the request onto every new ledger credit (B-1154) - the sink every booking passes, so the goal
/// reward, missions, the award ladder and the review points all land under the round without each source knowing it.
/// <para>
/// Only credits (<c>Amount &gt; 0</c>) are stamped: a penalty settled in the same request belongs to a missed period, not
/// to this round, and the loot screen shows no deductions (B-1154, decision 6). An entry that already names a round keeps it.
/// </para>
/// </summary>
public sealed class LedgerRunStamp(LedgerRunScope scope) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null || scope.ChildId is not { } childId) return;
        foreach (var entry in context.ChangeTracker.Entries<ChildPointsEntry>())
        {
            var row = entry.Entity;
            if (entry.State != EntityState.Added || row.ChildId != childId || row.Amount <= 0
                || row.PracticeSessionId is not null || row.TestAttemptId is not null) continue;
            row.PracticeSessionId = scope.PracticeSessionId;
            row.TestAttemptId = scope.TestAttemptId;
        }
    }
}
