using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-594 stage B (streak shield): bought with gems (one ready, one per week), consumed by the first missed duty day of a
/// running streak, and the streak count steps over the covered day. Each case names the change that turns it red.
/// </summary>
public class StreakSchutzTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Wednesday = new(2026, 12, 2);

    private async Task<(HttpClient Child, int ChildId, int PlanId, int PositionId, HttpClient Father)> SetupAsync()
    {
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero));
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Schutz-Kind"), pin = "9544" }));
        var child = await TestApi.ChildAsync(factory, childId, "9544");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        Write(db =>
        {
            var start = Wednesday.AddDays(-2); // Monday
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = start;
            plan.ActivatedAt = start;
            db.PlanPositions.Single(p => p.Id == positionId).CreatedAt = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        });
        return (child, childId, planId, positionId, father);
    }

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private void PassedTest(int planId, int positionId, DateOnly day) => Write(db =>
    {
        var at = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        db.TestAttempts.Add(new TestAttempt
        {
            StudyPlanId = planId,
            PlanPositionId = positionId,
            Day = day,
            StageValue = (int)TestStage.FreeText,
            Graded = true,
            StartedAt = at,
            CompletedAt = at,
            TotalItems = 2,
            CorrectItems = 2,
            ScorePercent = 100,
            Passed = true,
        });
    });

    private void Gems(int childId, int amount) => Write(db => db.ChildPointsEntries.Add(new ChildPointsEntry
    {
        ChildId = childId,
        Amount = amount,
        Kind = PointKind.ManualGems,
        Reason = "Test",
        CreatedAt = DateTime.UtcNow,
    }));

    private async Task<int> StreakAsync(int childId, DateOnly? on = null)
    {
        using var scope = factory.Services.CreateScope();
        var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
        return await progress.ChildStreakAsync(childId, on ?? Wednesday, int.MaxValue, CancellationToken.None);
    }

    /// <summary>
    /// Monday met, Tuesday missed, Wednesday met: without a shield the streak is 1. With a bought shield, the day view of
    /// Wednesday covers Tuesday (once) and the streak is 2. Red if the count does not step over a covered day (1), if the
    /// shield is not consumed (the stored day stays empty), or if it is consumed twice (a second read adds a row change).
    /// </summary>
    [Fact]
    public async Task Gekaufter_Schutz_Deckt_Den_Verpassten_Tag_Und_Die_Serie_Springt_Darueber()
    {
        var (child, childId, planId, positionId, father) = await SetupAsync();
        PassedTest(planId, positionId, Wednesday.AddDays(-2));
        PassedTest(planId, positionId, Wednesday);
        Assert.Equal(1, await StreakAsync(childId));

        Gems(childId, 20);
        var bought = await child.PostAsJsonAsync("/api/v1/student/me/streak-shield/purchase", new { });
        Assert.Equal(HttpStatusCode.OK, bought.StatusCode);
        var state = await bought.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(state.GetProperty("ready").GetBoolean());
        Assert.Equal(5, state.GetProperty("gems").GetInt32());

        // Not consumed before the day view runs.
        Assert.Equal(1, await StreakAsync(childId));
        await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");
        Assert.Equal(2, await StreakAsync(childId));

        var after = await child.GetFromJsonAsync<JsonElement>("/api/v1/student/me/streak-shield");
        Assert.False(after.GetProperty("ready").GetBoolean());
        Assert.Equal("2026-12-01", after.GetProperty("lastCoveredDay").GetString());

        await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");
        Assert.Equal(2, await StreakAsync(childId));

        // The father's overview names the covered day from the day after on - and not on the covered day itself.
        Assert.Equal("2026-12-01", await ShieldDayOnAsync(father, childId, "2026-12-02"));
        Assert.Null(await ShieldDayOnAsync(father, childId, "2026-12-01"));
        Assert.Null(await ShieldDayOnAsync(father, childId, "2026-12-09"));
    }

    private static async Task<string?> ShieldDayOnAsync(HttpClient father, int childId, string date)
    {
        var board = await father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/daily-overview?date={date}");
        var row = board.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == childId);
        return row.GetProperty("shieldCoveredDay").GetString();
    }

    /// <summary>
    /// A shield bought before any streak ran stays ready: Monday and Tuesday are both missed, so no streak runs into Tuesday.
    /// Red if the shield is consumed anyway (an empty record is "saved").
    /// </summary>
    [Fact]
    public async Task Ohne_Laufende_Serie_Bleibt_Der_Schutz_Bereit()
    {
        var (child, childId, planId, positionId, _) = await SetupAsync();
        PassedTest(planId, positionId, Wednesday);
        Gems(childId, 20);
        await child.PostAsJsonAsync("/api/v1/student/me/streak-shield/purchase", new { });

        await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");

        var state = await child.GetFromJsonAsync<JsonElement>("/api/v1/student/me/streak-shield");
        Assert.True(state.GetProperty("ready").GetBoolean());
        Assert.Equal(1, await StreakAsync(childId));
    }

    /// <summary>
    /// The purchase rules: too few gems → 400 and nothing booked; one bought → a second is 409 while it is ready.
    /// Red if the gem check is missing (a debt), if a ready shield does not block, or if the debit is not booked.
    /// </summary>
    [Fact]
    public async Task Kauf_Braucht_Gems_Und_Erlaubt_Nur_Einen_Bereiten()
    {
        var (child, childId, _, _, _) = await SetupAsync();
        var poor = await child.PostAsJsonAsync("/api/v1/student/me/streak-shield/purchase", new { });
        Assert.Equal(HttpStatusCode.BadRequest, poor.StatusCode);

        Gems(childId, 40);
        Assert.Equal(HttpStatusCode.OK, (await child.PostAsJsonAsync("/api/v1/student/me/streak-shield/purchase", new { })).StatusCode);
        var second = await child.PostAsJsonAsync("/api/v1/student/me/streak-shield/purchase", new { });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.Equal([-15], await db.ChildPointsEntries.AsNoTracking()
            .Where(e => e.ChildId == childId && e.Kind == PointKind.StreakShieldPurchase).Select(e => e.Amount).ToListAsync());
        Assert.Equal(1, await db.StreakShields.CountAsync(x => x.ChildId == childId));
    }

    /// <summary>
    /// A used shield never covers a second day: Tuesday is covered, then Thursday is missed with no new shield - the streak
    /// of Friday is 1 (Friday only; Thursday stays a break). Red if the consumption picks a used shield again (the day moves
    /// from Tuesday to Thursday and the count changes).
    /// </summary>
    [Fact]
    public async Task Ein_Verbrauchter_Schutz_Deckt_Keinen_Zweiten_Tag()
    {
        var (child, childId, planId, positionId, _) = await SetupAsync();
        PassedTest(planId, positionId, Wednesday.AddDays(-2));
        PassedTest(planId, positionId, Wednesday);
        Gems(childId, 20);
        await child.PostAsJsonAsync("/api/v1/student/me/streak-shield/purchase", new { });
        await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");
        Assert.Equal(2, await StreakAsync(childId));

        var friday = Wednesday.AddDays(2);
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero));
        PassedTest(planId, positionId, friday);
        await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");

        Assert.Equal(1, await StreakAsync(childId, friday));
        var state = await child.GetFromJsonAsync<JsonElement>("/api/v1/student/me/streak-shield");
        Assert.Equal("2026-12-01", state.GetProperty("lastCoveredDay").GetString());
    }
}
