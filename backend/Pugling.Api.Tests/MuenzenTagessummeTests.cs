using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1032: the child's start page carries the coins of the day as one sum (<c>coinsToday</c>), the same number as the father's
/// daily overview - earned coins only, today only.
/// </summary>
public class MuenzenTagessummeTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>
    /// Today's earned entries (5 base + 2 base) count 7; a gift (10), a fine booked positive (3), a gem entry (4) and
    /// yesterday's base entry (20) do not. Red if the sum takes every positive entry (24), forgets the day cut (27) or the field
    /// is missing (0); the overview must agree.
    /// </summary>
    [Fact]
    public async Task Tagessumme_Zaehlt_Nur_Heute_Verdiente_Muenzen_Wie_Die_Vaterliste()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Summe-Kind"), pin = "9542" }));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
            void Book(int amount, PointKind kind, DateTime at) =>
                db.ChildPointsEntries.Add(new ChildPointsEntry { ChildId = childId, Amount = amount, Kind = kind, CreatedAt = at });
            Book(5, PointKind.Base, now);
            Book(2, PointKind.Base, now);
            Book(10, PointKind.Manual, now);
            Book(3, PointKind.GoalPenalty, now);
            Book(4, PointKind.Combo, now);
            Book(20, PointKind.Base, now.AddDays(-1));
            db.SaveChanges();
        }

        var today = await father.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");
        Assert.Equal(7, today.GetProperty("coinsToday").GetInt32());
        var overview = await father.GetFromJsonAsync<JsonElement>("/api/v1/supervisor/children/daily-overview");
        var row = overview.GetProperty("children").EnumerateArray().First(c => c.GetProperty("childId").GetInt32() == childId);
        Assert.Equal(7, row.GetProperty("coinsToday").GetInt32());
    }
}
