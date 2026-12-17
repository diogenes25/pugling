using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// The daily minimum practice time (B-5212): what counts, when a day is billed, and that the billing happens once. The
/// settlement is called with explicit days so no test depends on the weekday it runs on - the minimum is owed on Sundays too.
/// </summary>
public class StudyTimeTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 6, 10);

    private async Task<(HttpClient Father, int ChildId, int PlanId)> FreshChildAsync(string pin)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Zeit-Kind"), pin }));
        return (father, childId, await TestApi.CreateEmptyPlanAsync(father, childId));
    }

    private T WithDb<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private void Db(Action<PuglingDbContext> write)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        write(db);
        db.SaveChanges();
    }

    private void Enforce(int childId, DateOnly since, int? minutes = null, int? coins = null) => Db(db =>
    {
        var child = db.Children.Single(c => c.Id == childId);
        child.PlannerMode = PlannerMode.Enforced;
        child.PlannerSince = since;
        child.DailyStudyMinutes = minutes;
        child.StudyTimePenaltyCoins = coins;
        // A day is owed only under an active, running plan: the child's plan covers every day the tests settle.
        foreach (var plan in db.StudyPlans.Where(p => p.ChildId == childId))
            (plan.Active, plan.StartDate, plan.EndDate) = (true, since.AddDays(-60), null);
    });

    private void Practice(int planId, DateOnly day, int seconds, PlayMode mode = PlayMode.Lern, bool impersonated = false) =>
        Db(db => db.PracticeSessions.Add(new PracticeSession
        {
            StudyPlanId = planId,
            Day = day,
            ActiveSeconds = seconds,
            Mode = mode,
            Impersonated = impersonated,
        }));

    private async Task<int> SettleAsync(int childId, DateOnly today)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<StudyTimeService>().SettleAsync(childId, today, CancellationToken.None);
    }

    private List<StudyTimePenalty> Penalties(int childId) =>
        WithDb(db => db.StudyTimePenalties.Where(p => p.ChildId == childId).OrderBy(p => p.Day).ToList());

    [Fact]
    public async Task TagUnterDerMindestzeit_KostetDenStandardMalus_JederTagEinmal()
    {
        var (_, childId, planId) = await FreshChildAsync("8101");
        Enforce(childId, since: Today.AddDays(-3));
        Practice(planId, Today.AddDays(-2), 10 * 60);
        Practice(planId, Today.AddDays(-1), 30 * 60);
        var stampBefore = WithDb(db => db.Children.Single(c => c.Id == childId).ConcurrencyStamp);

        var charged = await SettleAsync(childId, Today);

        // Red if a day with 10 of 30 minutes, or one without any practice, went free, or the met day was charged.
        Assert.Equal(10, charged);
        Assert.Equal([Today.AddDays(-3), Today.AddDays(-2)], Penalties(childId).Select(p => p.Day));
        Assert.All(Penalties(childId), p => Assert.Equal(5, p.Points));
        Assert.Equal(600, Penalties(childId)[1].DoneSeconds);
        var entries = WithDb(db => db.ChildPointsEntries.Where(e => e.ChildId == childId).ToList());
        Assert.Equal(2, entries.Count);
        Assert.All(entries, e => Assert.Equal((PointKind.GoalPenalty, -5), (e.Kind, e.Amount)));
        Assert.Contains(entries, e => e.Reason == "Mindestlernzeit am 8.6. nicht erreicht (10 von 30 Min.)");
        // Red if the booking forgot the wallet invariant: a parallel purchase would then overdraw unnoticed.
        Assert.NotEqual(stampBefore, WithDb(db => db.Children.Single(c => c.Id == childId).ConcurrencyStamp));
    }

    [Fact]
    public async Task ZweiteAbrechnung_BuchtNichtNochmal()
    {
        var (_, childId, _) = await FreshChildAsync("8102");
        Enforce(childId, since: Today.AddDays(-2));
        Assert.Equal(10, await SettleAsync(childId, Today));

        // Red if the idempotency key were missing: every login would charge the same days again.
        Assert.Equal(0, await SettleAsync(childId, Today));
        Assert.Equal(2, Penalties(childId).Count);
        Assert.Equal(2, WithDb(db => db.ChildPointsEntries.Count(e => e.ChildId == childId)));
    }

    [Fact]
    public async Task GenauDieMindestzeit_ReichtUndEineSekundeWenigerNicht()
    {
        var (_, childId, planId) = await FreshChildAsync("8103");
        Enforce(childId, since: Today.AddDays(-2));
        Practice(planId, Today.AddDays(-2), 30 * 60);
        Practice(planId, Today.AddDays(-1), 30 * 60 - 1);

        await SettleAsync(childId, Today);

        // Red if the comparison were strict: the exact minimum would be charged, or the missing second would not.
        Assert.Equal([Today.AddDays(-1)], Penalties(childId).Select(p => p.Day));
    }

    [Fact]
    public async Task ZeitAllerSitzungenDesTagesZaehltZusammen_AuchDasFreieUeben()
    {
        var (_, childId, planId) = await FreshChildAsync("8104");
        Enforce(childId, since: Today.AddDays(-1));
        Practice(planId, Today.AddDays(-1), 10 * 60);
        Practice(planId, Today.AddDays(-1), 5 * 60, PlayMode.Frei);
        Practice(planId, Today.AddDays(-1), 15 * 60, PlayMode.Info);

        // Red if only the first session, or only graded rounds, counted: free practice is practice (decision 5).
        Assert.Equal(0, await SettleAsync(childId, Today));
    }

    [Fact]
    public async Task TurmzeitZaehltNicht()
    {
        var (_, childId, _) = await FreshChildAsync("8105");
        Enforce(childId, since: Today.AddDays(-1));
        Db(db => db.TowerGameRuns.Add(new TowerGameRun
        {
            ChildId = childId,
            Day = Today.AddDays(-1),
            StartedAt = DateTime.UtcNow,
            LastBeatAt = DateTime.UtcNow,
            PlayedSeconds = 3 * 3600,
        }));

        // Red if the tower's play time were added to the practice time: an hour of game would pay for the lessons.
        Assert.Equal(5, await SettleAsync(childId, Today));
    }

    [Fact]
    public async Task ZeitEinesAnderenKindesOderTagesZaehltNicht()
    {
        var (_, childId, planId) = await FreshChildAsync("8106");
        var (_, otherId, otherPlan) = await FreshChildAsync("8107");
        Enforce(childId, since: Today.AddDays(-1));
        Practice(otherPlan, Today.AddDays(-1), 3600);
        Practice(planId, Today.AddDays(-2), 3600);
        Practice(planId, Today, 3600);

        // Red if the sum ignored the child or the day: the other's hour or the neighbouring days would cover this day.
        Assert.Equal(5, await SettleAsync(childId, Today));
        Assert.Empty(Penalties(otherId));
    }

    [Fact]
    public async Task OhneErzwungenenPlaner_KostetDieMindestzeitNichts()
    {
        var (_, childId, _) = await FreshChildAsync("8108");
        Db(db => db.Children.Single(c => c.Id == childId).PlannerMode = PlannerMode.Shadow);

        // Red if the minimum were billed without the supervisor having switched the planner to enforced.
        Assert.Equal(0, await SettleAsync(childId, Today));
        Assert.Empty(Penalties(childId));
    }

    [Fact]
    public async Task VorDemStichtag_WirdNichtAbgerechnet_DerStichtagSelbstSchon()
    {
        var (_, childId, _) = await FreshChildAsync("8109");
        Enforce(childId, since: Today.AddDays(-2));

        await SettleAsync(childId, Today);

        // Red if switching the planner on billed the days before it: the first login would punish the past.
        Assert.Equal([Today.AddDays(-2), Today.AddDays(-1)], Penalties(childId).Select(p => p.Day));
    }

    [Fact]
    public async Task HeuteWirdErstNachTagesendeAbgerechnet()
    {
        var (_, childId, _) = await FreshChildAsync("8110");
        Enforce(childId, since: Today);

        // Red if the running day were judged: the child still has the evening to learn.
        Assert.Equal(0, await SettleAsync(childId, Today));
    }

    [Fact]
    public async Task NurDieLetztenVierzehnTageWerdenNachgeholt()
    {
        var (_, childId, _) = await FreshChildAsync("8111");
        Enforce(childId, since: Today.AddDays(-40));

        await SettleAsync(childId, Today);

        // Red if the lookback were missing (40 days of debt) or off by one against the other settlements.
        Assert.Equal(14, Penalties(childId).Count);
        Assert.Equal(Today.AddDays(-14), Penalties(childId)[0].Day);
    }

    [Fact]
    public async Task EinTagInDerPause_KostetNichts()
    {
        var (_, childId, _) = await FreshChildAsync("8112");
        Enforce(childId, since: Today.AddDays(-3));
        Db(db => db.ChildPauses.Add(new ChildPause { ChildId = childId, From = Today.AddDays(-3), Until = Today.AddDays(-2), Note = "krank" }));

        await SettleAsync(childId, Today);

        // Red if an ill child were charged for the days of its pause.
        Assert.Equal([Today.AddDays(-1)], Penalties(childId).Select(p => p.Day));
    }

    [Fact]
    public async Task EigeneWerteDesKindes_ErsetzenDenStandard()
    {
        var (_, childId, planId) = await FreshChildAsync("8113");
        Enforce(childId, since: Today.AddDays(-2), minutes: 10, coins: 3);
        Practice(planId, Today.AddDays(-2), 10 * 60);

        // Red if the child's minutes or coins were ignored for the default: 10 minutes are enough, the other day costs 3.
        Assert.Equal(3, await SettleAsync(childId, Today));
        Assert.Equal(3, Assert.Single(Penalties(childId)).Points);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(30, 0)]
    public async Task NullMinutenOderNullMuenzen_SchaltenDenMalusAus(int minutes, int coins)
    {
        var (_, childId, _) = await FreshChildAsync($"82{minutes}{coins}");
        Enforce(childId, since: Today.AddDays(-2), minutes: minutes, coins: coins);

        // Red if 0 meant "use the default": the supervisor could not switch the minimum or its price off.
        Assert.Equal(0, await SettleAsync(childId, Today));
        Assert.Empty(Penalties(childId));
    }

    [Fact]
    public async Task Login_BuchtDenMalusVorDemErstenBlickAufsGuthaben()
    {
        var (father, childId, _) = await FreshChildAsync("8120");
        using var scope = factory.Services.CreateScope();
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        Enforce(childId, since: today.AddDays(-2));
        await TestApi.GiftCoinsAsync(father, childId, 50);

        var child = await TestApi.ChildAsync(factory, childId, "8120");

        // Red if the login did not settle the minimum time: the child would see the full balance on its first look.
        Assert.Equal(2, Penalties(childId).Count);
        var coins = await (await child.GetAsync("/api/v1/student/me/points")).Content.ReadFromJsonAsync<WalletResponse>();
        Assert.Equal(40, coins!.Coins);
    }

    [Fact]
    public async Task KindSiehtDieRestzeit_NurSeineEigeneAktiveZeitHeute()
    {
        var (_, childId, planId) = await FreshChildAsync("8121");
        using (var scope = factory.Services.CreateScope())
            Practice(planId, scope.ServiceProvider.GetRequiredService<LearningDay>().Today, 12 * 60);
        var child = await TestApi.ChildAsync(factory, childId, "8121");

        var view = await child.GetFromJsonAsync<StudyTimeResponse>("/api/v1/student/me/study-time");

        // Red if the endpoint left out the default (30), the done seconds or the remainder.
        Assert.Equal((30, 5, 720, 1080, false), (view!.RequiredMinutes, view.PenaltyCoins, view.DoneSeconds, view.RemainingSeconds, view.Met));
    }

    [Fact]
    public async Task Vater_StelltMindestzeitEin_NullIstStandard_UngueltigIstAbgelehnt()
    {
        var (father, childId, _) = await FreshChildAsync("8122");
        var url = $"/api/v1/supervisor/children/{childId}/study-time";

        var set = await father.PutAsJsonAsync(url, new SetStudyTimeDto(45, 8));
        var own = await set.Content.ReadFromJsonAsync<StudyTimeResponse>();
        var bad = await father.PutAsJsonAsync(url, new SetStudyTimeDto(601, null));
        var badCoins = await father.PutAsJsonAsync(url, new SetStudyTimeDto(null, -1));
        var read = await father.GetFromJsonAsync<StudyTimeResponse>(url);
        var reset = await (await father.PutAsJsonAsync(url, new SetStudyTimeDto(null, null))).Content.ReadFromJsonAsync<StudyTimeResponse>();

        // Red if the put stored nothing, kept an out-of-range value, or "null" did not return to the server default.
        Assert.Equal((45, 8), (own!.RequiredMinutes, own.PenaltyCoins));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badCoins.StatusCode);
        Assert.Equal((45, 8), (read!.RequiredMinutes, read.PenaltyCoins));
        Assert.Equal((30, 5), (reset!.RequiredMinutes, reset.PenaltyCoins));
    }

    [Fact]
    public async Task FremdesKind_IstFuerDenVaterNichtErreichbar()
    {
        var (_, otherId, _) = await FreshChildAsync("8123");
        var stranger = await TestApi.AdultAsync(factory, await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync(
            "/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Fremder"), pin = "8124" })), "8124");

        var res = await stranger.GetAsync($"/api/v1/supervisor/children/{otherId}/study-time");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task RundeImNamenDesKindes_ZaehltNichtFuerDieMindestzeit()
    {
        var (_, childId, planId) = await FreshChildAsync("8130");
        Enforce(childId, since: Today.AddDays(-1));
        Practice(planId, Today.AddDays(-1), 3600, impersonated: true);

        // Red if the global query filter on practice rounds went (B-1442): a round the supervisor played as the child would then cover the child's own minimum.
        Assert.Equal(5, await SettleAsync(childId, Today));
    }

    [Fact]
    public async Task NurEinGesetzterWert_DerAndereBleibtBeimStandard()
    {
        var (_, minutesOnly, _) = await FreshChildAsync("8131");
        var (_, coinsOnly, coinsPlan) = await FreshChildAsync("8132");
        Enforce(minutesOnly, since: Today.AddDays(-1), minutes: 10, coins: null);
        Enforce(coinsOnly, since: Today.AddDays(-1), minutes: null, coins: 3);
        Practice(coinsPlan, Today.AddDays(-1), 20 * 60);

        // Red if the two fallbacks were swapped or merged: 10 min owed at the default 5 coins, and 20 of the default 30 min at 3 coins.
        Assert.Equal(5, await SettleAsync(minutesOnly, Today));
        Assert.Equal(3, await SettleAsync(coinsOnly, Today));
    }

    [Fact]
    public async Task Heartbeat_KannNicht_MehrZeitGutschreiben_AlsSeitDemStartVergangenIst()
    {
        var father = await TestApi.AdultAsync(factory);
        var (_, childId, _) = await FreshChildAsync("8133");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var child = await TestApi.ChildAsync(factory, childId, "8133");
        var sid = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var url = $"{TestApi.PracticeBase(planId, positionId)}/{sid}/heartbeat";

        // A script looping full beats right after the start...
        for (var i = 0; i < 15; i++)
            (await child.PostAsJsonAsync(url, new { seconds = 120, active = true })).EnsureSuccessStatusCode();
        var burst = WithDb(db => db.PracticeSessions.Single(x => x.Id == sid).ActiveSeconds);
        // ... and after a real minute passed, one more.
        TestApi.BackdateSession(factory, sid, 60);
        (await child.PostAsJsonAsync(url, new { seconds = 120, active = true })).EnsureSuccessStatusCode();
        var later = WithDb(db => db.PracticeSessions.Single(x => x.Id == sid).ActiveSeconds);

        // Red if the beats were only clamped per call: 15 beats would have credited 1800 s in a second.
        Assert.InRange(burst, 0, 10);
        // Red if the wall-clock cap were gone (120) or the credit lost (burst only): a minute of real time credits that minute.
        Assert.InRange(later, 60, 70);
    }

    [Fact]
    public async Task Rollen_KindLiestNurSeins_NurDerVaterStelltEin()
    {
        var (father, childId, _) = await FreshChildAsync("8134");
        var child = await TestApi.ChildAsync(factory, childId, "8134");

        var childPut = await child.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/study-time", new SetStudyTimeDto(0, 0));
        var fatherRead = await father.GetAsync("/api/v1/student/me/study-time");
        var anonymous = await factory.CreateClient().GetAsync("/api/v1/student/me/study-time");

        // Red if a child could switch its own minimum off, or a father (no child claim) read a child's view.
        Assert.Equal(HttpStatusCode.Forbidden, childPut.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, fatherRead.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task ShopKauf_BuchtDenMalusVorDerGuthabenPruefung()
    {
        var (father, childId, _) = await FreshChildAsync("8135");
        using var scope = factory.Services.CreateScope();
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        var child = await TestApi.ChildAsync(factory, childId, "8135");
        Enforce(childId, since: today.AddDays(-2)); // after the login above: only the purchase can settle these days
        await TestApi.GiftCoinsAsync(father, childId, 50);
        var listing = await TestApi.CreateShopListingAsync(father, TestApi.UniqueName("ZT"), coinPrice: 45, unitsPerPurchase: 1, stock: 5);

        var buy = await child.PostAsJsonAsync($"/api/v1/student/me/shop/listings/{listing}/purchase", new { });

        // Red if the purchase did not settle first: 50 coins would cover 45, though two missed days cost 10.
        Assert.Equal(2, Penalties(childId).Count);
        Assert.False(buy.IsSuccessStatusCode, "the purchase must see the balance after the penalty");
    }

    [Fact]
    public async Task VorDemTagDerInbetriebnahme_WirdNichtsNachgeholt()
    {
        var (_, childId, _) = await FreshChildAsync("8140");
        Enforce(childId, since: Today.AddDays(-5));
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var service = new StudyTimeService(sp.GetRequiredService<PuglingDbContext>(), sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<DutyCalendar>(), Options.Create(new StudyTimeOptions { InForceFrom = Today.AddDays(-1) }));

        await service.SettleAsync(childId, Today, CancellationToken.None);

        // Red if the go-live floor were ignored: a planner enforced before the minimum existed would bill five days of no rule.
        Assert.Equal([Today.AddDays(-1)], Penalties(childId).Select(p => p.Day));
    }

    [Fact]
    public async Task OhneAktivenLaufendenPlan_KostetDerTagNichts()
    {
        var (_, childId, _) = await FreshChildAsync("8141");
        var (_, inactiveId, _) = await FreshChildAsync("8142");
        Enforce(childId, since: Today.AddDays(-4));
        Enforce(inactiveId, since: Today.AddDays(-4));
        Db(db =>
        {
            db.StudyPlans.Single(p => p.ChildId == childId).EndDate = Today.AddDays(-3);
            db.StudyPlans.Single(p => p.ChildId == inactiveId).Active = false;
        });

        await SettleAsync(childId, Today);
        await SettleAsync(inactiveId, Today);

        // Red if a day without a plan were billed: with nothing to practice the child could not meet the minimum.
        Assert.Equal([Today.AddDays(-4), Today.AddDays(-3)], Penalties(childId).Select(p => p.Day));
        Assert.Empty(Penalties(inactiveId));
    }

    [Fact]
    public async Task VaterAendertDieWerte_GeschlosseneTageNachAltenWerten_NeueErstAbHeute()
    {
        var (father, childId, planId) = await FreshChildAsync("8143");
        DateOnly today;
        using (var scope = factory.Services.CreateScope())
            today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        Enforce(childId, since: today.AddDays(-2));
        Practice(planId, today.AddDays(-1), 35 * 60);

        (await father.PutAsJsonAsync($"/api/v1/supervisor/children/{childId}/study-time", new SetStudyTimeDto(45, 8)))
            .EnsureSuccessStatusCode();
        var closed = Penalties(childId);
        await SettleAsync(childId, today.AddDays(2));

        // Red if the closed days waited for the new values: yesterday's 35 of the old 30 minutes would cost 8 coins, the empty
        // day 8 instead of 5.
        Assert.Equal([(today.AddDays(-2), 5)], closed.Select(p => (p.Day, p.Points)));
        Assert.Equal(today, WithDb(db => db.Children.Single(c => c.Id == childId).StudyTimeSince));
        // Red if the new values did not apply from today on.
        Assert.Equal([(today.AddDays(-2), 5), (today, 8), (today.AddDays(1), 8)], Penalties(childId).Select(p => (p.Day, p.Points)));
    }

    [Fact]
    public async Task Heartbeat_EineLiegengelasseneRunde_BringtNurEinenBeat_ParalleleRundenTeilenDieZeit()
    {
        var father = await TestApi.AdultAsync(factory);
        var (_, childId, _) = await FreshChildAsync("8144");
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var child = await TestApi.ChildAsync(factory, childId, "8144");
        var first = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        TestApi.BackdateSession(factory, first, 3600);
        var second = WithDb(db =>
        {
            var s = db.PracticeSessions.Single(x => x.Id == first);
            var copy = new PracticeSession { StudyPlanId = s.StudyPlanId, PlanPositionId = s.PlanPositionId, Day = s.Day, StartedAt = s.StartedAt };
            db.PracticeSessions.Add(copy);
            db.SaveChanges();
            return copy.Id;
        });
        string Url(int sid) => $"{TestApi.PracticeBase(planId, positionId)}/{sid}/heartbeat";
        int Active(int sid) => WithDb(db => db.PracticeSessions.Single(x => x.Id == sid).ActiveSeconds);

        // A round open for an hour, then a script beating it 15 times...
        for (var i = 0; i < 15; i++)
            (await child.PostAsJsonAsync(Url(first), new { seconds = 120, active = true })).EnsureSuccessStatusCode();
        // ... and a second round of the same hour beaten right after.
        (await child.PostAsJsonAsync(Url(second), new { seconds = 120, active = true })).EnsureSuccessStatusCode();

        // Red if the cap counted from the round's start: the idle hour would let the 15 beats credit 1800 s.
        Assert.InRange(Active(first), 120, 130);
        // Red if the cap were per round: the parallel round would credit another 120 s of the same wall-clock time.
        Assert.InRange(Active(second), 0, 10);
    }
}
