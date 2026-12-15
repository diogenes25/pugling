namespace Pugling.Contracts.Student;

/// <summary>
/// What one round brought the child (B-1154), summed by the server from the ledger credits booked under this round -
/// never from a time window and never recounted by the client. <paramref name="Coins"/> and <paramref name="Gems"/> are
/// the totals per currency, <paramref name="Lines"/> the same credits per kind (base, combo, speed, goal, mission, award
/// ...). Deductions are not part of a round's loot.
/// <para>
/// <paramref name="ChestEarned"/>: closing this round earned the day's reward chest - announced, not opened (the child
/// opens it on the start page). <paramref name="GoalsToChest"/>: reward goals still missing today before the chest opens;
/// 0 once it is earned or when the day has no reward goals. <paramref name="StreakBefore"/> is the streak carried into
/// the round's day, <paramref name="StreakAfter"/> the streak including that day (0 while the day's duty is still open);
/// both frozen at the round's first close, so a second close reports the same loot.
/// <paramref name="CoinsToday"/> (B-1032) is the day's earned-coin sum of the round's day - read live, the same number as
/// <c>TodayResponse.CoinsToday</c> - so the round end shows what the day brought, not only this round.
/// </para>
/// </summary>
public record LootSummary(int Coins, int Gems, IReadOnlyList<LootLine> Lines, bool ChestEarned, int GoalsToChest,
    int StreakBefore, int StreakAfter, int CoinsToday);

/// <summary>
/// One kind of credit in a round's loot (B-1154): the sum of its ledger entries under the round, with the currency the
/// kind counts toward - so a client never keeps its own copy of that mapping.
/// </summary>
public record LootLine(PointKind Kind, Currency Currency, int Amount);
