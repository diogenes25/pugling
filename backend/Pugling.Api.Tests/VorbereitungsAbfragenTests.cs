using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1575: the class-test list and the login reconcile do not grow with a school year of tests. The list shares the plan
/// lookups over its rows; the reconcile leaves ended preparation positions in the database unless a started test could
/// reopen them. Measured with <see cref="CommandCounter"/>; behaviour is held by the prep duty's own tests.
/// </summary>
public class VorbereitungsAbfragenTests : IClassFixture<CommandCountingWebAppFactory>
{
    private readonly CommandCountingWebAppFactory factory;

    /// <summary>A Monday, 10:00 UTC.</summary>
    private static readonly DateTimeOffset Start = new(2030, 3, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly D = DateOnly.FromDateTime(Start.UtcDateTime);

    public VorbereitungsAbfragenTests(CommandCountingWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(Start);
    }

    private sealed record Kind(HttpClient Father, int ChildId, string Pin, int SubjectId, int PlanId);

    private async Task<Kind> KindAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "4" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Abfragen-Kind"), pin }));
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Plan", subjectId, durationDays = 30 }));
        return new Kind(father, childId, pin, subjectId, planId);
    }

    private async Task<int> VokabelnAsync(HttpClient father)
    {
        var id = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de",
            [.. Enumerable.Range(1, 3).Select(i => ($"word{i}-{Guid.NewGuid():N}"[..14], $"Wort{i}"))]);
        Db(db => db.Exercises.Single(e => e.Id == id).DefaultUseLeitner = true);
        return id;
    }

    private async Task<int> ArbeitAsync(Kind k, DateOnly date, int[] exerciseIds)
    {
        var res = await k.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = k.ChildId,
            title = "Vokabeltest",
            scheduledDate = date.ToString("yyyy-MM-dd"),
            subjectId = k.SubjectId,
            exerciseIds,
        });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
    }

    private void Db(Action<PuglingDbContext> act)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        act(db);
        db.SaveChanges();
    }

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>The commands one call costs, counted alone.</summary>
    private async Task<IReadOnlyList<string>> MessenAsync(Func<Task> call)
    {
        factory.Counter.Reset();
        factory.Counter.Enabled = true;
        try { await call(); }
        finally { factory.Counter.Enabled = false; }
        return factory.Counter.Commands;
    }

    private static int PlanLookups(IReadOnlyList<string> commands) =>
        commands.Count(c => c.Contains("FROM \"StudyPlans\"", StringComparison.Ordinal)
            && c.Contains("\"Active\"", StringComparison.Ordinal));

    // AK 2. Four planned tests of one subject read the subject's active plan once, not four times. Red when the rows stop
    // sharing the lookup (each row reads its own).
    [Fact]
    public async Task Liste_Liest_Den_Plan_Eines_Fachs_Einmal()
    {
        var k = await KindAsync();
        for (var i = 0; i < 4; i++) await ArbeitAsync(k, D.AddDays(20 + i), [await VokabelnAsync(k.Father)]);

        var commands = await MessenAsync(async () =>
            (await k.Father.GetAsync($"/api/v1/supervisor/class-tests?childId={k.ChildId}")).EnsureSuccessStatusCode());

        Assert.Equal(1, PlanLookups(commands));
    }

    // AK 1. The login's reconcile asks the database only for preparation positions that still run or that a started test
    // could reopen. Red when the query loads every daily preparation position of the child again (no span condition).
    [Fact]
    public async Task Abgleich_Laedt_Beendete_Positionen_Nicht()
    {
        var k = await KindAsync();
        await ArbeitAsync(k, D.AddDays(3), [await VokabelnAsync(k.Father)]);

        var commands = await MessenAsync(() => TestApi.ChildAsync(factory, k.ChildId, k.Pin));

        var query = Assert.Single(commands, c => c.Contains("\"SourceKlassenarbeitId\" IS NOT NULL", StringComparison.Ordinal));
        // Both halves of the span condition, so a filter that is always true ("IS NULL OR 1") does not pass.
        Assert.Contains("\"DutyUntil\" IS NULL OR", query, StringComparison.Ordinal);
        Assert.Contains("\"DutyUntil\" >= @", query, StringComparison.Ordinal);
    }

    // AK 1, the reopen the filter must keep (B-758): a position closed with its own test cancelled is covered again by a
    // second test of the same bundle. Its source is not started, so only the bundle clause loads it. Red when that clause
    // is missing and the position stays closed.
    [Fact]
    public async Task Beendete_Position_Im_Buendel_Einer_Neuen_Arbeit_Oeffnet_Wieder()
    {
        var k = await KindAsync();
        var ex = await VokabelnAsync(k.Father);
        var erste = await ArbeitAsync(k, D.AddDays(3), [ex]);
        (await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{erste}", new { status = "Cancelled" }))
            .EnsureSuccessStatusCode();
        Assert.Equal(D.AddDays(-1), Read(db => db.PlanPositions.Single(p => p.StudyPlanId == k.PlanId)).DutyUntil);

        await ArbeitAsync(k, D.AddDays(5), [ex]);

        var pos = Read(db => db.PlanPositions.Single(p => p.StudyPlanId == k.PlanId));
        Assert.Equal(D, pos.DutySince);
        Assert.Equal(D.AddDays(4), pos.DutyUntil);
    }

    // AK 1, the other reopen: the own test covers its position even when the exercise left its bundle after the start
    // (the frozen start made it). Moved out of the window, the duty closes; moved back, it reopens - only the source clause
    // loads it, the bundle no longer holds the exercise. Red when that clause is missing.
    [Fact]
    public async Task Eigene_Arbeit_Oeffnet_Ihre_Position_Auch_Ohne_Die_Uebung_Im_Buendel()
    {
        var k = await KindAsync();
        var ex = await VokabelnAsync(k.Father);
        var arbeit = await ArbeitAsync(k, D.AddDays(3), [ex]);
        Task<HttpResponseMessage> VerschiebenAsync(int days) => k.Father.PatchAsJsonAsync(
            $"/api/v1/supervisor/class-tests/{arbeit}", new { scheduledDate = D.AddDays(days).ToString("yyyy-MM-dd") });
        (await VerschiebenAsync(20)).EnsureSuccessStatusCode();
        Assert.Equal(D.AddDays(-1), Read(db => db.PlanPositions.Single(p => p.StudyPlanId == k.PlanId)).DutyUntil);
        (await k.Father.DeleteAsync($"/api/v1/supervisor/class-tests/{arbeit}/exercises/{ex}")).EnsureSuccessStatusCode();

        (await VerschiebenAsync(3)).EnsureSuccessStatusCode();

        var pos = Read(db => db.PlanPositions.Single(p => p.StudyPlanId == k.PlanId));
        Assert.Equal(D, pos.DutySince);
        Assert.Equal(D.AddDays(2), pos.DutyUntil);
    }
}
