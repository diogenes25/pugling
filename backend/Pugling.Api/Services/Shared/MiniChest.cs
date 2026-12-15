namespace Pugling.Api.Services.Shared;

/// <summary>
/// The mini chest of a round (B-779): every <see cref="EveryHits"/>th right answer pays a draw instead of its fixed base. The draw
/// has the same expected value as the base it replaces (0.7 x 0.5 + 0.25 x 1.5 + 0.05 x 5.5 = 1), so the economy per learning
/// minute does not rise. It is a pure function of the round and the hit count - sending an answer again cannot re-roll - and
/// uses <see cref="Random"/> with an explicit seed, never <c>GetHashCode</c>, which differs per process.
/// </summary>
public static class MiniChest
{
    /// <summary>The right answers of a round between two chests.</summary>
    public const int EveryHits = 10;

    /// <summary>Does the <paramref name="hit"/>th right answer of a round open a chest?</summary>
    public static bool Falls(int hit) => hit > 0 && hit % EveryHits == 0;

    /// <summary>The rarity of the chest that fell at <paramref name="hit"/> of round <paramref name="sessionId"/>.</summary>
    public static MiniChestRarity RarityOf(int sessionId, int hit)
    {
        var roll = Seeded(sessionId, hit).Next(100);
        return roll < 70 ? MiniChestRarity.Common : roll < 95 ? MiniChestRarity.Rare : MiniChestRarity.Epic;
    }

    /// <summary>
    /// What the chest pays for a replaced base of <paramref name="baseCoins"/>: the base times 0.5 / 1.5 / 5.5, rounded up or
    /// down at random with the remainder as odds, so the expected value stays exact for any base. Epic adds one gem.
    /// </summary>
    public static (MiniChestRarity Rarity, int Coins, int Gems) Draw(int sessionId, int hit, int baseCoins)
    {
        var rng = Seeded(sessionId, hit);
        var roll = rng.Next(100);
        var rarity = roll < 70 ? MiniChestRarity.Common : roll < 95 ? MiniChestRarity.Rare : MiniChestRarity.Epic;
        var tenths = rarity switch { MiniChestRarity.Common => 5, MiniChestRarity.Rare => 15, _ => 55 };
        var scaled = baseCoins * tenths;
        var coins = scaled / 10 + (scaled % 10 > rng.Next(10) ? 1 : 0);
        return (rarity, coins, rarity == MiniChestRarity.Epic ? 1 : 0);
    }

    private static Random Seeded(int sessionId, int hit) => new(unchecked(sessionId * 100_003 + hit));
}
