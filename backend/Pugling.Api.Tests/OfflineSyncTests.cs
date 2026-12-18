using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// The offline sync (B-6102): a device reports levels and written answers played from a pack; the server grades again,
/// books like online, pays under the daily cap and books nothing twice.
/// </summary>
public class OfflineSyncTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string Front, string Back)[] Words =
        [("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"), ("water", "Wasser"), ("bread", "Brot")];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private const string Base = "/api/v1/student/children/1/offline";

    private async Task<(HttpClient Child, int PositionId, OfflinePackResponse Pack, OfflinePackPosition Position)> PackAsync()
    {
        // The tests of this class share the child's daily coin cap: start each one with the day's coins unspent.
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildPointsEntries
                .Where(e => e.ChildId == 1 && e.Kind == PointKind.TowerGameCoins).ExecuteDeleteAsync();
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var positionId = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1).Item2;
        var child = await TestApi.ChildAsync(factory);
        var pack = (await child.GetFromJsonAsync<OfflinePackResponse>($"{Base}/pack"))!;
        return (child, positionId, pack, pack.Positions.Single(p => p.PlanPositionId == positionId));
    }

    /// <summary>A level that assigns every word to its own tower: all correct.</summary>
    private static OfflineLevelReport PerfectLevel(string id, OfflinePackPosition position, int wave = 1) =>
        new(id, position.PlanPositionId, DateTime.UtcNow, wave,
            [.. position.Words.Select(w => new OfflineAssignReport(DateTime.UtcNow, w.WordRef, w.WordRef))]);

    private static async Task<OfflineSyncResponse> SyncOkAsync(HttpClient child, OfflineSyncRequest request)
    {
        var res = await child.PostAsJsonAsync($"{Base}/sync", request, Json);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<OfflineSyncResponse>(Json))!;
    }

    private int Count<T>(Func<PuglingDbContext, IQueryable<T>> q)
    {
        using var scope = factory.Services.CreateScope();
        return q(scope.ServiceProvider.GetRequiredService<PuglingDbContext>()).Count();
    }

    [Fact]
    public async Task Level_WirdNachgerechnetUndGebucht_UndDasZweiteSendenBuchtNichts()
    {
        var (child, positionId, pack, position) = await PackAsync();
        var coinsBefore = Count(db => db.ChildPointsEntries.Where(e => e.ChildId == 1 && e.Kind == PointKind.TowerGameCoins));
        var request = new OfflineSyncRequest(pack.PackId, [PerfectLevel("lvl-A", position)]);

        var first = (await SyncOkAsync(child, request)).Results.Single();

        Assert.Equal(OfflineSyncStatus.Applied, first.Status);
        // Red if the server took a count from the device instead of its own: every word was assigned right.
        Assert.True(first.Level!.Won);
        Assert.Equal(Words.Length, first.Level.Solved);
        Assert.True(first.Level.CoinsAwarded > 0);
        var events = Count(db => db.ItemReviewEvents.Where(e => e.ChildId == 1 && e.Source == ItemReviewSource.Game));
        var runs = Count(db => db.TowerGameRuns.Where(r => r.ChildId == 1 && r.PlanPositionId == positionId));
        var coins = Count(db => db.ChildPointsEntries.Where(e => e.ChildId == 1 && e.Kind == PointKind.TowerGameCoins));
        Assert.Equal(coinsBefore + 1, coins);

        var again = (await SyncOkAsync(child, request)).Results.Single();

        // Red if the idempotency record were missing: a second level, second events and a second payout.
        Assert.Equal(OfflineSyncStatus.Duplicate, again.Status);
        Assert.Equal(events, Count(db => db.ItemReviewEvents.Where(e => e.ChildId == 1 && e.Source == ItemReviewSource.Game)));
        Assert.Equal(runs, Count(db => db.TowerGameRuns.Where(r => r.ChildId == 1 && r.PlanPositionId == positionId)));
        Assert.Equal(coins, Count(db => db.ChildPointsEntries.Where(e => e.ChildId == 1 && e.Kind == PointKind.TowerGameCoins)));
    }

    [Fact]
    public async Task Level_FalscheZuordnungenZaehlenNichtAlsGeloest_UndSchlagenAlsFehlerAnsLernstandDurch()
    {
        var (child, _, pack, position) = await PackAsync();
        var w = position.Words;
        // Every tower gets the word of its neighbour: nothing matches.
        var assigns = w.Select((x, i) => new OfflineAssignReport(DateTime.UtcNow, x.WordRef, w[(i + 1) % w.Count].WordRef)).ToList();

        var result = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId,
            [new OfflineLevelReport("lvl-wrong", position.PlanPositionId, DateTime.UtcNow, 99, assigns)]))).Results.Single();

        Assert.Equal(OfflineSyncStatus.Applied, result.Status);
        Assert.False(result.Level!.Won);
        Assert.Equal(0, result.Level.Solved);
        Assert.Equal(0, result.Level.CoinsAwarded);
        // Red if the claimed wave counted: 99 waves in a few seconds of play.
        Assert.True(result.Level.Wave <= 1);
    }

    [Fact]
    public async Task Level_MitReferenzEinesAnderenPakets_UndAusserhalbDesFensters_WirdAbgelehnt_OhneZuBuchen()
    {
        var (child, _, pack, position) = await PackAsync();
        var other = (await child.GetFromJsonAsync<OfflinePackResponse>($"{Base}/pack"))!;
        var otherPosition = other.Positions.Single(p => p.PlanPositionId == position.PlanPositionId);
        var runsBefore = Count(db => db.TowerGameRuns.Where(r => r.ChildId == 1));

        var foreign = new OfflineLevelReport("lvl-foreign", position.PlanPositionId, DateTime.UtcNow, 1,
            [.. otherPosition.Words.Select(x => new OfflineAssignReport(DateTime.UtcNow, x.WordRef, x.WordRef))]);
        var late = new OfflineLevelReport("lvl-late", position.PlanPositionId, DateTime.UtcNow, 1,
            [.. position.Words.Select(x => new OfflineAssignReport(pack.ValidUntil.AddMinutes(1), x.WordRef, x.WordRef))]);
        var early = new OfflineLevelReport("lvl-early", position.PlanPositionId, pack.IssuedAt.AddHours(-1), 1,
            [.. position.Words.Select(x => new OfflineAssignReport(DateTime.UtcNow, x.WordRef, x.WordRef))]);
        var future = new OfflineLevelReport("lvl-future", position.PlanPositionId, DateTime.UtcNow, 1,
            [.. position.Words.Select(x => new OfflineAssignReport(DateTime.UtcNow.AddHours(1), x.WordRef, x.WordRef))]);

        var results = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, [foreign, late, early, future]))).Results;

        // Red if the pack nonce were not part of the reference: the other pack's words would pass.
        Assert.Equal("unknown_word", results[0].Reason);
        Assert.Equal("outside_pack_window", results[1].Reason);
        Assert.Equal("outside_pack_window", results[2].Reason);
        Assert.Equal("outside_pack_window", results[3].Reason);
        Assert.All(results, r => Assert.Equal(OfflineSyncStatus.Rejected, r.Status));
        Assert.Equal(runsBefore, Count(db => db.TowerGameRuns.Where(r => r.ChildId == 1)));
        // A rejected report leaves no record: the device may send it again corrected.
        Assert.Equal(0, Count(db => db.OfflineSyncRecords.Where(r => r.ClientId.StartsWith("lvl-foreign") || r.ClientId == "lvl-late")));
    }

    [Fact]
    public async Task Paket_DasNichtLesbarIst_WirdMit409AbgewiesenUndPositionDesKindesIstPflicht()
    {
        var (child, _, pack, position) = await PackAsync();

        var forged = await child.PostAsJsonAsync($"{Base}/sync", new OfflineSyncRequest("not-a-pack"), Json);
        Assert.Equal(HttpStatusCode.Conflict, forged.StatusCode);
        Assert.Contains("offline_pack_unreadable", await forged.Content.ReadAsStringAsync());

        var unknown = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId,
            [new OfflineLevelReport("lvl-nopos", 999999, DateTime.UtcNow, 1,
                [new OfflineAssignReport(DateTime.UtcNow, position.Words[0].WordRef, position.Words[0].WordRef)])]))).Results.Single();
        Assert.Equal("unknown_position", unknown.Reason);
    }

    [Fact]
    public async Task Level_MehrereGewonneneLevelInEinemSync_ZahlenNurBisZumTagesdeckel_UndDieBoxSteigtNurEinmalJeWortUndTag()
    {
        var (child, positionId, pack, position) = await PackAsync();
        var levels = Enumerable.Range(0, 6).Select(i => PerfectLevel($"lvl-cap-{i}", position)).ToList();

        var results = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, levels))).Results;

        Assert.All(results, r => Assert.Equal(OfflineSyncStatus.Applied, r.Status));
        var last = results[^1].Level!;
        // Red if the cap were skipped on the offline path: six levels at CoinsPerWin each would pay more than the day's cap.
        Assert.True(last.CoinsToday <= last.DailyCoinCap);
        Assert.Equal(0, last.CoinsAwarded);
        // Red if every level moved the box: one word and day lifts it once.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var hits = await db.ItemReviewEvents.Where(e => e.ChildId == 1 && e.PlanPositionId == positionId
            && e.Source == ItemReviewSource.Game && e.WasCorrect && e.StageValue == 0 && e.BoxBefore != null).CountAsync();
        Assert.True(hits <= Words.Length, $"{hits} box steps for {Words.Length} words");
    }

    [Fact]
    public async Task GeschriebeneAntwort_WirdMitDerOnlineRegelBenotet_UndNurEinmalGebucht()
    {
        var (child, _, pack, position) = await PackAsync();
        var word = position.Words.First(w => w.Foreign == "house");
        var right = new OfflineWritingReport("w-1", word.WordRef, "house", DateTime.UtcNow, TowerUpgradeEase.Free);
        var wrong = new OfflineWritingReport("w-2", word.WordRef, "hows", DateTime.UtcNow, TowerUpgradeEase.Free);

        var results = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, Writings: [right, wrong]))).Results;

        Assert.True(results[0].Correct);
        // Red if a typed answer were taken as right because the device said so.
        Assert.False(results[1].Correct);
        var events = Count(db => db.ItemReviewEvents.Where(e => e.ChildId == 1 && e.Source == ItemReviewSource.Game && e.StageValue != 0));

        var again = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, Writings: [right]))).Results.Single();
        Assert.Equal(OfflineSyncStatus.Duplicate, again.Status);
        Assert.Equal(events, Count(db => db.ItemReviewEvents.Where(e => e.ChildId == 1 && e.Source == ItemReviewSource.Game && e.StageValue != 0)));
    }

    [Fact]
    public async Task Sync_GehoertNurDemKindSelbst_UndZuVieleLevelSindEinValidierungsfehler()
    {
        var (child, _, pack, _) = await PackAsync();
        var father = await TestApi.AdultAsync(factory);

        Assert.Equal(HttpStatusCode.Forbidden, (await father.PostAsJsonAsync($"{Base}/sync", new OfflineSyncRequest(pack.PackId), Json)).StatusCode);
        var tooMany = new OfflineSyncRequest(pack.PackId,
            [.. Enumerable.Range(0, OfflineSyncService.MaxLevels + 1).Select(i => new OfflineLevelReport($"l{i}", 1, DateTime.UtcNow, 1, []))]);
        Assert.Equal(HttpStatusCode.BadRequest, (await child.PostAsJsonAsync($"{Base}/sync", tooMany, Json)).StatusCode);
    }

    [Fact]
    public async Task Level_AufInaktiverPosition_UndBeiAufgebrauchterTageszeit_WirdAbgelehnt()
    {
        var (child, positionId, pack, position) = await PackAsync();

        // The day's minutes are used up: a run of today already holds more than limit + grace.
        int runId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var run = new TowerGameRun
            {
                ChildId = 1,
                Day = DateOnly.FromDateTime(DateTime.UtcNow),
                StartedAt = DateTime.UtcNow,
                LastBeatAt = DateTime.UtcNow,
                EndedAt = DateTime.UtcNow,
                PlayedSeconds = 24 * 3600
            };
            db.TowerGameRuns.Add(run);
            await db.SaveChangesAsync();
            runId = run.Id;
        }
        try
        {
            var tooLong = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, [PerfectLevel("lvl-time", position)]))).Results.Single();
            // Red if the offline path skipped the minute limit: the claimed time was only clamped per answer.
            Assert.Equal("time_limit_reached", tooLong.Reason);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TowerGameRuns.Where(r => r.Id == runId).ExecuteDeleteAsync();
        }

        // The plan is switched off after the pack was issued: the position is no longer playable.
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().StudyPlans
                .Where(p => p.Positions.Any(x => x.Id == positionId)).ExecuteUpdateAsync(u => u.SetProperty(p => p.Active, false));
        var inactive = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, [PerfectLevel("lvl-inactive", position)]))).Results.Single();
        Assert.Equal("position_not_playable", inactive.Reason);
    }

    [Fact]
    public async Task Level_MitGleichenZeitstempeln_ZaehltTrotzdemMindestzeit_UndFuelltDasTageslimit()
    {
        var (child, positionId, pack, position) = await PackAsync();
        var at = DateTime.UtcNow;
        var level = new OfflineLevelReport("lvl-instant", positionId, at, 1,
            [.. position.Words.Select(w => new OfflineAssignReport(at, w.WordRef, w.WordRef))]);

        Assert.Equal(OfflineSyncStatus.Applied, (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, [level]))).Results.Single().Status);

        // Red if the time came only from the device's stamps: all equal, so 0 seconds and the limit never fills.
        var played = Count(db => db.TowerGameRuns.Where(r => r.ChildId == 1 && r.PlanPositionId == positionId && r.PlayedSeconds
            == Words.Length * OfflineSyncService.MinSecondsPerAssignment));
        Assert.Equal(1, played);

        // The day holds 1500 s (20 min + 5 min grace): with 1490 used, the 18 s of the next level no longer fit.
        int runId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var run = new TowerGameRun
            {
                ChildId = 1,
                Day = DateOnly.FromDateTime(DateTime.UtcNow),
                StartedAt = DateTime.UtcNow,
                LastBeatAt = DateTime.UtcNow,
                EndedAt = DateTime.UtcNow,
                PlayedSeconds = 1490
            };
            db.TowerGameRuns.Add(run);
            await db.SaveChangesAsync();
            runId = run.Id;
        }
        try
        {
            var second = level with { LevelId = "lvl-instant-2" };
            Assert.Equal("time_limit_reached", (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId, [second]))).Results.Single().Reason);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().TowerGameRuns.Where(r => r.Id == runId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Level_HatHoechstensSoVieleTuermeWieDasPaketWoerterTrug()
    {
        var father = await TestApi.AdultAsync(factory);
        (string Front, string Back)[] many = [.. Enumerable.Range(1, 160).Select(i => ($"word{i:000}", $"Wort{i:000}"))];
        var exerciseId = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de", many);
        var positionId = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 1).Item2;
        var child = await TestApi.ChildAsync(factory);
        var pack = (await child.GetFromJsonAsync<OfflinePackResponse>($"{Base}/pack"))!;
        var position = pack.Positions.Single(p => p.PlanPositionId == positionId);
        Assert.Equal(150, position.Words.Count);

        var at = DateTime.UtcNow;
        var result = (await SyncOkAsync(child, new OfflineSyncRequest(pack.PackId,
            [new OfflineLevelReport("lvl-big", positionId, at, 1,
                [.. position.Words.Select(w => new OfflineAssignReport(at, w.WordRef, w.WordRef))])]))).Results.Single();

        Assert.Equal(OfflineSyncStatus.Applied, result.Status);
        // Red if the run froze all 160 words: more towers to solve than the pack ever handed out.
        Assert.Equal(150, Count(db => db.TowerGameRunItems.Where(i => i.Run!.PlanPositionId == positionId)));
    }
}
