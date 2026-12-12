using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-221: the system-wide award ladder 5/10/25/50/100 per metric. It applies to every child without a seed, the write
/// seam books each rung exactly once and without points, an earned rung survives a falling value, and the read view
/// books nothing. Most cases use a freshly created child, so its values come from the test alone; the tower-game wave
/// is the metric a single row sets to any value.
/// </summary>
public class AuszeichnungsLeiterTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Ladder = "/api/v1/student/me/achievement-ladder";

    /// <summary>A new child with no supervisor award at all, plus one finished tower run that reached the given wave.</summary>
    private async Task<(int childId, HttpClient child, int runId)> NewChildWithWaveAsync(int wave)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Leiterkind"), pin }));
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, await TestApi.CreateVocabExerciseAsync(father),
            (int)TestStage.SelfAssess);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        // The run only needs some position for its foreign key; the wave metric reads the child's runs.
        var run = new TowerGameRun
        {
            ChildId = childId,
            PlanPositionId = positionId,
            Day = DateOnly.FromDateTime(DateTime.UtcNow),
            StartedAt = DateTime.UtcNow,
            LastBeatAt = DateTime.UtcNow,
            EndedAt = DateTime.UtcNow,
            Wave = wave,
        };
        db.TowerGameRuns.Add(run);
        await db.SaveChangesAsync();
        return (childId, await TestApi.ChildAsync(factory, childId, pin), run.Id);
    }

    private async Task EvaluateAsync(int childId)
    {
        using var scope = factory.Services.CreateScope();
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        await scope.ServiceProvider.GetRequiredService<GamificationService>().EvaluateAndAwardAsync(childId, today);
    }

    private T Read<T>(Func<PuglingDbContext, T> query)
    {
        using var scope = factory.Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private static async Task<JsonElement> WaveLadderAsync(HttpClient child)
    {
        var all = await (await child.GetAsync(Ladder)).Content.ReadFromJsonAsync<JsonElement>();
        return all.EnumerateArray().Single(l => l.GetProperty("metric").GetString() == "TowerBestWave");
    }

    private static int[] EarnedThresholds(JsonElement ladder) =>
        ladder.GetProperty("rungs").EnumerateArray().Where(r => r.GetProperty("earned").GetBoolean())
            .Select(r => r.GetProperty("threshold").GetInt32()).ToArray();

    /// <summary>
    /// AK 1 + AK 4: a brand-new child has the ladder of all nine metrics; the reached rungs show before any write seam
    /// ran, and reading books nothing. Red when the ladder comes from a seed (the new child has none), when the view
    /// counts only booked rungs (level 0) or when the view books (a row appears).
    /// </summary>
    [Fact]
    public async Task Neues_Kind_Sieht_Die_Leiter_Aller_Kennzahlen_Ohne_Buchung()
    {
        var (childId, child, _) = await NewChildWithWaveAsync(27);

        var all = await (await child.GetAsync(Ladder)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Enum.GetValues<ProgressMetric>().Length, all.GetArrayLength());
        foreach (var ladder in all.EnumerateArray())
            Assert.Equal([5, 10, 25, 50, 100],
                ladder.GetProperty("rungs").EnumerateArray().Select(r => r.GetProperty("threshold").GetInt32()));

        var wave = await WaveLadderAsync(child);
        Assert.Equal(27, wave.GetProperty("current").GetInt32());
        Assert.Equal(3, wave.GetProperty("level").GetInt32());
        Assert.Equal(50, wave.GetProperty("nextThreshold").GetInt32());
        Assert.Equal([5, 10, 25], EarnedThresholds(wave));

        var untouched = all.EnumerateArray().Single(l => l.GetProperty("metric").GetString() == "TestsPassed");
        Assert.Equal(0, untouched.GetProperty("level").GetInt32());
        Assert.Equal(5, untouched.GetProperty("nextThreshold").GetInt32());

        Assert.Equal(0, Read(db => db.LadderAwards.Count(l => l.ChildId == childId)));
    }

    /// <summary>
    /// AK 2: the evaluation books each reached rung once - also when it runs twice - and no ledger row. Red when the
    /// evaluation skips the ladder, books a rung twice or pays points for it.
    /// </summary>
    [Fact]
    public async Task Auswertung_Bucht_Jede_Stufe_Genau_Einmal_Und_Ohne_Punkte()
    {
        var (childId, child, _) = await NewChildWithWaveAsync(27);
        var entriesBefore = Read(db => db.ChildPointsEntries.Count(e => e.ChildId == childId));

        await EvaluateAsync(childId);
        await EvaluateAsync(childId);

        var rows = Read(db => db.LadderAwards.AsNoTracking().Where(l => l.ChildId == childId)
            .OrderBy(l => l.Threshold).ToList());
        Assert.Equal([5, 10, 25], rows.Select(r => r.Threshold));
        Assert.All(rows, r => Assert.Equal(ProgressMetric.TowerBestWave, r.Metric));
        Assert.Equal(entriesBefore, Read(db => db.ChildPointsEntries.Count(e => e.ChildId == childId)));

        var wave = await WaveLadderAsync(child);
        Assert.All(wave.GetProperty("rungs").EnumerateArray().Where(r => r.GetProperty("earned").GetBoolean()),
            r => Assert.NotEqual(JsonValueKind.Null, r.GetProperty("earnedAt").ValueKind));

        // The database itself refuses a second row for the same rung.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.LadderAwards.Add(new LadderAward { ChildId = childId, Metric = ProgressMetric.TowerBestWave, Threshold = 5, EarnedAt = DateTime.UtcNow });
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>
    /// AK 3: a booked rung stays earned when the value falls (here: the run is gone, the wave is 0). Red when the view
    /// derives the level from the live value alone.
    /// </summary>
    [Fact]
    public async Task Erreichte_Stufe_Bleibt_Wenn_Der_Wert_Faellt()
    {
        var (childId, child, runId) = await NewChildWithWaveAsync(12);
        await EvaluateAsync(childId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.TowerGameRuns.Where(r => r.Id == runId).ExecuteDeleteAsync();
        }
        await EvaluateAsync(childId);

        var wave = await WaveLadderAsync(child);
        Assert.Equal(0, wave.GetProperty("current").GetInt32());
        Assert.Equal(2, wave.GetProperty("level").GetInt32());
        Assert.Equal(25, wave.GetProperty("nextThreshold").GetInt32());
        Assert.Equal([5, 10], EarnedThresholds(wave));
    }

    /// <summary>
    /// AK 2 at the real write seam: five correct reviews of five words (each word scores once a day) book the first rung of <c>CorrectReviews</c>.
    /// Red when the review seam no longer reaches the ladder evaluation.
    /// </summary>
    [Fact]
    public async Task Wiederholung_Bucht_Die_Erste_Stufe_An_Der_Schreibnaht()
    {
        var father = await TestApi.AdultAsync(factory);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory,
            await TestApi.CreateVocabExerciseAsync(father, TestApi.AssignableVocab), (int)TestStage.SelfAssess, comboThreshold: 0);
        var child = await TestApi.ChildAsync(factory);
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        for (var i = 0; i < 5; i++)
            (await TestApi.PositionReviewAsync(child, planId, positionId, sid, i, wasKnown: true)).EnsureSuccessStatusCode();

        Assert.True(Read(db => db.LadderAwards.Any(l => l.ChildId == 1
            && l.Metric == ProgressMetric.CorrectReviews && l.Threshold == 5)));
    }
}

