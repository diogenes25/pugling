using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// Checks missions (time-bound goals) and awards (badges): server-side evaluation of the
/// metrics from the position engine, idempotent reward (exactly once per period/award)
/// and the child's view under <c>api/me/missions</c> resp. <c>api/me/achievements</c>.
/// </summary>
public class GamificationTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    // Combo off (threshold 0), so that only mission/achievement points show up.
    private async Task<(int planId, int positionId, int sessionId)> SetupAsync(bool introduced = true)
    {
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.SelfAssess,
            comboThreshold: 0, introduced: introduced);
        var child = await TestApi.ChildAsync(factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        return (planId, positionId, sessionId);
    }

    private static Task ReviewAsync(HttpClient child, int planId, int positionId, int sid, int itemIndex) =>
        TestApi.PositionReviewAsync(child, planId, positionId, sid, itemIndex, wasKnown: true);

    private static async Task<int> CountPointReasonAsync(HttpClient child, string reason)
    {
        var entries = await (await child.GetAsync("/api/v1/student/me/points/entries")).Content.ReadFromJsonAsync<JsonElement>();
        return entries.EnumerateArray()
            .Count(e => e.GetProperty("reason").GetString() == reason);
    }

    [Fact]
    public async Task Mission_BeiZielerreichung_EinmaligBelohnt_UndAlsErfuelltSichtbar()
    {
        var father = await TestApi.AdultAsync(factory);
        var missionTitle = "TEST Tagesziel 2 Treffer";
        await father.PostAsJsonAsync("/api/v1/supervisor/children/1/missions", new
        {
            title = missionTitle,
            metric = "CorrectReviews",
            target = 2,
            period = "Daily",
            rewardPoints = 25,
        });

        var (planId, positionId, sid) = await SetupAsync();
        var child = await TestApi.ChildAsync(factory);

        await ReviewAsync(child, planId, positionId, sid, 0);
        await ReviewAsync(child, planId, positionId, sid, 1); // goal (2) reached → evaluation after the review

        var missions = await (await child.GetAsync("/api/v1/student/me/missions")).Content.ReadFromJsonAsync<JsonElement>();
        var mine = missions.EnumerateArray().First(m => m.GetProperty("title").GetString() == missionTitle);
        JsonAssert.True(mine, "completed");

        // Rewarded exactly once - even after further hits (idempotent per day).
        await ReviewAsync(child, planId, positionId, sid, 0);
        Assert.Equal(1, await CountPointReasonAsync(child, $"Mission erfüllt: {missionTitle}"));
    }

    /// <summary>
    /// The <b>one-off mission</b> (<c>OneOff</c>) has no period - its entry therefore carries
    /// <c>PeriodStart = null</c>, and that NULL is the discriminator of the two filtered unique indexes.
    /// The case needs a test of its own, because SQLite treats NULLs as <b>distinct</b>: if the index on
    /// <c>(MissionId, Period) WHERE PeriodStart IS NULL</c> went away, any number of one-off rewards would be
    /// allowed without anything turning red.
    /// <para>
    /// That is why the test checks <b>both</b>: that the evaluation does not book twice (the existence check in
    /// the code) <i>and</i> that the database rejects a second entry (the hard guarantee). Checking only the
    /// first half is the failure class "rule tested, edge case open" - the test would stay green if exactly the
    /// safeguard it is meant to prove were missing.
    /// </para>
    /// </summary>
    [Fact]
    public async Task Einmal_Mission_WirdNichtDoppeltBelohnt_UndDieDatenbankHaeltDagegen()
    {
        var father = await TestApi.AdultAsync(factory);
        var missionTitle = "TEST Einmal 1 Treffer";
        var missionId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children/1/missions", new
        {
            title = missionTitle,
            metric = "CorrectReviews",
            target = 1,
            period = "OneOff",
            rewardPoints = 40,
        }));

        var (planId, positionId, sid) = await SetupAsync();
        var child = await TestApi.ChildAsync(factory);
        await ReviewAsync(child, planId, positionId, sid, 0); // goal (1) reached

        // Further hits pay nothing more - the existence check bites.
        await ReviewAsync(child, planId, positionId, sid, 1);
        Assert.Equal(1, await CountPointReasonAsync(child, $"Mission erfüllt: {missionTitle}"));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var gebucht = await db.MissionAwards.AsNoTracking().SingleAsync(a => a.MissionId == missionId);
        Assert.Equal(MissionPeriod.OneOff, gebucht.Period);
        Assert.Null(gebucht.PeriodStart); // no period - and exactly for that reason NULL

        // And the database allows no second one, although both rows carry NULL.
        db.MissionAwards.Add(new MissionAward
        {
            MissionId = missionId,
            Period = MissionPeriod.OneOff,
            PeriodStart = null,
            Points = 40,
        });
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Auszeichnung_BeiSchwelle_EinmaligVerliehen_UndAlsErreichtSichtbar()
    {
        var father = await TestApi.AdultAsync(factory);
        var title = "TEST Badge 1 Treffer";
        await father.PostAsJsonAsync("/api/v1/supervisor/children/1/achievements", new
        {
            title,
            icon = "⭐",
            metric = "CorrectReviews",
            threshold = 1,
            rewardPoints = 33,
        });

        var (planId, positionId, sid) = await SetupAsync();
        var child = await TestApi.ChildAsync(factory);
        await ReviewAsync(child, planId, positionId, sid, 0); // threshold (1) reached

        var listRes = await child.GetAsync("/api/v1/student/me/achievements");
        Assert.True(listRes.Headers.Contains("X-Total-Count")); // the list is paged
        var achievements = await listRes.Content.ReadFromJsonAsync<JsonElement>();
        var mine = achievements.EnumerateArray().First(a => a.GetProperty("title").GetString() == title);
        JsonAssert.True(mine, "earned");
        Assert.Equal("⭐", mine.GetProperty("icon").GetString());

        // The single view returns the same award; an unknown id → 404.
        var achievementId = mine.GetProperty("id").GetInt32();
        var single = await (await child.GetAsync($"/api/v1/student/me/achievements/{achievementId}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(title, single.GetProperty("title").GetString());
        JsonAssert.True(single, "earned");
        Assert.Equal(HttpStatusCode.NotFound,
            (await child.GetAsync("/api/v1/student/me/achievements/999999")).StatusCode);

        // Granted exactly once, even after further hits.
        await ReviewAsync(child, planId, positionId, sid, 1);
        Assert.Equal(1, await CountPointReasonAsync(child, $"Auszeichnung erreicht: {title}"));
    }

    /// <summary>
    /// B-97: An award is unique per (child, metric, threshold). Without a pre-check both write paths run
    /// straight into the unique index, and the supervisor gets a 500 with a half-written state instead of a
    /// conflict he can act on - the metric and the threshold are exactly what he would change.
    /// </summary>
    [Fact]
    public async Task Auszeichnung_MitVorhandenerSchwelle_Liefert409_AufBeidenSchreibwegen()
    {
        var father = await TestApi.AdultAsync(factory);
        var url = "/api/v1/supervisor/children/1/achievements";
        var metric = "MinutesPracticed";
        var threshold = 4711; // outside the seeded thresholds, so the case stands on its own

        var first = await father.PostAsJsonAsync(url, new
        {
            title = $"TEST B-97 erste {Guid.NewGuid():N}",
            icon = "⭐",
            metric,
            threshold,
            rewardPoints = 5,
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // Same metric, same threshold, different title - the title is not part of the index.
        var duplicate = await father.PostAsJsonAsync(url, new
        {
            title = $"TEST B-97 zweite {Guid.NewGuid():N}",
            icon = "🏆",
            metric,
            threshold,
            rewardPoints = 9,
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("duplicate_achievement",
            (await duplicate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // The PATCH path is narrower - `UpdateAchievementDto` carries no metric, so the collision is only
        // reachable by moving the threshold onto another award of the SAME metric - but it is just as open.
        var other = await TestApi.IdAsync(await father.PostAsJsonAsync(url, new
        {
            title = $"TEST B-97 dritte {Guid.NewGuid():N}",
            icon = "🥇",
            metric,
            threshold = threshold + 1,
            rewardPoints = 5,
        }));
        var moved = await father.PatchAsJsonAsync($"{url}/{other}", new { threshold });
        Assert.Equal(HttpStatusCode.Conflict, moved.StatusCode);
        Assert.Equal("duplicate_achievement",
            (await moved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // The rejected PATCH leaves the award untouched, and a PATCH that keeps its own threshold stays legal
        // (the row must not collide with itself).
        var list = await (await father.GetAsync(url)).Content.ReadFromJsonAsync<JsonElement>();
        var unchanged = list.EnumerateArray().First(a => a.GetProperty("id").GetInt32() == other);
        Assert.Equal(threshold + 1, unchanged.GetProperty("threshold").GetInt32());
        Assert.Equal(HttpStatusCode.OK,
            (await father.PatchAsJsonAsync($"{url}/{other}", new { threshold = threshold + 1, rewardPoints = 7 })).StatusCode);
    }

    [Fact]
    public async Task Mission_NeueWoerter_ZaehltErstmalsEingefuehrteInhalte()
    {
        var father = await TestApi.AdultAsync(factory);
        var missionTitle = "TEST 2 neue Wörter";
        await father.PostAsJsonAsync("/api/v1/supervisor/children/1/missions", new
        {
            title = missionTitle,
            metric = "NewWords",
            target = 2,
            period = "Daily",
            rewardPoints = 15,
        });

        // Never-seen words: their first round is the introduction (B-419), and that is what the metric counts.
        var (planId, positionId, sid) = await SetupAsync(introduced: false);
        var child = await TestApi.ChildAsync(factory);

        // Working on two so far unknown contents for the first time → 2 words introduced today (ProgressMetric.NewWords).
        await ReviewAsync(child, planId, positionId, sid, 0);
        await ReviewAsync(child, planId, positionId, sid, 1);

        var missions = await (await child.GetAsync("/api/v1/student/me/missions")).Content.ReadFromJsonAsync<JsonElement>();
        var mine = missions.EnumerateArray().First(m => m.GetProperty("title").GetString() == missionTitle);
        JsonAssert.True(mine, "completed");
    }

    [Fact]
    public async Task Mission_GeuebteMinuten_ZaehltAktiveSekunden()
    {
        var father = await TestApi.AdultAsync(factory);
        var missionTitle = "TEST 1 Minute geübt";
        await father.PostAsJsonAsync("/api/v1/supervisor/children/1/missions", new
        {
            title = missionTitle,
            metric = "MinutesPracticed",
            target = 1,
            period = "Daily",
            rewardPoints = 10,
        });

        var (planId, positionId, sid) = await SetupAsync();
        var child = await TestApi.ChildAsync(factory);

        // Credit 120 active seconds (= 2 minutes, ProgressMetric.MinutesPracticed = sum/60) …
        TestApi.BackdateSession(factory, sid, 600);
        (await child.PostAsJsonAsync($"{TestApi.PracticeBase(planId, positionId)}/{sid}/heartbeat",
            new { seconds = 120, active = true })).EnsureSuccessStatusCode();
        // … the mission evaluation runs when the session ends.
        (await child.PostAsJsonAsync($"{TestApi.PracticeBase(planId, positionId)}/{sid}/end", new { })).EnsureSuccessStatusCode();

        var missions = await (await child.GetAsync("/api/v1/student/me/missions")).Content.ReadFromJsonAsync<JsonElement>();
        var mine = missions.EnumerateArray().First(m => m.GetProperty("title").GetString() == missionTitle);
        JsonAssert.True(mine, "completed");
    }

    [Fact]
    public async Task Missionen_NurEigene_FremdesKindBekommt404()
    {
        var father = await TestApi.AdultAsync(factory);
        // Child 999 does not belong to the adult → the ChildOwnershipFilter returns 404 (no enumeration).
        var res = await father.GetAsync("/api/v1/supervisor/children/999/missions");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, res.StatusCode);
    }
}
