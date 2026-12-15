using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The loot of one round (B-1154): what a practice round or a test attempt brought the child, read from the ledger
/// credits stamped with the round (<see cref="LedgerRunStamp"/>) plus the chest and streak frozen at its first close.
/// Reads only - the wallet invariant is untouched.
/// </summary>
public class LootService(PuglingDbContext db, PositionProgressService progress, WalletService wallet)
{
    /// <summary>Has the child's chest of <paramref name="day"/> been earned (waiting or opened)?</summary>
    public Task<bool> ChestEarnedAsync(int childId, DateOnly day, CancellationToken ct) =>
        db.DailyBoxClaims.AnyAsync(c => c.ChildId == childId && c.Day == day, ct);

    /// <summary>
    /// The streak carried into <paramref name="day"/> and the streak including it. The day counts only once its duty is
    /// done (<see cref="PositionProgressService.ChildStreakAsync"/>), so "after" is 0 while it is open; "before" walks from
    /// the day before, which the open day cannot break. Unbounded like the start page's streak, so both show the same number.
    /// </summary>
    public async Task<(int Before, int After)> StreaksAsync(int childId, DateOnly day, CancellationToken ct) =>
        (await progress.ChildStreakAsync(childId, day.AddDays(-1), int.MaxValue, ct),
            await progress.ChildStreakAsync(childId, day, int.MaxValue, ct));

    /// <summary>
    /// The loot of a practice round: its stamped credits, the chest it earned (frozen on the round, because the box is
    /// idempotent) and the streak as the caller just computed it - streaks are read again at every close, never stored.
    /// </summary>
    public Task<LootSummary> OfPracticeAsync(PracticeSession session, int childId, bool chestEarned, (int Before, int After) streak,
        CancellationToken ct) =>
        SummaryAsync(db.ChildPointsEntries.Where(e => e.PracticeSessionId == session.Id), childId, session.Day,
            chestEarned, streak.Before, streak.After, session.Id, ct);

    /// <summary>
    /// The loot of a test attempt: its stamped credits, the chest this submit earned and the streak just computed. An
    /// attempt completes once, so nothing of this is stored.
    /// </summary>
    public Task<LootSummary> OfTestAsync(TestAttempt attempt, int childId, bool chestEarned, (int Before, int After) streak,
        CancellationToken ct) =>
        SummaryAsync(db.ChildPointsEntries.Where(e => e.TestAttemptId == attempt.Id), childId, attempt.Day,
            chestEarned, streak.Before, streak.After, null, ct);

    private async Task<LootSummary> SummaryAsync(IQueryable<ChildPointsEntry> credits, int childId, DateOnly day,
        bool chestEarned, int streakBefore, int streakAfter, int? sessionId, CancellationToken ct)
    {
        // Credits only, also where a later correction stamped something else: the loot shows no deductions (decision 6).
        var sums = await credits.AsNoTracking()
            .Where(e => e.ChildId == childId && e.Amount > 0)
            .GroupBy(e => e.Kind)
            .Select(g => new { Kind = g.Key, Amount = g.Sum(e => e.Amount) })
            .ToListAsync(ct);
        var lines = sums.OrderBy(s => s.Kind).Select(s => new LootLine(s.Kind, PointKindCurrency.Of(s.Kind), s.Amount)).ToList();
        var coins = lines.Where(l => l.Currency == Currency.Coins).Sum(l => l.Amount);
        var gems = lines.Where(l => l.Currency == Currency.Gems).Sum(l => l.Amount);
        var coinsToday = (await wallet.EarnedCoinsByDayAsync(childId, day, day, ct)).GetValueOrDefault(day);
        // B-779: the round's mini chests in the order they fell; the rarity is redrawn from the same seed that paid them.
        var chests = new List<MiniChestLoot>();
        if (sessionId is { } sid)
        {
            var paid = await credits.AsNoTracking().Where(e => e.ChildId == childId && e.Kind == PointKind.MiniChest)
                .OrderBy(e => e.Id).Select(e => e.Amount).ToListAsync(ct);
            for (var i = 0; i < paid.Count; i++)
            {
                var rarity = MiniChest.RarityOf(sid, (i + 1) * MiniChest.EveryHits);
                chests.Add(new MiniChestLoot(rarity, paid[i], rarity == MiniChestRarity.Epic ? 1 : 0));
            }
        }
        return new LootSummary(coins, gems, lines, chestEarned, await GoalsToChestAsync(childId, day, ct), streakBefore, streakAfter,
            coinsToday, chests);
    }

    // The gap to the chest, read live: an earned chest (here or earlier that day) leaves nothing to announce.
    private async Task<int> GoalsToChestAsync(int childId, DateOnly day, CancellationToken ct)
    {
        if (await ChestEarnedAsync(childId, day, ct)) return 0;
        var rollup = await progress.ComputeChildDayAsync(childId, day, ct);
        return rollup.RewardsUnlocked || rollup.RewardGoalsTotal == 0 ? 0 : Math.Max(0, rollup.RewardGoalsNeeded - rollup.RewardGoalsMet);
    }
}
