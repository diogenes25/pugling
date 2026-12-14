using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Grants the daily reward box (a chest the child opens, B-527) - the positive counterpart to
/// <see cref="PositionProgressService.SettleClosedPeriodsAsync"/> (the "stick"). Awarded once per
/// (child, day) when enough reward goals of all active plans are met (<see cref="ChildDayRollup.RewardsUnlocked"/>,
/// B-535, B-606, B-1562), with a random coins/gems draw that scales with the child's current streak
/// (<see cref="PositionProgressService.ChildStreakAsync"/>, reused rather than a separate login counter - see B-105,
/// decision 2).
/// <para>
/// Deliberately evaluated only at the same write seams as the position goal reward (practice-session end,
/// test submit) - never on a GET, and never with an expiry: the box waits for the next completed duty day
/// instead of nagging or lapsing (B-105, decision 7 - the ethical guardrail against dark patterns).
/// </para>
/// </summary>
public class DailyBoxService(PuglingDbContext db, PositionProgressService progress, IOptions<DailyBoxOptions> options,
    TimeProvider time, GamificationService gamification)
{
    private readonly DailyBoxOptions opts = options.Value;

    /// <summary>
    /// Earns the box for <paramref name="day"/> (draw fixed, nothing booked yet) once the reward goals of the child's day
    /// are met (<see cref="ChildDayRollup.RewardsUnlocked"/>, B-606/B-611/B-1562: three daily goals over all active plans and at least one in each plan that has one,
    /// all on a day with fewer, or every goal when no plan has a daily one) and no box has been claimed yet that day.
    /// The idempotency pre-check (a single indexed lookup) runs BEFORE the day rollup over all plans and the streak, so
    /// those run only until the day's box is earned, not on every later practice/test completion.
    /// Returns <c>true</c> only when this call inserted the day's box - the round that earned it (B-1154 loot screen);
    /// <c>false</c> when it was already claimed, the goals are still open, or a concurrent call won the insert.
    /// </summary>
    public async Task<bool> EvaluateAndAwardAsync(int childId, DateOnly day, CancellationToken ct)
    {
        if (await AlreadyClaimedAsync(childId, day, ct)) return false;
        if (!(await progress.ComputeChildDayAsync(childId, day, ct)).RewardsUnlocked) return false;
        return await AwardAsync(childId, day, ct);
    }

    /// <summary>
    /// Test seam: awards on a given rollup, skipping the child's rollup over all plans. Product write seams use
    /// <see cref="EvaluateAndAwardAsync(int, DateOnly, CancellationToken)"/>.
    /// </summary>
    internal async Task<bool> AwardIfUnlockedAsync(int childId, DateOnly day, DayOverview dayOverview, CancellationToken ct)
    {
        if (!dayOverview.RewardsUnlocked) return false;
        if (await AlreadyClaimedAsync(childId, day, ct)) return false;
        return await AwardAsync(childId, day, ct);
    }

    private Task<bool> AlreadyClaimedAsync(int childId, DateOnly day, CancellationToken ct) =>
        db.DailyBoxClaims.AnyAsync(c => c.ChildId == childId && c.Day == day, ct);

    // The streak uses the bounded, short-circuiting child streak rather than a full-runtime scan: this runs on the write path.
    private async Task<bool> AwardAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var streak = await progress.StreakBoundedAsync(childId, day, ct);
        var multiplier = opts.StreakTiers
            .Where(t => streak >= t.FromStreak)
            .OrderByDescending(t => t.FromStreak)
            .Select(t => t.Multiplier)
            .FirstOrDefault(1.0);

        var coins = (int)Math.Round(Random.Shared.Next(opts.MinCoins, opts.MaxCoins + 1) * multiplier);
        var gems = (int)Math.Round(Random.Shared.Next(opts.MinGems, opts.MaxGems + 1) * multiplier);

        // Drawn now, booked on opening (B-527): the streak of the earning day scales the chest, so saving chests up for
        // a longer streak gains nothing. No ledger row here - the balance moves only when the child opens it.
        db.DailyBoxClaims.Add(new DailyBoxClaim
        {
            ChildId = childId,
            Day = day,
            CoinsAwarded = coins,
            GemsAwarded = gems,
            StreakAtClaim = streak,
            AwardedAt = time.GetUtcNow().UtcDateTime,
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Same benign race as PositionProgressService.EvaluateAndAwardAsync: a concurrent completion
            // (double submit, two open tabs) already earned the box for this day via the unique index -
            // nothing is open in domain terms, so this must not surface as a 500.
            db.ChangeTracker.Clear();
            return false;
        }

        // The earned chest marks the day's goals as met - the moment the day metrics of the award ladder can move. Their
        // scan is booked here, once a day, rather than at every answer (B-221).
        // Known limit (B-1772, decided): a day complete only AFTER its chest (duty met later than the third goal) is booked at
        // the next day's chest at the earliest. Nothing is booked wrong, only EarnedAt comes late; the display bridges it. After the chest's commit: a cancelled
        // request must not skip it, every later seam of the day stops at the claimed chest.
        await gamification.AwardDayLadderAsync(childId, day, CancellationToken.None);
        return true;
    }

    /// <summary>Outcome of opening a chest: either the opened chest or the error to answer with.</summary>
    public record OpenOutcome(DailyBoxOpened? Value, ApiError? Error = null, string? Detail = null);

    /// <summary>
    /// Opens the child's oldest waiting chest and books its draw to the ledger (B-527). Two guards keep a double tap from
    /// booking twice: the claim is marked opened by a conditional update (<c>OpenedAt IS NULL</c>) inside the same
    /// transaction as the booking, and the child's concurrency stamp serializes the booking against every other wallet write.
    /// </summary>
    public async Task<OpenOutcome> OpenAsync(int childId, CancellationToken ct)
    {
        // The child first: its stamp only protects what is read after it.
        var child = await db.Children.FirstAsync(c => c.Id == childId, ct);
        var claim = await db.DailyBoxClaims.AsNoTracking()
            .Where(c => c.ChildId == childId && c.OpenedAt == null)
            .OrderBy(c => c.Day)
            .FirstOrDefaultAsync(ct);
        if (claim is null) return new OpenOutcome(null, ApiErrors.DailyBoxNone, "No reward chest is waiting to be opened.");

        var now = time.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var marked = await db.DailyBoxClaims
            .Where(c => c.Id == claim.Id && c.OpenedAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.OpenedAt, now), ct);
        // A parallel open of the same chest won the update - it books, this one must not. The text names only that lock:
        // another chest may still be waiting, and the next call opens it.
        if (marked == 0)
            return new OpenOutcome(null, ApiErrors.DailyBoxNone, "Another request opened this reward chest at the same moment.");

        var reason = $"Tägliche Belohnungsbox (Streak {claim.StreakAtClaim})";
        if (claim.CoinsAwarded > 0)
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.DailyBoxCoins,
                Amount = claim.CoinsAwarded,
                Reason = reason,
                CreatedAt = now,
            });
        if (claim.GemsAwarded > 0)
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.DailyBoxGems,
                Amount = claim.GemsAwarded,
                Reason = reason,
                CreatedAt = now,
            });

        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The disposed transaction rolls the opened mark back: the chest waits again, nothing was booked.
            db.ChangeTracker.Clear();
            return new OpenOutcome(null, ApiErrors.ConcurrencyConflict,
                "Your coins were changed at the same time. Please try again.");
        }
        await tx.CommitAsync(ct);

        var waitingAfter = await db.DailyBoxClaims.CountAsync(c => c.ChildId == childId && c.OpenedAt == null, ct);
        return new OpenOutcome(new DailyBoxOpened(claim.CoinsAwarded, claim.GemsAwarded, claim.StreakAtClaim, claim.Day,
            waitingAfter));
    }

    /// <summary>
    /// Read-only status for the overview: today's chest (earned, opened) and the number of waiting chests. The content
    /// is withheld until today's chest is opened - otherwise the surprise would sit in the network tab.
    /// </summary>
    public async Task<DailyBoxStatus> StatusAsync(int childId, DateOnly day, CancellationToken ct = default)
    {
        var claim = await db.DailyBoxClaims.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ChildId == childId && c.Day == day, ct);
        var waiting = await db.DailyBoxClaims.CountAsync(c => c.ChildId == childId && c.OpenedAt == null, ct);
        if (claim is null) return new DailyBoxStatus(false, false, waiting, null, null, 0);
        var opened = claim.OpenedAt is not null;
        return new DailyBoxStatus(true, opened, waiting, opened ? claim.CoinsAwarded : null,
            opened ? claim.GemsAwarded : null, claim.StreakAtClaim);
    }
}
