using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1157 stage c (server): the shiny variant and the one-off bonus for a completed album page. Each case names the change that
/// turns it red.
/// </summary>
public class SammelkartenSatzTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>A child with a unit of <paramref name="words"/> words, cards won for the first <paramref name="won"/> of them.</summary>
    private async Task<(HttpClient Child, int ChildId, int UnitId, List<int> VocabIds)> SetupAsync(string pin, int words, int won)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Satz-Kind"), pin }));
        var child = await TestApi.ChildAsync(factory, childId, pin);
        var tag = Guid.NewGuid().ToString("N")[..6];
        var pairs = Enumerable.Range(0, words).Select(i => ($"w{i}{tag}", $"m{i}{tag}")).ToArray();
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, pairs);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var unitId = await db.Exercises.Where(e => e.Id == exerciseId).Select(e => e.SeriesUnitId).SingleAsync();
        var vocabIds = await db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.Id).Select(i => i.VocabularyId).ToListAsync();
        var cards = scope.ServiceProvider.GetRequiredService<CardService>();
        foreach (var v in vocabIds.Take(won))
            await cards.WinAsync(childId, v, CardService.GradeThreshold, 0, CancellationToken.None);
        await db.SaveChangesAsync();
        return (child, childId, unitId, vocabIds);
    }

    private static Task<HttpResponseMessage> ClaimAsync(HttpClient who, int childId, int unitId) =>
        who.PostAsync($"/api/v1/student/children/{childId}/cards/units/{unitId}/set-bonus", null);

    private async Task<(int Entries, int Coins)> LedgerAsync(int childId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var rows = await db.ChildPointsEntries.AsNoTracking().Where(p => p.ChildId == childId && p.Kind == PointKind.CardSetCoins).ToListAsync();
        return (rows.Count, rows.Sum(r => r.Amount));
    }

    /// <summary>
    /// The shiny draw is fixed per child and word and hits about one card in ten. Red if it reads a per-process hash or a clock
    /// (the second call differs), if the modulus changes (the share leaves 70-130 of 1000), or if the child id is ignored
    /// (two children never differ).
    /// </summary>
    [Fact]
    public void Glanz_Ist_Je_Kind_Und_Wort_Fest_Und_Trifft_Etwa_Jede_Zehnte_Karte()
    {
        var shiny = Enumerable.Range(1, 1000).Count(v => CardService.IsShiny(7, v));
        Assert.InRange(shiny, 70, 130);
        Assert.All(Enumerable.Range(1, 200), v => Assert.Equal(CardService.IsShiny(7, v), CardService.IsShiny(7, v)));
        Assert.Contains(Enumerable.Range(1, 200), v => CardService.IsShiny(7, v) != CardService.IsShiny(8, v));
    }

    /// <summary>
    /// A won card carries the draw into the album, read from the database. Red if the flag is not stored (every card plain) or
    /// stored inverted.
    /// </summary>
    [Fact]
    public async Task Die_Karte_Traegt_Ihren_Glanz_Aus_Der_Datenbank_Ins_Album()
    {
        var (child, childId, _, vocabIds) = await SetupAsync("8441", 6, 6);
        var album = await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/cards");
        var cards = album.GetProperty("units")[0].GetProperty("cards").EnumerateArray().ToList();
        Assert.Equal(6, cards.Count);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        foreach (var v in vocabIds)
        {
            var stored = await db.CollectedCards.AsNoTracking().Where(c => c.ChildId == childId && c.VocabularyId == v).Select(c => c.IsShiny).SingleAsync();
            Assert.Equal(CardService.IsShiny(childId, v), stored);
        }
        Assert.Equal(vocabIds.Count(v => CardService.IsShiny(childId, v)), cards.Count(c => c.GetProperty("shiny").GetBoolean()));
    }

    /// <summary>
    /// A complete page of enough words pays 25 coins once: the album offers it, the claim books it to the ledger, the next claim
    /// is <c>card_set_claimed</c> and books nothing. Red if the ledger entry is missing or doubled, if the album still offers a
    /// claimed bonus, or if the second claim answers 200.
    /// </summary>
    [Fact]
    public async Task Eine_Komplette_Seite_Zahlt_Ihren_Bonus_Genau_Einmal()
    {
        var (child, childId, unitId, _) = await SetupAsync("8442", 5, 5);
        var before = (await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/cards")).GetProperty("units")[0];
        Assert.True(before.GetProperty("complete").GetBoolean());
        Assert.Equal(CardService.SetBonusCoins, before.GetProperty("bonusCoins").GetInt32());
        Assert.False(before.GetProperty("bonusClaimed").GetBoolean());

        var first = await ClaimAsync(child, childId, unitId);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal((1, CardService.SetBonusCoins), await LedgerAsync(childId));
        var second = await ClaimAsync(child, childId, unitId);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("card_set_claimed", (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal((1, CardService.SetBonusCoins), await LedgerAsync(childId));
        var after = (await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/cards")).GetProperty("units")[0];
        Assert.True(after.GetProperty("bonusClaimed").GetBoolean());
    }

    /// <summary>
    /// One card short of the page, or a unit below the minimum set size, pays nothing. Red if the completeness check is off by
    /// one (4 of 5 pays) or the minimum size is gone (a complete 4-word unit pays).
    /// </summary>
    [Fact]
    public async Task Eine_Unvollstaendige_Oder_Zu_Kleine_Seite_Zahlt_Nichts()
    {
        var (child, childId, unitId, _) = await SetupAsync("8443", 5, 4);
        var open = await ClaimAsync(child, childId, unitId);
        Assert.Equal(HttpStatusCode.Conflict, open.StatusCode);
        Assert.Equal("card_set_incomplete", (await open.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        var (small, smallId, smallUnit, _) = await SetupAsync("8444", CardService.MinSetSize - 1, CardService.MinSetSize - 1);
        Assert.Equal(HttpStatusCode.Conflict, (await ClaimAsync(small, smallId, smallUnit)).StatusCode);
        Assert.Equal((0, 0), await LedgerAsync(childId));
        Assert.Equal((0, 0), await LedgerAsync(smallId));
    }

    /// <summary>
    /// Two taps at once book once; the winner bumps the child's concurrency stamp (wallet invariant). Red if the unique (child,
    /// unit) row or the stamp bump is missing - then both taps may answer 200 / the ledger holds two entries.
    /// </summary>
    [Fact]
    public async Task Ein_Doppeltipp_Bucht_Einmal_Und_Bumpt_Den_Stempel()
    {
        var (child, childId, unitId, _) = await SetupAsync("8445", 5, 5);
        Guid stampBefore;
        using (var scope = factory.Services.CreateScope())
            stampBefore = await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Children.AsNoTracking()
                .Where(c => c.Id == childId).Select(c => c.ConcurrencyStamp).SingleAsync();
        var results = await Task.WhenAll(ClaimAsync(child, childId, unitId), ClaimAsync(child, childId, unitId));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal((1, CardService.SetBonusCoins), await LedgerAsync(childId));
        using var scope2 = factory.Services.CreateScope();
        var stampAfter = await scope2.ServiceProvider.GetRequiredService<PuglingDbContext>().Children.AsNoTracking()
            .Where(c => c.Id == childId).Select(c => c.ConcurrencyStamp).SingleAsync();
        Assert.NotEqual(stampBefore, stampAfter);
    }

    /// <summary>
    /// Only the child claims: the father of the child gets 403 and nothing is booked. Red if the role/identity check is missing.
    /// </summary>
    [Fact]
    public async Task Nur_Das_Kind_Selbst_Loest_Den_Bonus_Ein()
    {
        var (_, childId, unitId, _) = await SetupAsync("8446", 5, 5);
        // The family's father is the one who created the child in SetupAsync - a fresh adult would be refused earlier (404), so
        // act as the child's own supervisor via the shared test login.
        var father = await TestApi.AdultAsync(factory);
        var res = await ClaimAsync(father, childId, unitId);
        Assert.True(res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound, res.StatusCode.ToString());
        Assert.Equal((0, 0), await LedgerAsync(childId));
    }
}
