using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1694: a position the supervisor links to a class test - by hand, script or client - ends with that test like the
/// preparation the server makes itself (B-752): daily and weekly alike, also for a test with window 0, and the week the test
/// cuts short costs no penalty. Same frozen Monday as <see cref="VorbereitungsPflichtTests"/>.
/// </summary>
public class VorbereitungEndetMitDerArbeitTests : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory factory;

    private static readonly DateTimeOffset Start = new(2030, 3, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly D = DateOnly.FromDateTime(Start.UtcDateTime);

    public VorbereitungEndetMitDerArbeitTests(PuglingWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(Start);
    }

    private sealed record Kind(HttpClient Father, int ChildId, string Pin, int SubjectId, int PlanId);

    private async Task<Kind> KindAsync(HttpClient? father = null)
    {
        father ??= await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Bezug-Kind"), pin }));
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Englisch-Plan", subjectId, durationDays = 60 }));
        return new Kind(father, childId, pin, subjectId, planId);
    }

    private Task<int> UebungAsync(HttpClient father) => TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de",
        [.. Enumerable.Range(1, 3).Select(i => ($"word{i}-{Guid.NewGuid():N}"[..14], $"Wort{i}"))]);

    /// <summary>A class test; window 0 and no bundle unless given - the shape of Theodor's test of 2026-12-07.</summary>
    private async Task<int> ArbeitAsync(Kind k, DateOnly date, int window = 0, int[]? exerciseIds = null, int? childId = null,
        int? subjectId = -1)
    {
        var res = await k.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = childId ?? k.ChildId,
            title = "Englischarbeit",
            scheduledDate = date.ToString("yyyy-MM-dd"),
            subjectId = subjectId == -1 ? k.SubjectId : subjectId,
            exerciseIds = exerciseIds ?? [],
            prepWindowDays = window,
        });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
    }

    private string PositionenUrl(Kind k) => $"/api/v1/supervisor/study-plans/{k.PlanId}/positions";

    private async Task<HttpResponseMessage> AnlegenAsync(Kind k, int exerciseId, string cadence, int? arbeit, int penalty = 2) =>
        await k.Father.PostAsJsonAsync(PositionenUrl(k), new
        {
            exerciseId,
            cadence,
            penaltyCoins = penalty,
            allowShortList = true,
            sourceKlassenarbeitId = arbeit,
        });

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task ProblemAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        Assert.Equal(status, res.StatusCode);
        Assert.Equal(code, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private Task<HttpResponseMessage> AendernAsync(Kind k, int positionId, object patch) =>
        k.Father.PatchAsJsonAsync($"{PositionenUrl(k)}/{positionId}", patch);

    private static DateOnly? Bis(JsonElement pos) =>
        pos.GetProperty("dutyUntil").ValueKind == JsonValueKind.Null ? null : DateOnly.Parse(pos.GetProperty("dutyUntil").GetString()!);

    private static int? Bezug(JsonElement pos) =>
        pos.GetProperty("sourceKlassenarbeitId").ValueKind == JsonValueKind.Null ? null : pos.GetProperty("sourceKlassenarbeitId").GetInt32();

    private Task<HttpClient> LoginAsync(Kind k) => TestApi.ChildAsync(factory, k.ChildId, k.Pin);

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

    private PlanPosition Position(int id) => Read(db => db.PlanPositions.Single(p => p.Id == id));

    /// <summary>B-535: penalties start with the child's first play in the plan - an unpassed attempt on the day.</summary>
    private void GespieltAm(int planId, int positionId, DateOnly day) => Db(db => db.TestAttempts.Add(new TestAttempt
    {
        StudyPlanId = planId,
        PlanPositionId = positionId,
        Day = day,
        StartedAt = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
    }));

    /// <summary>A graded attempt on <paramref name="day"/> that meets the goal (B-535).</summary>
    private void BestandenAm(int planId, int positionId, DateOnly day) => Db(db => db.TestAttempts.Add(new TestAttempt
    {
        StudyPlanId = planId,
        PlanPositionId = positionId,
        Day = day,
        Passed = true,
        Graded = true,
        StartedAt = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
        CompletedAt = day.ToDateTime(new TimeOnly(10, 5), DateTimeKind.Utc),
    }));

    private int Strafen(int childId) => Read(db => db.ChildPointsEntries
        .Where(e => e.ChildId == childId && e.Kind == PointKind.GoalPenalty).Sum(e => (int?)e.Amount) ?? 0);

    private void Vorspulen(int days) => factory.Clock.Advance(TimeSpan.FromDays(days));

    // ---- AK 1 + AK 3: the link in the contract, window 0 ----

    /// <summary>
    /// AK 1 + AK 3 (decision 4): a daily position linked on POST to a test with window 0 shows the link and ends the day
    /// before the test - in the response, before any login. Red when the POST drops the link, and red when the reconcile
    /// only looks at started tests in their window (the end would then be "closed today", D-1).
    /// </summary>
    [Fact]
    public async Task Post_Mit_Bezug_Zeigt_Bezug_Und_Ende_Auch_Bei_Fenster_Null()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(3));

        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit));

        Assert.Equal(arbeit, Bezug(pos));
        Assert.Equal(D.AddDays(2), Bis(pos));
        Assert.Equal(GoalCadence.Daily, Position(pos.GetProperty("id").GetInt32()).CadenceUntil);
    }

    /// <summary>
    /// AK 1, the order of link and first login (brief: one test per order): linked after the child's login, the PATCH sets
    /// the end at once. The POST case above links before any login.
    /// </summary>
    [Fact]
    public async Task Patch_Bindet_Eine_Woechentliche_Position_Nach_Dem_Login()
    {
        var k = await KindAsync();
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", null));
        await LoginAsync(k);
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        Assert.Null(Bis(pos));

        var gebunden = await JsonAsync(await AendernAsync(k, pos.GetProperty("id").GetInt32(), new { sourceKlassenarbeitId = arbeit }));

        Assert.Equal(arbeit, Bezug(gebunden));
        Assert.Equal(D.AddDays(8), Bis(gebunden));
        Assert.Equal(GoalCadence.Weekly, Position(gebunden.GetProperty("id").GetInt32()).CadenceUntil);
    }

    /// <summary>AK 1: a test of another child - POST and PATCH both refuse it with validation_error and store nothing.</summary>
    [Fact]
    public async Task Arbeit_Eines_Anderen_Kindes_Wird_Abgewiesen()
    {
        var k = await KindAsync();
        var bruder = await KindAsync(k.Father);
        var fremd = await ArbeitAsync(k, D.AddDays(3), childId: bruder.ChildId);
        var ex = await UebungAsync(k.Father);

        var post = await AnlegenAsync(k, ex, "Daily", fremd);
        await ProblemAsync(post, HttpStatusCode.BadRequest, "validation_error");
        Assert.Empty(Read(db => db.PlanPositions.Where(p => p.StudyPlanId == k.PlanId).ToList()));

        var pos = await JsonAsync(await AnlegenAsync(k, ex, "Daily", null));
        var patch = await AendernAsync(k, pos.GetProperty("id").GetInt32(), new { sourceKlassenarbeitId = fremd });
        await ProblemAsync(patch, HttpStatusCode.BadRequest, "validation_error");
        Assert.Null(Position(pos.GetProperty("id").GetInt32()).SourceKlassenarbeitId);
    }

    /// <summary>
    /// AK 1: a test of the plan's child in another subject is refused; a test without a subject is accepted (the rule only
    /// judges where both carry one).
    /// </summary>
    [Fact]
    public async Task Arbeit_Eines_Anderen_Fachs_Wird_Abgewiesen_Ohne_Fach_Nicht()
    {
        var k = await KindAsync();
        var anderesFach = await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Latein") }));
        var fremdesFach = await ArbeitAsync(k, D.AddDays(3), subjectId: anderesFach);
        var ohneFach = await ArbeitAsync(k, D.AddDays(3), subjectId: null);
        var ex = await UebungAsync(k.Father);

        await ProblemAsync(await AnlegenAsync(k, ex, "Daily", fremdesFach), HttpStatusCode.BadRequest,
            "validation_error");
        var pos = await JsonAsync(await AnlegenAsync(k, ex, "Daily", ohneFach));
        Assert.Equal(D.AddDays(2), Bis(pos));
    }

    /// <summary>
    /// AK 1: clearSourceKlassenarbeit empties the link and ends nothing - the running end set by the link goes, the duty runs
    /// on without one. Red when the switch is ignored, and red when it closes the duty (an end of today or before).
    /// </summary>
    [Fact]
    public async Task Schalter_Leert_Den_Bezug_Und_Beendet_Nichts()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(3));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit));

        var geloest = await JsonAsync(await AendernAsync(k, pos.GetProperty("id").GetInt32(),
            new { sourceKlassenarbeitId = arbeit, clearSourceKlassenarbeit = true }));

        Assert.Null(Bezug(geloest));
        Assert.Null(Bis(geloest));
        Vorspulen(1);
        await LoginAsync(k); // no reconcile brings the end back
        Assert.Null(Position(pos.GetProperty("id").GetInt32()).DutyUntil);
    }

    /// <summary>
    /// AK 1, "nothing backwards": after the test the duty's end lies in the past; unlinking then keeps it - the position does
    /// not start owing again for the days since. Red when the switch clears every end.
    /// </summary>
    [Fact]
    public async Task Schalter_Nach_Der_Arbeit_Laesst_Das_Vergangene_Ende_Stehen()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(3));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit));
        Vorspulen(5);

        var geloest = await JsonAsync(await AendernAsync(k, pos.GetProperty("id").GetInt32(), new { clearSourceKlassenarbeit = true }));

        Assert.Null(Bezug(geloest));
        Assert.Equal(D.AddDays(2), Bis(geloest));
    }

    // ---- AK 2: daily and weekly end with the test; the cut week costs nothing ----

    /// <summary>
    /// AK 2, daily: a linked daily duty owes D, D+1, D+2 and nothing from the test day on. Red without the link (six days owed).
    /// </summary>
    [Fact]
    public async Task Taegliche_Gebundene_Position_Schuldet_Ab_Dem_Termintag_Nichts()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(3));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit, penalty: 2));
        GespieltAm(k.PlanId, pos.GetProperty("id").GetInt32(), D);

        Vorspulen(7);
        await LoginAsync(k);

        Assert.Equal(-6, Strafen(k.ChildId)); // D, D+1, D+2 - never the test day (D+3) or after
    }

    /// <summary>
    /// AK 2, weekly (decision 2): the test falls on the Wednesday of the second week. The first week is owed in full, the
    /// second one the test cuts short costs nothing, and later weeks nothing either. Red when weekly positions are left out of
    /// the reconcile (-12: every week), and red when the settlement only skips periods that begin after the end (-8).
    /// </summary>
    [Fact]
    public async Task Woechentliche_Gebundene_Position_Angebrochene_Letzte_Woche_Kostet_Nichts()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9)); // Wednesday of the second week
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit, penalty: 4));
        Assert.Equal(D.AddDays(8), Bis(pos));
        GespieltAm(k.PlanId, pos.GetProperty("id").GetInt32(), D);

        // Two logins: the settlement looks back 14 days, so the first week is settled on the Tuesday after it.
        Vorspulen(8);
        await LoginAsync(k);
        Vorspulen(14);
        await LoginAsync(k);

        Assert.Equal(-4, Strafen(k.ChildId));
    }

    /// <summary>AK 2, weekly: a moved date pulls the end of a linked weekly duty along at once, like a daily one (B-758).</summary>
    [Fact]
    public async Task Verschobener_Termin_Zieht_Das_Ende_Der_Woechentlichen_Pflicht_Nach()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit));

        (await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{arbeit}",
            new { scheduledDate = D.AddDays(12).ToString("yyyy-MM-dd") })).EnsureSuccessStatusCode();

        Assert.Equal(D.AddDays(11), Position(pos.GetProperty("id").GetInt32()).DutyUntil);
    }

    /// <summary>
    /// AK 2, weekly: a cancelled test closes a linked weekly duty by the rule of B-659 - its open week does not count, the
    /// duty ends the Sunday before. Red when weekly positions stay out of the reconcile (no end at all).
    /// </summary>
    [Fact]
    public async Task Abgesagte_Arbeit_Schliesst_Die_Woechentliche_Pflicht()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit));

        (await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{arbeit}", new { status = "Cancelled" }))
            .EnsureSuccessStatusCode();

        var p = Position(pos.GetProperty("id").GetInt32());
        Assert.Equal(D.AddDays(-1), p.DutyUntil);
        Assert.Equal(GoalCadence.Weekly, p.CadenceUntil);
    }

    /// <summary>
    /// AK 2: deleting a test that was never started (window 0) still closes the positions linked to it - the delete sets the
    /// link to null, so they must be closed before. Red with the old condition (only started tests are closed first): the
    /// position would keep its end of D+8 for good, with no link to follow a later change.
    /// </summary>
    [Fact]
    public async Task Geloeschte_Ungestartete_Arbeit_Schliesst_Die_Gebundene_Pflicht()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit));

        (await k.Father.DeleteAsync($"/api/v1/supervisor/class-tests/{arbeit}")).EnsureSuccessStatusCode();

        var p = Position(pos.GetProperty("id").GetInt32());
        Assert.Null(p.SourceKlassenarbeitId);
        Assert.Equal(D.AddDays(-1), p.DutyUntil);
    }

    /// <summary>
    /// AK 2, a neighbour writer (brief): switching a linked position from daily to weekly clears the span in the PATCH; the
    /// reconcile that follows sets it again, now for the weekly cadence. Red without the reconcile after the PATCH.
    /// </summary>
    [Fact]
    public async Task Taktungswechsel_Einer_Gebundenen_Position_Behaelt_Das_Ende()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit));

        var woechentlich = await JsonAsync(await AendernAsync(k, pos.GetProperty("id").GetInt32(), new { cadence = "Weekly" }));

        Assert.Equal(D.AddDays(8), Bis(woechentlich));
        Assert.Equal(GoalCadence.Weekly, Position(pos.GetProperty("id").GetInt32()).CadenceUntil);
    }

    /// <summary>
    /// AK 2, the shown price (B-1022 mirrors the settlement): in the week the test cuts short, the child's day lists the weekly
    /// goal but no price is owed. Red when the mirror still owes every period that begins before the end.
    /// </summary>
    [Fact]
    public async Task Angebrochene_Woche_Zeigt_Keinen_Preis()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(2)); // Wednesday of this week
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit, penalty: 4));
        var kind = await LoginAsync(k);

        var heute = await JsonAsync(await kind.GetAsync($"/api/v1/student/children/{k.ChildId}/today"));

        var status = heute.GetProperty("positions").EnumerateArray()
            .Single(p => p.GetProperty("positionId").GetInt32() == pos.GetProperty("id").GetInt32());
        Assert.Equal("Weekly", status.GetProperty("cadence").GetString()); // still a goal until the day before the test
        Assert.False(status.GetProperty("owesDuty").GetBoolean());
    }

    /// <summary>
    /// AK 2: a cancelled test planned again reopens the linked duty from today, up to the day before it - like a started test
    /// moved back into its window (B-758). Red when the reconcile loads an ended position only for started tests.
    /// </summary>
    [Fact]
    public async Task Wieder_Geplante_Arbeit_Oeffnet_Die_Gebundene_Pflicht()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit));
        var url = $"/api/v1/supervisor/class-tests/{arbeit}";
        (await k.Father.PatchAsJsonAsync(url, new { status = "Cancelled" })).EnsureSuccessStatusCode();
        Vorspulen(1);

        (await k.Father.PatchAsJsonAsync(url, new { status = "Planned" })).EnsureSuccessStatusCode();

        var p = Position(pos.GetProperty("id").GetInt32());
        Assert.Equal(D.AddDays(8), p.DutyUntil);
        Assert.Equal(D.AddDays(1), p.DutySince); // the cancelled day cannot have been missed
    }

    /// <summary>
    /// AK 2, delete with a second test (B-1572 for weekly): a weekly position linked by hand is also in the bundle of a started
    /// test. Deleting its own test hands it to that one instead of orphaning it. Red when the hand-over looks at daily
    /// positions only (the link would be gone).
    /// </summary>
    [Fact]
    public async Task Geloeschte_Arbeit_Uebergibt_Die_Woechentliche_Pflicht_An_Die_Andere()
    {
        var k = await KindAsync();
        var ex = await UebungAsync(k.Father);
        var eigene = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, ex, "Weekly", eigene));
        var andere = await ArbeitAsync(k, D.AddDays(5), window: 7, exerciseIds: [ex]); // starts at once, in its window
        Assert.Equal(D.AddDays(8), Position(pos.GetProperty("id").GetInt32()).DutyUntil);

        (await k.Father.DeleteAsync($"/api/v1/supervisor/class-tests/{eigene}")).EnsureSuccessStatusCode();

        var p = Position(pos.GetProperty("id").GetInt32());
        Assert.Equal(andere, p.SourceKlassenarbeitId);
        Assert.Equal(D.AddDays(4), p.DutyUntil);
        Assert.Single(Read(db => db.PlanPositions.Where(x => x.StudyPlanId == k.PlanId).ToList())); // no second position
    }

    /// <summary>
    /// AK 1: unlinking a freed position keeps the span of its old duty (B-659) - the met week stays met. Red when the switch
    /// clears every running end, also the one a freed duty keeps for its history.
    /// </summary>
    [Fact]
    public async Task Schalter_An_Freigegebener_Position_Laesst_Die_Alte_Spanne()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", arbeit));
        var id = pos.GetProperty("id").GetInt32();
        BestandenAm(k.PlanId, id, D);
        (await AendernAsync(k, id, new { cadence = "None" })).EnsureSuccessStatusCode();
        Assert.Equal(D.AddDays(6), Position(id).DutyUntil); // the met week counts to its Sunday

        var geloest = await JsonAsync(await AendernAsync(k, id, new { clearSourceKlassenarbeit = true }));

        Assert.Null(Bezug(geloest));
        Assert.Equal(D.AddDays(6), Bis(geloest));
    }

    // ---- AK 4: no silent link ----

    /// <summary>
    /// AK 4 (decision 3): a daily and a weekly position whose exercises lie in the bundle of a test that starts stay without
    /// link and end. The existing case (<c>VorbereitungsPflichtTests.Uebung_Schon_Im_Plan_Bekommt_Keine_Zweite_Position</c>)
    /// holds a free position, which no reconcile would touch anyway; these two carry a duty. Red when the start binds the
    /// positions already in the plan.
    /// </summary>
    [Fact]
    public async Task Buendel_Uebung_Ohne_Bezug_Bleibt_Unbefristet()
    {
        var k = await KindAsync();
        var a = await UebungAsync(k.Father);
        var b = await UebungAsync(k.Father);
        var taeglich = await JsonAsync(await AnlegenAsync(k, a, "Daily", null));
        var woechentlich = await JsonAsync(await AnlegenAsync(k, b, "Weekly", null));

        await ArbeitAsync(k, D.AddDays(3), window: 7, exerciseIds: [a, b]);
        await LoginAsync(k);

        foreach (var id in new[] { taeglich.GetProperty("id").GetInt32(), woechentlich.GetProperty("id").GetInt32() })
        {
            var p = Position(id);
            Assert.Null(p.SourceKlassenarbeitId);
            Assert.Null(p.DutyUntil);
        }
        Assert.NotNull(Read(db => db.Klassenarbeiten.Single(x => x.ChildId == k.ChildId).PrepStartedOn)); // the test did start
    }

    // ---- Review fixes (Sprint 280) ----

    /// <summary>
    /// Review finding 1: a linked position whose own test has passed, while a later bundle test held its duty, keeps the days
    /// of that later cover when it is cancelled - the duty closes by the rule of B-659 (open today, ends yesterday), not back
    /// at the day before its own past test. Red when the "test's day has come" branch also cuts a running end (D+1).
    /// </summary>
    [Fact]
    public async Task Abgesagte_Spaetere_Arbeit_Kuerzt_Nicht_Auf_Die_Vergangene_Eigene()
    {
        var k = await KindAsync();
        var ex = await UebungAsync(k.Father);
        var eigene = await ArbeitAsync(k, D.AddDays(2));
        var spaetere = await ArbeitAsync(k, D.AddDays(10), window: 7, exerciseIds: [ex]);
        var id = (await JsonAsync(await AnlegenAsync(k, ex, "Daily", eigene))).GetProperty("id").GetInt32();
        Assert.Equal(D.AddDays(1), Position(id).DutyUntil);

        Vorspulen(3);
        await LoginAsync(k);
        Assert.Equal(D.AddDays(9), Position(id).DutyUntil); // the later test started and holds the duty

        Vorspulen(2);
        (await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{spaetere}", new { status = "Cancelled" }))
            .EnsureSuccessStatusCode();

        Assert.Equal(D.AddDays(4), Position(id).DutyUntil);
    }

    /// <summary>
    /// Review finding 2: the form sends the unchanged link with every save; once the test's subject has moved, saving another
    /// setting must still work. Red when the PATCH judges an unchanged link (validation_error).
    /// </summary>
    [Fact]
    public async Task Unveraenderter_Bezug_Sperrt_Andere_Einstellungen_Nicht()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(9));
        var id = (await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit))).GetProperty("id").GetInt32();
        var anderesFach = await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Latein") }));
        (await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{arbeit}", new { subjectId = anderesFach }))
            .EnsureSuccessStatusCode();

        var pos = await JsonAsync(await AendernAsync(k, id, new { sourceKlassenarbeitId = arbeit, penaltyCoins = 3 }));
        Assert.Equal(3, pos.GetProperty("penaltyCoins").GetInt32());
        Assert.Equal(arbeit, Bezug(pos));
    }

    /// <summary>
    /// Review finding 3: a position in a plan without a subject, linked to a test that started in the subject's plan, stays held
    /// by it until the day before - the own test judges the subject like the link does. Red when the started own test must
    /// carry the plan's subject (the duty would close at once, D-1).
    /// </summary>
    [Fact]
    public async Task Gestartete_Eigene_Arbeit_Haelt_Die_Position_Im_Plan_Ohne_Fach()
    {
        var k = await KindAsync();
        // A plan without a subject cannot be made over the API any more; older rows have one, so the test strips it.
        var fach = await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Erdkunde") }));
        var ohneFach = await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId = k.ChildId, title = "Ohne Fach", subjectId = fach, durationDays = 60 }));
        Db(db => db.StudyPlans.Single(x => x.Id == ohneFach).SubjectId = null);
        Assert.Null(Read(db => db.StudyPlans.Single(x => x.Id == ohneFach).SubjectId));
        var arbeit = await ArbeitAsync(k, D.AddDays(3), window: 7, exerciseIds: [await UebungAsync(k.Father)]);

        var res = await k.Father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{ohneFach}/positions", new
        {
            exerciseId = await UebungAsync(k.Father),
            cadence = "Daily",
            penaltyCoins = 2,
            allowShortList = true,
            sourceKlassenarbeitId = arbeit,
        });
        var id = (await JsonAsync(res)).GetProperty("id").GetInt32();

        Assert.NotNull(Read(db => db.Klassenarbeiten.Single(x => x.Id == arbeit).PrepStartedOn)); // started in the subject's plan
        Assert.Equal(D.AddDays(2), Position(id).DutyUntil);
    }

    /// <summary>
    /// B-1861 (B-1694 decision 10): a position the supervisor bound by hand follows the test date even when the window of an
    /// already started test is set to 0 later - the duty runs to the day before the test, not closed (B-758). The
    /// position the start made itself closes by B-758 as before. Red when the close ignores who made the link.
    /// </summary>
    [Fact]
    public async Task Fenster_Null_Nach_Dem_Start_Laesst_Die_Gebundene_Position_Bis_Zum_Vortag_Laufen()
    {
        var k = await KindAsync();
        var inBundle = await UebungAsync(k.Father);
        var arbeit = await ArbeitAsync(k, D.AddDays(5), window: 7, exerciseIds: [inBundle]);
        await LoginAsync(k); // the login reconciles: the test starts and adds its own position
        var started = Read(db => db.PlanPositions.Single(p => p.SourceKlassenarbeitId == arbeit && p.ExerciseId == inBundle));
        var bound = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Daily", arbeit));
        var boundId = bound.GetProperty("id").GetInt32();
        Assert.Equal(D.AddDays(4), Position(boundId).DutyUntil);

        (await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{arbeit}", new { prepWindowDays = 0 })).EnsureSuccessStatusCode();
        await LoginAsync(k);

        Assert.Equal(D.AddDays(4), Position(boundId).DutyUntil); // by hand: follows the date
        Assert.Equal(D.AddDays(-1), Position(started.Id).DutyUntil); // made by the start: closed, nothing owed from today (B-758)
    }

    // ---- AK 5: the client ----

    /// <summary>AK 5: <c>Pugling.Client</c> links on add and unlinks on update through its existing methods.</summary>
    [Fact]
    public async Task Client_Bindet_Beim_Anlegen_Und_Loest_Beim_Aendern()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(3));
        var api = new SupervisorApi(k.Father);

        var pos = await api.AddPositionAsync(k.PlanId, new CreatePositionDto(await UebungAsync(k.Father), null, null, null,
            null, GoalCadence.Weekly, null, null, null, null, null, null, null, null, 3, null, null, null, null, null,
            AllowShortList: true, SourceKlassenarbeitId: arbeit));
        Assert.Equal(arbeit, pos.SourceKlassenarbeitId);
        Assert.Equal(D.AddDays(2), pos.DutyUntil);

        var geloest = await api.UpdatePositionAsync(k.PlanId, pos.Id, new UpdatePositionDto(null, null, null, null, null,
            null, null, null, null, null, null, null, null, null, null, null, null, null, null, ClearSourceKlassenarbeit: true));
        Assert.Null(geloest.SourceKlassenarbeitId);
        Assert.Null(geloest.DutyUntil);
    }

    // ---- AK 6: the walk's case ----

    /// <summary>
    /// AK 6: the supervisor links a weekly goal to yesterday's test - the child's day no longer lists it as a duty, and the
    /// duty ended the day before the test (not "closed today", which would keep the days since). Red when a link to a test
    /// already past falls to the closing rule (end D-1 with the goal open, but D+... with it met) - here: end must be D-2.
    /// </summary>
    [Fact]
    public async Task Bindung_An_Die_Arbeit_Von_Gestern_Nimmt_Die_Pflicht_Aus_Dem_Tag()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(2));
        var pos = await JsonAsync(await AnlegenAsync(k, await UebungAsync(k.Father), "Weekly", null));
        Vorspulen(3); // Thursday; the test was on Wednesday
        var kind = await LoginAsync(k);
        var vorher = await JsonAsync(await kind.GetAsync($"/api/v1/student/children/{k.ChildId}/today"));
        Assert.Equal(1, vorher.GetProperty("weeklyGoalsTotal").GetInt32());

        var gebunden = await JsonAsync(await AendernAsync(k, pos.GetProperty("id").GetInt32(), new { sourceKlassenarbeitId = arbeit }));

        Assert.Equal(D.AddDays(1), Bis(gebunden));
        Assert.Equal(GoalCadence.Weekly, Position(pos.GetProperty("id").GetInt32()).CadenceUntil); // the met days keep their cadence
        var nachher = await JsonAsync(await kind.GetAsync($"/api/v1/student/children/{k.ChildId}/today"));
        Assert.Equal(0, nachher.GetProperty("weeklyGoalsTotal").GetInt32());
        Assert.Equal(0, nachher.GetProperty("goalsTotal").GetInt32());
    }
}