/// <summary>
/// B-221, the two day metrics: their scan walks every day of every plan, so the answer path does not book them; the
/// earned daily chest does, once a day. A fresh child with one daily goal met on five days in a row (four back plus
/// today) has five complete days and a streak of five. Plans in the past are written to the database, as in
/// <see cref="RueckwirkendePflichtTests"/>.
/// </summary>
public class AuszeichnungsLeiterTageTests : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory factory;

    public AuszeichnungsLeiterTageTests(PuglingWebAppFactory factory)
    {
        this.factory = factory;
        // Noon of a fixed day: the setup walks days backward from today and must not straddle a UTC midnight.
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero));
    }

    private DateOnly Today => DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);

    private Task<int> ChildWithFiveCompleteDaysAsync() =>
        ChildWithCompleteDaysAsync(Today.AddDays(-4), Days(Today.AddDays(-4), 5));

    private static IEnumerable<DateOnly> Days(DateOnly from, int count) => Enumerable.Range(0, count).Select(from.AddDays);

    /// <summary>A fresh child whose one daily goal runs since <paramref name="start"/> and is met on <paramref name="metDays"/>.</summary>
    private async Task<int> ChildWithCompleteDaysAsync(DateOnly start, IEnumerable<DateOnly> metDays, string? pin = null)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Tage-Kind"), pin = pin ?? "8" + Random.Shared.Next(100, 999) }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, TestApi.AssignableVocab);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.StudyPlans.Single(p => p.Id == planId).StartDate = start;
        db.PlanPositions.Single(p => p.Id == positionId).CreatedAt = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        foreach (var day in metDays)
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
        }
        await db.SaveChangesAsync();
        return childId;
    }

    private List<(ProgressMetric Metric, int Threshold)> DayRungs(int childId)
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().LadderAwards.AsNoTracking()
            .Where(l => l.ChildId == childId && (l.Metric == ProgressMetric.DaysComplete || l.Metric == ProgressMetric.StreakDays))
            .OrderBy(l => l.Metric).ThenBy(l => l.Threshold)
            .Select(l => new { l.Metric, l.Threshold }).AsEnumerable().Select(l => (l.Metric, l.Threshold)).ToList();
    }

    /// <summary>
    /// The answer path's evaluation leaves the day metrics alone (red when it books them again - then every answer pays
    /// the scan); the earned chest books both at 5 (red when the chest no longer reaches the ladder).
    /// </summary>
    [Fact]
    public async Task Tageskennzahlen_Bucht_Die_Truhe_Nicht_Jede_Antwort()
    {
        var childId = await ChildWithFiveCompleteDaysAsync();

        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<GamificationService>().EvaluateAndAwardAsync(childId, Today);
        Assert.Empty(DayRungs(childId));

        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<DailyBoxService>().EvaluateAndAwardAsync(childId, Today, CancellationToken.None);
        using (var scope = factory.Services.CreateScope())
            Assert.True(scope.ServiceProvider.GetRequiredService<PuglingDbContext>().DailyBoxClaims.Any(c => c.ChildId == childId && c.Day == Today),
                "the setup should earn today's chest - otherwise this case measures nothing");
        Assert.Equal([(ProgressMetric.DaysComplete, 5), (ProgressMetric.StreakDays, 5)], DayRungs(childId));
    }

    /// <summary>
    /// Review of B-221: a streak rung stays reached after the streak broke. Five met days (Tuesday to Saturday), then
    /// missed days up to today: the current streak is 0, the longest 5. The view shows rung 5 before any booking, and the
    /// day ladder books it. Red when the rung asks the current streak instead of the longest (level 0, nothing booked).
    /// </summary>
    [Fact]
    public async Task Gerissene_Serie_Behaelt_Ihre_Stufe()
    {
        const string pin = "8642";
        var start = Today.AddDays(-8); // 2026-11-10, a Tuesday
        var childId = await ChildWithCompleteDaysAsync(start, Days(start, 5), pin);
        var child = await TestApi.ChildAsync(factory, childId, pin);

        var all = await (await child.GetAsync("/api/v1/student/me/achievement-ladder")).Content.ReadFromJsonAsync<JsonElement>();
        var streak = all.EnumerateArray().Single(l => l.GetProperty("metric").GetString() == "StreakDays");
        Assert.Equal(0, streak.GetProperty("current").GetInt32());
        Assert.Equal(1, streak.GetProperty("level").GetInt32());
        Assert.Equal(10, streak.GetProperty("nextThreshold").GetInt32());

        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<GamificationService>().AwardDayLadderAsync(childId, Today, CancellationToken.None);
        Assert.Contains((ProgressMetric.StreakDays, 5), DayRungs(childId));
    }

    /// <summary>The ladder is the child's own view: a supervisor token (no child id) gets 403.</summary>
    [Fact]
    public async Task Leiter_Ist_Nur_Fuer_Das_Kind()
    {
        var father = await TestApi.AdultAsync(factory);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await father.GetAsync("/api/v1/student/me/achievement-ladder")).StatusCode);
    }

    /// <summary>
    /// The longest streak counts consecutive days only: three met days, one missed, three met again (six complete days,
    /// longest streak 3). Red when the run does not reset on a missed day - the streak rung 5 would show reached.
    /// </summary>
    [Fact]
    public async Task Unterbrochene_Tage_Sind_Keine_Serie()
    {
        const string pin = "8643";
        var start = Today.AddDays(-8);
        var childId = await ChildWithCompleteDaysAsync(start, Days(start, 3).Concat(Days(start.AddDays(4), 3)), pin);
        var child = await TestApi.ChildAsync(factory, childId, pin);

        var all = await (await child.GetAsync("/api/v1/student/me/achievement-ladder")).Content.ReadFromJsonAsync<JsonElement>();
        int Level(string metric) => all.EnumerateArray().Single(l => l.GetProperty("metric").GetString() == metric)
            .GetProperty("level").GetInt32();
        Assert.Equal(1, Level("DaysComplete"));
        Assert.Equal(0, Level("StreakDays"));
    }
}
