using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-779: every tenth right answer of a round pays a mini chest instead of its fixed base, with the same expected value; the draw
/// is a function of the round and the count, and the round's loot names the chests. Each case names the change that turns it red.
/// </summary>
public class MiniKisteTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>
    /// The expected value of a chest equals the base it replaces (0.7 x 0.5 + 0.25 x 1.5 + 0.05 x 5.5 = 1) for even and odd bases,
    /// measured over 40,000 seeded rounds, and the epic chest alone adds a gem. Red if a tier multiplier or its odds change
    /// (the mean leaves the base by more than 2 %), if the rounding rounds always the same way (an odd base drifts by half a
    /// coin), or if a chest of another rarity carries a gem.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(7)]
    public void Die_Kiste_Hat_Den_Erwartungswert_Der_Ersetzten_Basis(int baseCoins)
    {
        double sum = 0;
        const int rounds = 40_000;
        for (var session = 1; session <= rounds; session++)
        {
            var (rarity, coins, gems) = MiniChest.Draw(session, 10, baseCoins);
            sum += coins;
            Assert.Equal(rarity == MiniChestRarity.Epic ? 1 : 0, gems);
            Assert.Equal(rarity, MiniChest.RarityOf(session, 10));
        }
        Assert.InRange(sum / rounds, baseCoins * 0.98, baseCoins * 1.02);
    }

    /// <summary>
    /// The chest falls at multiples of ten only, and the same round and count always draw the same chest - sending an answer
    /// again cannot re-roll. Red if it falls at 0 or 9 or 11, or if the seed uses anything that changes between calls.
    /// </summary>
    [Fact]
    public void Die_Kiste_Faellt_Bei_Zehn_Und_Die_Ziehung_Ist_Fest()
    {
        Assert.Equal([10, 20], Enumerable.Range(0, 25).Where(MiniChest.Falls));
        Assert.Equal(MiniChest.Draw(77, 10, 6), MiniChest.Draw(77, 10, 6));
        Assert.True(Enumerable.Range(1, 30).Select(s => MiniChest.Draw(s, 10, 6)).ToHashSet().Count > 1);
    }

    /// <summary>
    /// Ten right answers in one round (an exercise holds at most ten words): the tenth pays a chest instead of a base (nine base rows, one chest row), a repeated
    /// answer pays nothing more, the chest equals the seeded draw for the base it replaced, and the end of the round names
    /// it with its rarity. Red if the base is paid as well (ten base rows), if the count does not reach the tenth (no
    /// chest), if a resend books again, or if the loot carries no chest list.
    /// </summary>
    [Fact]
    public async Task Die_Zehnte_Richtige_Antwort_Zahlt_Eine_Kiste_Statt_Der_Basis()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Kisten-Kind"), pin = "8421" }));
        var child = await TestApi.ChildAsync(factory, childId, "8421");
        var words = Enumerable.Range(0, 10).Select(i => ($"word{i}", $"wort{i}")).ToArray();
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var hits = 0;
        for (var i = 0; i < 10; i++)
        {
            var res = await TestApi.PositionReviewAsync(child, planId, positionId, sid, i, givenAnswer: $"word{i}");
            Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
            if ((await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("wasCorrect").GetBoolean()) hits++;
        }
        Assert.Equal(10, hits);

        List<ChildPointsEntry> Rows(PointKind kind)
        {
            using var scope = factory.Services.CreateScope();
            return [.. scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildPointsEntries
                .Where(e => e.ChildId == childId && e.Kind == kind)];
        }
        var bases = Rows(PointKind.Base);
        Assert.Equal(9, bases.Count);
        var chests = Rows(PointKind.MiniChest);
        var chest = Assert.Single(chests);
        // The replaced base is the one every other answer paid (one position, one time of day).
        var expected = MiniChest.Draw(sid, 10, bases.Select(b => b.Amount).Distinct().Single());
        Assert.Equal(expected.Coins, chest.Amount);
        Assert.Equal(expected.Gems, Rows(PointKind.MiniChestGems).Sum(e => e.Amount));

        // A repeated answer (the card was scored today already) books nothing more.
        await TestApi.PositionReviewAsync(child, planId, positionId, sid, 9, givenAnswer: "word9");
        Assert.Single(Rows(PointKind.MiniChest));

        var end = await child.PostAsJsonAsync($"{TestApi.PracticeBase(planId, positionId)}/{sid}/end", new { });
        var loot = (await end.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("loot");
        var listed = Assert.Single(loot.GetProperty("chests").EnumerateArray());
        Assert.Equal(chest.Amount, listed.GetProperty("coins").GetInt32());
        Assert.Equal(expected.Rarity.ToString(), listed.GetProperty("rarity").GetString());
    }
}
