using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pugling.Api.Models;

namespace Pugling.Api.Auth;

/// <summary>
/// The database side of "view as child" (B-1442): under such a token a save writes only the supervisor's own run - the
/// practice session, test attempt, bonus run or mixed review round stamped <c>Impersonated</c> and its answers - and silently drops every other change.
/// <para>
/// Why drop instead of switching each booking off: a review touches the child's world at a dozen places (coins, box, due
/// date, introduction, new-word bonus, plan-wide learning state), and one forgotten <c>if</c> would book. Here the play
/// code runs unchanged - it computes exactly what the child would get, which is what the supervisor wants to see - and
/// only the save keeps it from landing. Entries stay in memory with their computed values (accepted as unchanged), so the
/// response of the same request still reports them.
/// </para>
/// <para>
/// Bulk statements (<c>ExecuteUpdate</c>/<c>ExecuteDelete</c>) bypass the change tracker - also on read paths, which the
/// write filter leaves open. <see cref="ImpersonationCommandWall"/> holds those.
/// </para>
/// </summary>
public sealed class ImpersonationWall(IHttpContextAccessor http, ILogger<ImpersonationWall> logger) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Contain(eventData.Context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Contain(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Contain(DbContext? context)
    {
        if (context is null || http.HttpContext?.User.IsImpersonating() != true) return;
        context.ChangeTracker.DetectChanges();
        var dropped = 0;
        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted) || IsOwnRun(entry)) continue;
            Drop(entry);
            dropped++;
        }
        if (dropped > 0) logger.LogDebug("Ansicht als Kind: {Count} Änderungen an den Daten des Kindes verworfen", dropped);
    }

    private static void Drop(EntityEntry entry)
    {
        if (entry.State == EntityState.Added)
        {
            entry.State = EntityState.Detached;
            return;
        }
        // Accept the in-memory values as the new baseline: a later DetectChanges in the same request must not find them
        // modified again and write them after all.
        entry.OriginalValues.SetValues(entry.CurrentValues);
        entry.State = EntityState.Unchanged;
    }

    private static bool IsOwnRun(EntityEntry entry) => entry.Entity switch
    {
        PracticeSession s => s.Impersonated,
        TestAttempt t => t.Impersonated,
        ExtraTrainingRun r => r.Impersonated,
        MixedReviewRun r => r.Impersonated,
        MixedReviewCard c => RunOf<MixedReviewRun>(entry, c.Run, c.RunId)?.Impersonated == true,
        ReviewEvent r => RunOf<PracticeSession>(entry, r.PracticeSession, r.PracticeSessionId)?.Impersonated == true,
        TestItemResult r => RunOf<TestAttempt>(entry, r.TestAttempt, r.TestAttemptId)?.Impersonated == true,
        _ => false,
    };

    // The answer's run: through the navigation when it is loaded, otherwise among the tracked runs by key.
    private static TRun? RunOf<TRun>(EntityEntry entry, TRun? loaded, int runId) where TRun : class =>
        loaded ?? entry.Context.ChangeTracker.Entries<TRun>()
            .FirstOrDefault(e => Equals(e.Property("Id").CurrentValue, runId))?.Entity;
}
