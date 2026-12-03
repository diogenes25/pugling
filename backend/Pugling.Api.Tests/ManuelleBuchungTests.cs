using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1302: the father takes coins from a child straight away (<c>POST children/{id}/points</c> with a negative amount).
/// The endpoint holds the typo guard (-1000..1000, never 0), requires a reason for a deduction (the child reads it
/// in its history), allows debt like the penalty does and bumps the wallet's serialization point.
/// </summary>
public class ManuelleBuchungTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static string PointsUrl(int childId) => $"/api/v1/supervisor/children/{childId}/points";

    private async Task<(HttpClient Father, int ChildId, string Pin)> FreshChildAsync(string pin)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Einzug"), pin }));
        return (father, childId, pin);
    }

    private T WithDb<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Einzug_Senkt_Den_Saldo_Auch_Unter_Null_Und_Steht_Mit_Grund_Im_Verlauf_Des_Kindes()
    {
        var (father, childId, pin) = await FreshChildAsync("5801");
        await TestApi.GiftCoinsAsync(father, childId, 20);

        var res = await father.PostAsJsonAsync(PointsUrl(childId), new { amount = -50, reason = "Handy ohne Freigabe" });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var child = await TestApi.ChildAsync(factory, childId, pin);
        Assert.Equal(-30, (await JsonAsync(await child.GetAsync("/api/v1/student/me/points"))).GetProperty("coins").GetInt32());

        var entries = await JsonAsync(await child.GetAsync("/api/v1/student/me/points/entries"));
        var deduction = Assert.Single(entries.EnumerateArray(), e => e.GetProperty("amount").GetInt32() == -50);
        Assert.Equal("Manual", deduction.GetProperty("kind").GetString());
        Assert.Equal("Handy ohne Freigabe", deduction.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Einzug_Von_Gems_Bucht_Die_Gem_Waehrung_Und_Laesst_Die_Muenzen_Stehen()
    {
        var (father, childId, pin) = await FreshChildAsync("5802");
        await TestApi.GiftCoinsAsync(father, childId, 40);
        (await father.PostAsJsonAsync(PointsUrl(childId), new { amount = 30, reason = "Gems", currency = "Gems" })).EnsureSuccessStatusCode();

        (await father.PostAsJsonAsync(PointsUrl(childId), new { amount = -10, reason = "Zu lange gespielt", currency = "Gems" }))
            .EnsureSuccessStatusCode();

        var wallet = await JsonAsync(await (await TestApi.ChildAsync(factory, childId, pin)).GetAsync("/api/v1/student/me/points"));
        Assert.Equal(20, wallet.GetProperty("gems").GetInt32());
        Assert.Equal(40, wallet.GetProperty("coins").GetInt32());
    }

    [Theory]
    [InlineData(0, "Coins", HttpStatusCode.BadRequest)]
    [InlineData(1001, "Coins", HttpStatusCode.BadRequest)]
    [InlineData(-1001, "Coins", HttpStatusCode.BadRequest)]
    // Red when the bound is taken through Math.Abs: it throws on this value and the answer is 500.
    [InlineData(int.MinValue, "Coins", HttpStatusCode.BadRequest)]
    [InlineData(1000, "Coins", HttpStatusCode.Created)]
    [InlineData(-1000, "Coins", HttpStatusCode.Created)]
    [InlineData(0, "Gems", HttpStatusCode.BadRequest)]
    [InlineData(1001, "Gems", HttpStatusCode.BadRequest)]
    [InlineData(-1001, "Gems", HttpStatusCode.BadRequest)]
    [InlineData(1000, "Gems", HttpStatusCode.Created)]
    [InlineData(-1000, "Gems", HttpStatusCode.Created)]
    public async Task Betrag_Haelt_Die_Grenze_Fuer_Beide_Richtungen_Und_Beide_Waehrungen(int amount, string currency, HttpStatusCode expected)
    {
        var (father, childId, _) = await FreshChildAsync("5803");

        var res = await father.PostAsJsonAsync(PointsUrl(childId), new { amount, reason = "Grund", currency });

        Assert.Equal(expected, res.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            var problem = await res.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("validation_error", problem.GetProperty("code").GetString());
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Einzug_Ohne_Grund_Wird_Abgewiesen_Und_Bucht_Nichts(string? reason)
    {
        var (father, childId, pin) = await FreshChildAsync("5804");

        var res = await father.PostAsJsonAsync(PointsUrl(childId), new { amount = -5, reason });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("validation_error", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        var wallet = await JsonAsync(await (await TestApi.ChildAsync(factory, childId, pin)).GetAsync("/api/v1/student/me/points"));
        Assert.Equal(0, wallet.GetProperty("coins").GetInt32());
    }

    [Fact]
    public async Task Geschenk_Mit_Leerem_Grund_Bleibt_Erlaubt()
    {
        var (father, childId, _) = await FreshChildAsync("5805");

        // The field itself stays required by the contract (a missing `reason` is a 400 from model binding, not from the
        // deduction rule); only a deduction may not carry it empty.
        var res = await father.PostAsJsonAsync(PointsUrl(childId), new { amount = 5, reason = "" });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }

    [Fact]
    public async Task Eine_Buchung_Hebt_Den_ConcurrencyStamp_Des_Kindes()
    {
        var (father, childId, _) = await FreshChildAsync("5806");
        var before = WithDb(db => db.Children.Where(c => c.Id == childId).Select(c => c.ConcurrencyStamp).Single());

        (await father.PostAsJsonAsync(PointsUrl(childId), new { amount = -5, reason = "Stamp" })).EnsureSuccessStatusCode();

        Assert.NotEqual(before, WithDb(db => db.Children.Where(c => c.Id == childId).Select(c => c.ConcurrencyStamp).Single()));
    }

    [Fact]
    public async Task Fremdes_Kind_Liefert_404_Und_Bucht_Nichts()
    {
        var other = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = "Fremder Papa", pin = "5807" }));
        var stranger = await TestApi.AdultAsync(factory, other, "5807");
        var seededChildEntries = WithDb(db => db.ChildPointsEntries.Count(p => p.ChildId == 1));

        var res = await stranger.PostAsJsonAsync(PointsUrl(1), new { amount = -5, reason = "Fremd" });

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal(seededChildEntries, WithDb(db => db.ChildPointsEntries.Count(p => p.ChildId == 1)));
    }

    [Fact]
    public async Task Geschenk_Und_Einzug_Zaehlen_Nicht_Als_Verdient()
    {
        var (father, childId, pin) = await FreshChildAsync("5808");
        (await father.PostAsJsonAsync(PointsUrl(childId), new { amount = 100, reason = "Taschengeld" })).EnsureSuccessStatusCode();
        (await father.PostAsJsonAsync(PointsUrl(childId), new { amount = -30, reason = "Handy ohne Freigabe" })).EnsureSuccessStatusCode();

        var week = await JsonAsync(await (await TestApi.ChildAsync(factory, childId, pin)).GetAsync("/api/v1/student/me/points/week"));

        Assert.Equal(0, week.GetProperty("thisWeek").GetInt32());
    }
}
