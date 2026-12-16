using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// Passed tower levels as a stand-in for a passed test (B-852): N levels won with a hit rate at the test threshold meet the
/// duty of a position, never with a typed test, never from runs before the counters, and the setting round-trips through
/// the supervisor API with its bounds.
/// </summary>
public class TowerLevelDutyTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string Front, string Back)[] Words =
        [("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"), ("water", "Wasser"), ("bread", "Brot")];

    private static string Base() => "/api/v1/student/children/1/tower-game";

    private async Task<(HttpClient child, int positionId)> PositionAsync(int levels, int? threshold = null, bool typed = false)
    {
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 3, goalThreshold: threshold,
            requireTypedTest: typed);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.PlanPositions.Where(p => p.Id == positionId).ExecuteUpdateAsync(s => s.SetProperty(p => p.TowerLevelsPerTest, levels));
        }
        return (await TestApi.ChildAsync(factory), positionId);
    }

    /// <summary>Plays one level to its end: <paramref name="misses"/> wrong assignments first, then every word right.</summary>
    private static async Task<int> PlayLevelAsync(HttpClient child, int positionId, int misses) =>
        (await PlayLevelResultAsync(child, positionId, misses)).RunId;

    private static async Task<(int RunId, TowerRunEndResult End)> PlayLevelResultAsync(HttpClient child, int positionId, int misses)
    {
        var run = (await (await child.PostAsJsonAsync($"{Base()}/runs", new StartTowerRunDto(positionId)))
            .Content.ReadFromJsonAsync<TowerRunResponse>())!;
        string Token(string w) => run.Tokens.Single(t => t.Word == w).TokenId;
        string Tower(string m) => run.Towers.Single(t => t.Prompt == m).TowerId;
        for (var i = 0; i < misses; i++)
            Assert.False((await (await child.PostAsJsonAsync($"{Base()}/assign",
                new AssignTowerTokenDto(run.RunId, Token("cat"), Tower("Hund"))))
                .Content.ReadFromJsonAsync<TowerAssignResult>())!.Correct);
        foreach (var (front, back) in Words)
            Assert.True((await (await child.PostAsJsonAsync($"{Base()}/assign",
                new AssignTowerTokenDto(run.RunId, Token(front), Tower(back))))
                .Content.ReadFromJsonAsync<TowerAssignResult>())!.Correct);
        var ended = await child.PostAsync($"{Base()}/runs/{run.RunId}/end", null);
        Assert.Equal(HttpStatusCode.OK, ended.StatusCode);
        return (run.RunId, (await ended.Content.ReadFromJsonAsync<TowerRunEndResult>())!);
    }

    private static async Task<TowerGamePosition> ListedAsync(HttpClient child, int positionId) =>
        (await (await child.GetAsync(Base())).Content.ReadFromJsonAsync<TowerGameOverview>())!
            .Positions.Single(p => p.PlanPositionId == positionId);

    private async Task<bool> GoalMetAsync(int positionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var pos = db.PlanPositions.Include(x => x.Exercise).ThenInclude(e => e!.Prerequisites).Include(x => x.StudyPlan)
            .Single(x => x.Id == positionId);
        return await scope.ServiceProvider.GetRequiredService<PositionProgressService>()
            .IsGoalMetAsync(pos, pos.StudyPlan!, scope.ServiceProvider.GetRequiredService<LearningDay>().Today);
    }

    private string Dump(int positionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var p = db.PlanPositions.Single(x => x.Id == positionId);
        return $"pos n={p.TowerLevelsPerTest} typed={p.RequireTypedTest} cad={p.Cadence} until={p.DutyUntil} bl={p.CurrentBuildLevel} thr={p.GoalThreshold} today={scope.ServiceProvider.GetRequiredService<LearningDay>().Today} runs: "
            + string.Join("; ", db.TowerGameRuns.Where(r => r.PlanPositionId == positionId).AsEnumerable().Select(r => $"day={r.Day} ended={r.EndedAt != null} won={r.Won} a={r.Assignments} h={r.Hits}"));
    }

    [Fact]
    public async Task EinBestandenesLevel_ErfuelltDiePflicht_NurWennDieAnrechnungAn_Ist()
    {
        var (child, off) = await PositionAsync(levels: 0);
        await PlayLevelAsync(child, off, misses: 0);
        // Red if the credit ignored the switch: a position that never asked for it would count the level.
        Assert.False(await GoalMetAsync(off));

        var (_, on) = await PositionAsync(levels: 1);
        Assert.False(await GoalMetAsync(on));
        await PlayLevelAsync(child, on, misses: 0);
        // Red without the credit in IsGoalMetAsync, or if the run counters were not raised (Assignments stays 0).
        Assert.True(await GoalMetAsync(on), Dump(on));
    }

    /// <summary>
    /// B-4701: the game shows "passed of required" - in the overview and in the result of the level that just ended (that level
    /// already counts), the same number again when the end is repeated, and 0 required where levels do not count (switch off or
    /// typed test). Red if the overview or the end result lacks the numbers, if the fresh end counts before the run is saved
    /// (it would say 0 after the first level), or if a position without the credit reports a requirement.
    /// </summary>
    [Fact]
    public async Task Das_Spiel_Nennt_Bestandene_Und_Geforderte_Level()
    {
        var (child, positionId) = await PositionAsync(levels: 2);
        var before = await ListedAsync(child, positionId);
        Assert.Equal((2, 0), (before.LevelsRequired, before.LevelsPassed));

        var (runId, first) = await PlayLevelResultAsync(child, positionId, misses: 0);
        Assert.Equal((2, 1), (first.LevelsRequired, first.LevelsPassed));
        var again = (await (await child.PostAsync($"{Base()}/runs/{runId}/end", null)).Content.ReadFromJsonAsync<TowerRunEndResult>())!;
        Assert.Equal((2, 1), (again.LevelsRequired, again.LevelsPassed));
        var (_, second) = await PlayLevelResultAsync(child, positionId, misses: 0);
        Assert.Equal((2, 2), (second.LevelsRequired, second.LevelsPassed));
        Assert.Equal((2, 2), ((await ListedAsync(child, positionId)).LevelsRequired, (await ListedAsync(child, positionId)).LevelsPassed));

        // A lost-quality level (50 %) does not count towards the numbers either: the bar is the same as for the duty.
        var (_, off) = await PositionAsync(levels: 0);
        Assert.Equal((0, 0), ((await ListedAsync(child, off)).LevelsRequired, (await ListedAsync(child, off)).LevelsPassed));
        var (_, typed) = await PositionAsync(levels: 2, typed: true);
        Assert.Equal(0, (await ListedAsync(child, typed)).LevelsRequired);
        var (_, weak) = await PositionAsync(levels: 1);
        var (_, poor) = await PlayLevelResultAsync(child, weak, misses: 6);
        Assert.Equal((1, 0), (poor.LevelsRequired, poor.LevelsPassed));
    }

    /// <summary>
    /// B-5208: on a day the planner's enforced tasks judge, the game shows the period the engine reads - a daily one, whatever the
    /// position's own cadence. A free position holding today's task shows its levels (2 required); a position without a task owes
    /// nothing that day and shows 0. Red when the overview reads the position's own cadence (free -> 0, taskless daily -> 2).
    /// </summary>
    [Fact]
    public async Task An_Planer_Tagen_Zaehlt_Das_Spiel_Die_Periode_Der_Aufgabe()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await TestApi.ChildAsync(factory);
        async Task<int> NewAsync(GoalCadence cadence)
        {
            var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
            var (_, id) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 3, cadence: cadence);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.PlanPositions.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.TowerLevelsPerTest, 2));
            return id;
        }
        var free = await NewAsync(GoalCadence.None);
        var taskless = await NewAsync(GoalCadence.Daily);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
            var kid = db.Children.Single(c => c.Id == 1);
            kid.PlannerMode = PlannerMode.Enforced;
            kid.PlannerSince = today;
            db.DailyPlans.Add(new DailyPlan
            {
                ChildId = 1,
                Day = today,
                Mode = PlannerMode.Enforced,
                NewWordsBudget = 2,
                CreatedAt = DateTime.UtcNow,
                Tasks = [new DailyTask { PlanPositionId = free, ExerciseId = TestApi.ExerciseOf(db, free), ExerciseTitle = "Aufgabe", Order = 1, Reason = "Test" }],
            });
            await db.SaveChangesAsync();
        }

        try
        {
            Assert.Equal(2, (await ListedAsync(child, free)).LevelsRequired);
            Assert.Equal(0, (await ListedAsync(child, taskless)).LevelsRequired);
        }
        finally
        {
            // The class shares one child: leave no enforced day behind for the other cases.
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.DailyPlans.Where(p => p.ChildId == 1).ExecuteDeleteAsync();
            await db.Children.Where(c => c.Id == 1).ExecuteUpdateAsync(c => c.SetProperty(x => x.PlannerMode, PlannerMode.Off).SetProperty(x => x.PlannerSince, (DateOnly?)null));
        }
    }

    /// <summary>
    /// B-5202: the day view names the levels the position asks for and the child has passed, the numbers the game shows; a position
    /// without the credit stays 0/0. Red when the status leaves the fields at their default (2/1 reads 0/0) or counts a position
    /// whose credit is off.
    /// </summary>
    [Fact]
    public async Task Die_Tagesuebersicht_Nennt_Level_Der_Pflicht()
    {
        var (child, on) = await PositionAsync(levels: 2);
        var (_, off) = await PositionAsync(levels: 0);
        await PlayLevelAsync(child, on, misses: 0);

        var today = (await (await child.GetAsync("/api/v1/student/children/1/today")).Content.ReadFromJsonAsync<JsonElement>());
        JsonElement Pos(int id) => today.GetProperty("positions").EnumerateArray().Single(p => p.GetProperty("positionId").GetInt32() == id);
        Assert.Equal((2, 1), (Pos(on).GetProperty("levelsRequired").GetInt32(), Pos(on).GetProperty("levelsPassed").GetInt32()));
        Assert.Equal((0, 0), (Pos(off).GetProperty("levelsRequired").GetInt32(), Pos(off).GetProperty("levelsPassed").GetInt32()));
    }

    [Fact]
    public async Task ZweiLevelGefordert_EinesReichtNicht()
    {
        var (child, positionId) = await PositionAsync(levels: 2);
        await PlayLevelAsync(child, positionId, misses: 0);
        // Red if one level met a duty of two.
        Assert.False(await GoalMetAsync(positionId));
        await PlayLevelAsync(child, positionId, misses: 0);
        Assert.True(await GoalMetAsync(positionId));
    }

    [Fact]
    public async Task EinLevelUnterDerTrefferquote_ZaehltNicht_BeiNiedrigererSchwelleSchon()
    {
        // Six words right, six wrong: 50 % - under the default 80 %, at a 50 % threshold the level passes.
        var (child, strict) = await PositionAsync(levels: 1);
        await PlayLevelAsync(child, strict, misses: 6);
        // Red if a won level counted whatever its hit rate was.
        Assert.False(await GoalMetAsync(strict));

        var (_, lenient) = await PositionAsync(levels: 1, threshold: 50);
        await PlayLevelAsync(child, lenient, misses: 6);
        // Red if the bar were not the position's own threshold.
        Assert.True(await GoalMetAsync(lenient));
    }

    [Fact]
    public async Task BeiGetipptemTest_ZaehltKeinLevel()
    {
        var (child, positionId) = await PositionAsync(levels: 1, typed: true);
        await PlayLevelAsync(child, positionId, misses: 0);
        // Red if the typed-test rule did not shut the credit: a level types nothing.
        Assert.False(await GoalMetAsync(positionId));
    }

    [Fact]
    public async Task Uebersicht_ZaehltJeDieEigenenLevelImEigenenZeitraum()
    {
        var (child, old) = await PositionAsync(levels: 1);
        var (_, fresh) = await PositionAsync(levels: 1);
        var oldRun = await PlayLevelAsync(child, old, misses: 0);
        await PlayLevelAsync(child, fresh, misses: 0);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.TowerGameRuns.Where(r => r.Id == oldRun).ExecuteUpdateAsync(s => s.SetProperty(r => r.Day, r => r.Day.AddDays(-30)));
        }

        // Red if the batched read mixed positions' runs (the fresh level would count for both). The period is cut by the shared query; the per-position window only matters for mixed daily/weekly lists and is not pinned here.
        Assert.Equal(0, (await ListedAsync(child, old)).LevelsPassed);
        Assert.Equal(1, (await ListedAsync(child, fresh)).LevelsPassed);
    }

    [Fact]
    public async Task EinLevelVorDenZaehlern_ZaehltNie()
    {
        var (child, positionId) = await PositionAsync(levels: 1);
        var runId = await PlayLevelAsync(child, positionId, misses: 0);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.TowerGameRuns.Where(r => r.Id == runId).ExecuteUpdateAsync(s => s.SetProperty(r => r.Assignments, 0).SetProperty(r => r.Hits, 0));
        }

        // Red if a run without a graded record could pass: 0 hits against 0 assignments is no hit rate.
        Assert.False(await GoalMetAsync(positionId));
    }

    [Fact]
    public async Task EinLevelAufEinerVorstufeDesBauwegs_ZaehltNicht()
    {
        var (child, positionId) = await PositionAsync(levels: 1);
        await PlayLevelAsync(child, positionId, misses: 0);
        Assert.True(await GoalMetAsync(positionId));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.PlanPositions.Where(p => p.Id == positionId).ExecuteUpdateAsync(s => s.SetProperty(p => p.CurrentBuildLevel, 1));
        }

        // Red if the game's target exercise could meet a duty while the position still plays a prerequisite.
        Assert.False(await GoalMetAsync(positionId));
    }

    [Fact]
    public async Task Einstellung_LaeuftHinUndZurueck_MitGrenzen()
    {
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var planId = await TestApi.CreateEmptyPlanAsync(father);
        var url = $"/api/v1/supervisor/study-plans/{planId}";
        var create = await father.PostAsJsonAsync($"{url}/positions", new { exerciseId, cadence = "Daily", requireTypedTest = false, towerLevelsPerTest = 2 });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var pos = await create.Content.ReadFromJsonAsync<JsonElement>();
        // Red if the field were not stored or not mapped back.
        Assert.Equal(2, pos.GetProperty("towerLevelsPerTest").GetInt32());
        var positionId = pos.GetProperty("id").GetInt32();

        var patched = await father.PatchAsJsonAsync($"{url}/positions/{positionId}", new { towerLevelsPerTest = 3 });
        Assert.Equal(3, (await patched.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("towerLevelsPerTest").GetInt32());
        var off = await father.PatchAsJsonAsync($"{url}/positions/{positionId}", new { towerLevelsPerTest = 0 });
        Assert.Equal(0, (await off.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("towerLevelsPerTest").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await father.PatchAsJsonAsync($"{url}/positions/{positionId}", new { towerLevelsPerTest = 6 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PatchAsJsonAsync($"{url}/positions/{positionId}", new { towerLevelsPerTest = -1 })).StatusCode);
        // Red if the typed-test pairing were not refused: the setting would sit there and never count.
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PatchAsJsonAsync($"{url}/positions/{positionId}",
            new { towerLevelsPerTest = 1, requireTypedTest = true })).StatusCode);
    }
}
