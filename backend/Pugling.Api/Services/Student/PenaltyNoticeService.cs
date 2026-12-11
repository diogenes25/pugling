using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The penalty notice on the son's start page (B-1692). Penalties are settled lazily at the next login, so the child who
/// skipped a few days loses them all at once and would only notice it in the balance. The notice lists every penalty booked
/// after <see cref="Child.PenaltyNoticeSeenUpTo"/> until the child confirms it. It reads the ledger only: what it shows is
/// exactly what the wallet lost, never a forecast. A refunded penalty (B-768) is a positive entry of the same kind; it is
/// a credit, not a deduction, and stays out.
/// </summary>
public class PenaltyNoticeService(PuglingDbContext db)
{
    /// <summary>Penalties booked after the child's last confirmation, oldest first, with their sum.</summary>
    public async Task<PenaltyNoticeResponse?> GetAsync(int childId, CancellationToken ct)
    {
        var seenUpTo = await db.Children.AsNoTracking().Where(c => c.Id == childId)
            .Select(c => new { c.PenaltyNoticeSeenUpTo }).FirstOrDefaultAsync(ct);
        if (seenUpTo is null) return null;
        var after = seenUpTo.PenaltyNoticeSeenUpTo ?? 0;
        var entries = await db.ChildPointsEntries.AsNoTracking()
            .Where(e => e.ChildId == childId && e.Kind == PointKind.GoalPenalty && e.Amount < 0 && e.Id > after)
            .OrderBy(e => e.Id)
            .Select(e => new PenaltyNoticeEntry(e.Id, e.Amount, e.Reason, e.CreatedAt))
            .ToListAsync(ct);
        return new PenaltyNoticeResponse(entries.Sum(e => e.Amount), entries.Count > 0 ? entries[^1].Id : null, entries);
    }

    /// <summary>
    /// Confirms the notice up to <paramref name="upToEntryId"/>, the newest id the page showed. The marker moves to the
    /// child's newest own penalty at or below that id and never backwards, so a foreign or invented id cannot skip a penalty
    /// the child has not seen, and a penalty booked after the page loaded stays in the notice.
    /// </summary>
    public async Task MarkSeenAsync(int childId, int upToEntryId, CancellationToken ct)
    {
        var newest = await db.ChildPointsEntries
            .Where(e => e.ChildId == childId && e.Kind == PointKind.GoalPenalty && e.Amount < 0 && e.Id <= upToEntryId)
            .MaxAsync(e => (int?)e.Id, ct);
        if (newest is not { } upTo) return;
        // A bulk update, not a tracked save: Child carries the wallet's concurrency stamp, and a confirmation racing a
        // purchase must neither fail on it nor bump it.
        await db.Children
            .Where(c => c.Id == childId && (c.PenaltyNoticeSeenUpTo == null || c.PenaltyNoticeSeenUpTo < upTo))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.PenaltyNoticeSeenUpTo, upTo), ct);
    }
}
