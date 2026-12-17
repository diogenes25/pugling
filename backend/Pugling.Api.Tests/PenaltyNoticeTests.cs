using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1692: the son's start page lists the penalties booked since he last confirmed them, with their sum, until he
/// confirms. Ledger entries are written directly: the notice reads the ledger, so how a penalty was booked does not
/// matter here (the booking paths have their own tests). Each case works on its own fresh child.
/// </summary>
public class PenaltyNoticeTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Notice = "/api/v1/student/me/penalty-notice";
    private const string Seen = "/api/v1/student/me/penalty-notice/seen";

    private async Task<(int Id, HttpClient Client, HttpClient Father)> KidAsync(string pin)
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Malusskind"), pin }));
        return (id, await TestApi.ChildAsync(factory, id, pin), father);
    }

    private int Book(int childId, int amount, PointKind kind, string reason)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var entry = new ChildPointsEntry { ChildId = childId, Amount = amount, Kind = kind, Reason = reason };
        db.ChildPointsEntries.Add(entry);
        db.SaveChanges();
        return entry.Id;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client)
    {
        var res = await client.GetAsync(Notice);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static int[] Ids(JsonElement notice) =>
        [.. notice.GetProperty("entries").EnumerateArray().Select(e => e.GetProperty("id").GetInt32())];

    /// <summary>
    /// AK 1: only the child's own penalties show, oldest first, with their sum and the newest id. A reward, a manual
    /// withdrawal by the father, a refunded penalty (a positive entry of the same kind, B-768) and another child's penalty
    /// stay out. Red when the kind filter, the sign filter, the child filter or the sum is missing.
    /// </summary>
    [Fact]
    public async Task Zeigt_Nur_Eigene_Malusse_Mit_Summe()
    {
        var kid = await KidAsync("4911");
        var other = await KidAsync("4912");
        Assert.Empty(Ids(await GetAsync(kid.Client)));

        var a = Book(kid.Id, -20, PointKind.GoalPenalty, "[Englisch] Tagesziel vom Mi 9.12. gerissen");
        Book(kid.Id, 20, PointKind.Goal, "Tagesziel erreicht");
        Book(kid.Id, -50, PointKind.Manual, "Handyzeit");
        Book(other.Id, -20, PointKind.GoalPenalty, "fremd");
        Book(kid.Id, 5, PointKind.GoalPenalty, "Malus zurückgenommen");
        var b = Book(kid.Id, -2, PointKind.GoalPenalty, "[Hausaufgabe] nicht abgegeben");

        var notice = await GetAsync(kid.Client);
        Assert.Equal([a, b], Ids(notice));
        Assert.Equal(-22, notice.GetProperty("total").GetInt32());
        Assert.Equal(b, notice.GetProperty("upToEntryId").GetInt32());
        Assert.Equal("[Englisch] Tagesziel vom Mi 9.12. gerissen",
            notice.GetProperty("entries")[0].GetProperty("reason").GetString());
    }

    /// <summary>
    /// AK 2 and AK 3: confirming up to the shown id empties the notice; a penalty booked after the page loaded (a higher
    /// id) stays in it even when the client confirms a larger id, because the marker stops at the newest own penalty at or
    /// below the sent id. Red when the confirmation stores the sent id as is or ignores it.
    /// </summary>
    [Fact]
    public async Task Bestaetigen_Leert_Aber_Spaetere_Bleiben()
    {
        var kid = await KidAsync("4921");
        var a = Book(kid.Id, -20, PointKind.GoalPenalty, "eins");
        var shown = (await GetAsync(kid.Client)).GetProperty("upToEntryId").GetInt32();
        Assert.Equal(a, shown);

        var later = Book(kid.Id, -20, PointKind.GoalPenalty, "zwei");
        Assert.Equal(HttpStatusCode.NoContent, (await kid.Client.PostAsJsonAsync(Seen, new { upToEntryId = shown })).StatusCode);
        Assert.Equal([later], Ids(await GetAsync(kid.Client)));

        // An id beyond the child's own entries confirms nothing more than what exists at or below it.
        var other = await KidAsync("4922");
        var foreign = Book(other.Id, -20, PointKind.GoalPenalty, "fremd");
        var third = Book(kid.Id, -20, PointKind.GoalPenalty, "drei");
        Assert.True(third > foreign);
        (await kid.Client.PostAsJsonAsync(Seen, new { upToEntryId = foreign })).EnsureSuccessStatusCode();
        Assert.Equal([third], Ids(await GetAsync(kid.Client)));
    }

    /// <summary>
    /// AK 4: the marker never moves back - confirming an older id after a newer one leaves the notice empty. Red when the
    /// update drops its "only forward" condition.
    /// </summary>
    [Fact]
    public async Task Marke_Geht_Nie_Zurueck()
    {
        var kid = await KidAsync("4931");
        var a = Book(kid.Id, -20, PointKind.GoalPenalty, "eins");
        var b = Book(kid.Id, -20, PointKind.GoalPenalty, "zwei");
        (await kid.Client.PostAsJsonAsync(Seen, new { upToEntryId = b })).EnsureSuccessStatusCode();
        (await kid.Client.PostAsJsonAsync(Seen, new { upToEntryId = a })).EnsureSuccessStatusCode();
        Assert.Empty(Ids(await GetAsync(kid.Client)));
    }

    /// <summary>
    /// AK 5: confirming does not touch the wallet's concurrency stamp (a purchase racing the confirmation must not
    /// fail on it) and the notice belongs to the child alone - a supervisor token gets 403 on both routes. Red when the
    /// confirmation saves the tracked child or the role gate is missing.
    /// </summary>
    [Fact]
    public async Task Bestaetigen_Laesst_Stempel_Und_Nur_Das_Kind_Darf()
    {
        var kid = await KidAsync("4941");
        var a = Book(kid.Id, -20, PointKind.GoalPenalty, "eins");
        var before = Stamp(kid.Id);
        (await kid.Client.PostAsJsonAsync(Seen, new { upToEntryId = a })).EnsureSuccessStatusCode();
        Assert.Equal(before, Stamp(kid.Id));

        Assert.Equal(HttpStatusCode.Forbidden, (await kid.Father.GetAsync(Notice)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await kid.Father.PostAsJsonAsync(Seen, new { upToEntryId = a })).StatusCode);
    }

    private Guid Stamp(int childId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Children.Single(c => c.Id == childId).ConcurrencyStamp;
    }

    /// <summary>
    /// B-5206: the day-praise route answers a child without any duty day with 204 and the father with 403 (the route is the
    /// child's own). Red if the route is missing (404) or lets the supervisor in.
    /// </summary>
    [Fact]
    public async Task Tageslob_Ohne_Pflichttag_Ist_204_Und_Nur_Fuers_Kind()
    {
        var kid = await KidAsync("4913");

        Assert.Equal(HttpStatusCode.NoContent, (await kid.Client.GetAsync("/api/v1/student/me/day-praise")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await kid.Father.GetAsync("/api/v1/student/me/day-praise")).StatusCode);
    }
}
