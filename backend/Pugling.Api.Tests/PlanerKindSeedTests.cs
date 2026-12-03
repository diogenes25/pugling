using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Auth;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// The host of <see cref="PlanerKindSeedTests"/>: the seed with the browser tests' planner family switched on, started at
/// 4 a.m. on Monday 2026-11-30 (UTC suite) - before the planner's ready hour, so a plan only exists if the seam makes it.
/// </summary>
public sealed class PlanerKindWebAppFactory : PuglingWebAppFactoryBase
{
    /// <summary>Freezes the clock before the host starts: the seed runs at startup.</summary>
    public PlanerKindWebAppFactory() => Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 4, 0, 0, TimeSpan.Zero));

    /// <inheritdoc />
    protected override string EnvironmentName => "Development";

    /// <inheritdoc />
    protected override void ConfigureFactory(IWebHostBuilder builder)
    {
        builder.UseSetting("RateLimiting:LoginEnabled", "false");
        builder.UseSetting("Seed:PlannerChild", "true");
    }
}

/// <summary>
/// B-1301: the test seam that gives the browser tests an enforced day plan with tasks - unreachable through the API, because the
/// cutoff day deletes every plan of the child before it makes today's. Each case names the change that turns it red.
/// </summary>
public class PlanerKindSeedTests(PlanerKindWebAppFactory factory) : IClassFixture<PlanerKindWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    /// <summary>
    /// AK 1: the planner family's supervisor (adult 4 - the id the spec signs in with) sees its child enforced since today, and
    /// today's enforced plan holds at least two tasks with a reason, although it is 4 a.m. Red if the seam is not called, the
    /// child is not switched to enforced, or the plan is left to the ready hour (EnsureTodayAsync instead of the switch's call).
    /// </summary>
    [Fact]
    public async Task Planer_Kind_hat_heute_einen_scharfen_Plan_mit_Aufgaben()
    {
        var father = await TestApi.AdultAsync(factory, id: 4, pin: PlannerChildSeed.AdultPin);
        var children = await father.GetFromJsonAsync<JsonElement>("/api/v1/supervisor/children");
        var child = children.EnumerateArray().Single(c => c.GetProperty("name").GetString() == PlannerChildSeed.ChildName);
        Assert.Equal("Enforced", child.GetProperty("plannerMode").GetString());
        Assert.Equal("2026-11-30", child.GetProperty("plannerSince").GetString());

        var childId = child.GetProperty("id").GetInt32();
        var plans = await father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/{childId}/daily-plans");
        var today = plans.EnumerateArray().Single(p => p.GetProperty("day").GetString() == "2026-11-30");
        Assert.Equal("Enforced", today.GetProperty("mode").GetString());
        var tasks = today.GetProperty("tasks").EnumerateArray().ToList();
        Assert.True(tasks.Count >= 2, today.ToString());
        Assert.All(tasks, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.GetProperty("reason").GetString()));
            Assert.True(t.GetProperty("strikable").GetBoolean());
        });

        // The child signs in with the seeded PIN and its day names the tasks' reasons (B-1206) - the path the spec reads.
        var kind = await TestApi.ChildAsync(factory, childId, PlannerChildSeed.ChildPin);
        var day = await kind.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");
        var reasons = day.GetProperty("positions").EnumerateArray()
            .Count(p => p.TryGetProperty("taskReason", out var r) && r.ValueKind == JsonValueKind.String);
        Assert.Equal(tasks.Count, reasons);
    }

    /// <summary>
    /// AK 3: a second run of the seam on the same database adds nothing - the seam itself, not a host restart (the rest of the seed
    /// has its own idempotency). Red if the seam loses its anchor: the second family then fails on the unique e-mail of its adult.
    /// </summary>
    [Fact]
    public async Task Zweiter_Start_legt_nichts_doppelt_an()
    {
        _ = factory.CreateClient();
        int Count(PuglingDbContext db) => db.Adults.Count(a => a.Email == PlannerChildSeed.AdultEmail)
            + db.Children.Count(c => c.Name == PlannerChildSeed.ChildName) + db.DailyPlans.Count();
        int before;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            before = Count(db);
            await PlannerChildSeed.RunAsync(db, scope.ServiceProvider.GetRequiredService<AccountService>(),
                scope.ServiceProvider.GetRequiredService<ExerciseItemService>(),
                scope.ServiceProvider.GetRequiredService<LearningDay>(),
                scope.ServiceProvider.GetRequiredService<DailyPlanner>(), CancellationToken.None);
        }
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(before, Count(scope.ServiceProvider.GetRequiredService<PuglingDbContext>()));
        Assert.True(before >= 3, $"{before}");
    }
}

/// <summary>
/// AK 2: without <c>Seed:PlannerChild</c> - the default, also in Development - the seed makes no planner family. Red if the seam
/// runs without its switch (it would put an enforced child into every developer's and every copy's start state).
/// </summary>
public class PlanerKindSeedAusTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>See the class.</summary>
    [Fact]
    public async Task Ohne_Schalter_entsteht_keine_Planer_Familie()
    {
        _ = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.True(await db.Adults.AnyAsync(a => a.Email == "papa@example.com"), "the seed must have run at all");
        Assert.False(await db.Adults.AnyAsync(a => a.Email == PlannerChildSeed.AdultEmail));
        Assert.False(await db.Children.AnyAsync(c => c.Name == PlannerChildSeed.ChildName));
    }
}
