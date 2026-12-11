using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// The edges of the preparation duty before a class test (B-752), left over from B-944: the supervisor's preview against
/// the start (B-1571), a duty orphaned by deleting or moving its test (B-1572), a broken exercise in the bundle (B-1573),
/// and the window's bounds, role and concurrent starts (B-1574). The clock is frozen on a Monday; every case uses a fresh
/// child.
/// </summary>
public class VorbereitungsRaenderTests : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory factory;

    /// <summary>A Monday, 10:00 UTC.</summary>
    private static readonly DateTimeOffset Start = new(2030, 3, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly D = DateOnly.FromDateTime(Start.UtcDateTime);

    public VorbereitungsRaenderTests(PuglingWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(Start);
    }

    private sealed record Kind(HttpClient Father, int ChildId, string Pin, int SubjectId);

    /// <summary>A fresh child without a plan; the default subject (Englisch).</summary>
    private async Task<Kind> KindAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "6" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Raender-Kind"), pin }));
        return new Kind(father, childId, pin, await TestApi.DefaultSubjectIdAsync(father));
    }

    /// <summary>An active plan of the child in <paramref name="subjectId"/> - creating it does not reconcile.</summary>
    private async Task<int> PlanAsync(Kind k, int? subjectId = null) =>
        await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId = k.ChildId, title = "Plan", subjectId = subjectId ?? k.SubjectId, durationDays = 30 }));

    private async Task<int> VokabelnAsync(HttpClient father, int words)
    {
        var id = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de",
            [.. Enumerable.Range(1, words).Select(i => ($"word{i}-{Guid.NewGuid():N}"[..14], $"Wort{i}"))]);
        Db(db => db.Exercises.Single(e => e.Id == id).DefaultUseLeitner = true);
        return id;
    }

    private async Task<int> ArbeitAsync(Kind k, DateOnly date, int[] exerciseIds, int? window = null)
    {
        var res = await k.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = k.ChildId,
            title = "Vokabeltest",
            scheduledDate = date.ToString("yyyy-MM-dd"),
            subjectId = k.SubjectId,
            exerciseIds,
            prepWindowDays = window,
        });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
    }

    private Task<HttpResponseMessage> AendernAsync(Kind k, int arbeit, object patch) =>
        k.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{arbeit}", patch);

    private async Task<int?> KartenJeTagAsync(Kind k, int arbeit)
    {
        var res = await k.Father.GetAsync($"/api/v1/supervisor/class-tests?childId={k.ChildId}");
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var cards = (await res.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray()
            .Single(a => a.GetProperty("id").GetInt32() == arbeit).GetProperty("prepCardsPerDay");
        return cards.ValueKind == JsonValueKind.Null ? null : cards.GetInt32();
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

    private List<PlanPosition> Positionen(int planId) =>
        Read(db => db.PlanPositions.Where(p => p.StudyPlanId == planId).OrderBy(p => p.Order).ThenBy(p => p.Id).ToList());

    // ---- B-1571: preview and start dose over the same days ----

    // AK 1. A test inside its window, not started because the plan came after it: the list must show the dose the start
    // takes today (ceil(10 / 3) = 4). Red when the preview divides by the whole window (ceil(10 / 7) = 2).
    [Fact]
    public async Task Vorschau_Im_Fenster_Vor_Dem_Start_Zeigt_Die_Dosis_Des_Starts()
    {
        var k = await KindAsync();
        var ex = await VokabelnAsync(k.Father, words: 10);
        var arbeit = await ArbeitAsync(k, D.AddDays(3), [ex]); // window 7, three days to go
        var plan = await PlanAsync(k);
        // The premise: no plan at creation, so nothing started yet.
        Assert.Null(Read(db => db.Klassenarbeiten.Single(a => a.Id == arbeit).PrepStartedOn));

        var vorher = await KartenJeTagAsync(k, arbeit);
        await TestApi.ChildAsync(factory, k.ChildId, k.Pin);

        var pos = Assert.Single(Positionen(plan));
        Assert.Equal(4, pos.NewItemsPerDay);
        Assert.Equal(pos.NewItemsPerDay, vorher);
        Assert.Equal(pos.NewItemsPerDay, await KartenJeTagAsync(k, arbeit));
    }

    // AK 2. Before the window the preview stays at the dose of the window's first day. Red when it divides by the days
    // left (ceil(14 / 20) = 1) instead of the window (ceil(14 / 7) = 2).
    [Fact]
    public async Task Vorschau_Vor_Dem_Fenster_Rechnet_Mit_Dem_Fenster()
    {
        var k = await KindAsync();
        await PlanAsync(k);
        var ex = await VokabelnAsync(k.Father, words: 14);
        var arbeit = await ArbeitAsync(k, D.AddDays(20), [ex]);

        Assert.Equal(2, await KartenJeTagAsync(k, arbeit));
    }

    // ---- B-1572: no duty outlives its test ----

    // AK 1. Two tests cover one exercise; the earlier one (the position's source) is deleted, then the later one is
    // cancelled - the position must close. Red when the delete orphans it and it runs to the old end.
    [Fact]
    public async Task Geloeschte_Quelle_Dann_Abgesagte_Zweite_Arbeit_Schliesst_Die_Pflicht()
    {
        var k = await KindAsync();
        var plan = await PlanAsync(k);
        var ex = await VokabelnAsync(k.Father, words: 4);
        var frueh = await ArbeitAsync(k, D.AddDays(3), [ex]);
        var spaet = await ArbeitAsync(k, D.AddDays(5), [ex]);
        var pos = Assert.Single(Positionen(plan));
        Assert.Equal(frueh, pos.SourceKlassenarbeitId);
        Assert.Equal(D.AddDays(4), pos.DutyUntil);

        (await k.Father.DeleteAsync($"/api/v1/supervisor/class-tests/{frueh}")).EnsureSuccessStatusCode();
        // Still covered by the later test: the duty keeps running to the day before it.
        Assert.Equal(D.AddDays(4), Assert.Single(Positionen(plan)).DutyUntil);

        (await AendernAsync(k, spaet, new { status = "Cancelled" })).EnsureSuccessStatusCode();

        Assert.Equal(D.AddDays(-1), Assert.Single(Positionen(plan)).DutyUntil); // today open: today does not count
    }

    // AK 2. A started test moved to another subject: the duty in the old subject's plan closes, and the new subject's
    // active plan gets one owing from today. Red when the own test keeps covering its position across subjects, or when
    // the start, already spent, makes nothing in the new subject.
    [Fact]
    public async Task Fachwechsel_Schliesst_Die_Alte_Pflicht_Und_Startet_Im_Neuen_Fach()
    {
        var k = await KindAsync();
        var altPlan = await PlanAsync(k);
        var latein = Read(db =>
        {
            var s = new Subject { Name = TestApi.UniqueName("Latein") };
            db.Subjects.Add(s);
            db.SaveChanges();
            return s.Id;
        });
        var neuPlan = await PlanAsync(k, latein);
        var ex = await VokabelnAsync(k.Father, words: 4);
        var arbeit = await ArbeitAsync(k, D.AddDays(3), [ex]);
        Assert.Single(Positionen(altPlan));

        (await AendernAsync(k, arbeit, new { subjectId = latein })).EnsureSuccessStatusCode();

        Assert.Equal(D.AddDays(-1), Assert.Single(Positionen(altPlan)).DutyUntil);
        var neu = Assert.Single(Positionen(neuPlan));
        Assert.Equal(arbeit, neu.SourceKlassenarbeitId);
        Assert.Equal(D, neu.DutySince);
        Assert.Equal(D.AddDays(2), neu.DutyUntil);
        Assert.Equal(D, Read(db => db.Klassenarbeiten.Single(a => a.Id == arbeit).PrepStartedOn));
    }

    // Review finding (🟡) on AK 2: after the restart in the new subject made nothing (its executable exercise was in that
    // plan already) and left one out for lack of a grant, the grant's pull-in makes the test's first position there - it
    // carries the whole daily penalty (5). Red when the pull-in counts the closed position in the old subject's plan as
    // made and gives it a share (5 / 2 = 2).
    [Fact]
    public async Task Nachziehen_Nach_Fachwechsel_Zaehlt_Nur_Den_Plan_Des_Neuen_Fachs()
    {
        var k = await KindAsync();
        await PlanAsync(k);
        var latein = Read(db =>
        {
            var s = new Subject { Name = TestApi.UniqueName("Latein") };
            db.Subjects.Add(s);
            db.SaveChanges();
            return s.Id;
        });
        var neuPlan = await PlanAsync(k, latein);
        var frei = await VokabelnAsync(k.Father, words: 3);
        var gesperrt = await VokabelnAsync(k.Father, words: 3);
        Db(db =>
        {
            db.PlanPositions.Add(new PlanPosition
            {
                StudyPlanId = neuPlan,
                ExerciseId = frei,
                Cadence = GoalCadence.None,
                UseLeitner = true,
                CreatedAt = Start.UtcDateTime,
                DutySince = D,
            });
            var fremd = new Adult { Name = TestApi.UniqueName("Fremd") };
            db.Adults.Add(fremd);
            db.SaveChanges();
            db.Exercises.Single(e => e.Id == gesperrt).ExecutePublic = false;
            db.ExerciseGrants.RemoveRange(db.ExerciseGrants.Where(g => g.ExerciseId == gesperrt));
            db.ExerciseGrants.Add(new ExerciseGrant { ExerciseId = gesperrt, CreatorId = fremd.Id, Permission = GrantPermission.Owner });
        });
        var arbeit = await ArbeitAsync(k, D.AddDays(3), [frei]);
        Db(db => db.KlassenarbeitExercises.Add(new KlassenarbeitExercise { KlassenarbeitId = arbeit, ExerciseId = gesperrt }));
        (await AendernAsync(k, arbeit, new { subjectId = latein })).EnsureSuccessStatusCode();
        // The premise: the restart made nothing in the new plan and left the withdrawn exercise out.
        Assert.Equal([gesperrt], Read(db => db.Klassenarbeiten.Single(a => a.Id == arbeit).PrepLeftOutExerciseIds));
        Assert.DoesNotContain(Positionen(neuPlan), p => p.SourceKlassenarbeitId == arbeit);

        Db(db => db.Exercises.Single(e => e.Id == gesperrt).ExecutePublic = true);
        await TestApi.ChildAsync(factory, k.ChildId, k.Pin);

        Assert.Equal(5, Positionen(neuPlan).Single(p => p.ExerciseId == gesperrt).PenaltyCoins);
    }

    // ---- B-1573: a broken exercise costs no login ----

    // AK 1, 2. One bundle exercise with unreadable config: the list and the login answer 200, the healthy exercise
    // becomes a duty. Red when the config's JsonException escapes the reconcile (login 500) or the preview (list 500).
    [Fact]
    public async Task Kaputte_Konfiguration_Im_Buendel_Kostet_Keinen_Login()
    {
        var k = await KindAsync();
        var gesund = await VokabelnAsync(k.Father, words: 3);
        var kaputt = await VokabelnAsync(k.Father, words: 3);
        var arbeit = await ArbeitAsync(k, D.AddDays(3), [gesund, kaputt]);
        Db(db => db.Exercises.Single(e => e.Id == kaputt).ConfigJson = "{kaputt");
        var plan = await PlanAsync(k);

        Assert.Equal(1, await KartenJeTagAsync(k, arbeit)); // ceil(3 / 3) for the healthy one, nothing for the broken
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/child", new { childId = k.ChildId, pin = k.Pin });
        Assert.True(login.StatusCode == HttpStatusCode.OK, await login.Content.ReadAsStringAsync());

        Assert.Equal(gesund, Assert.Single(Positionen(plan)).ExerciseId);
    }

    // ---- B-1574: bounds, role, concurrency ----

    // AK 1, POST. Red when the bound moves either way.
    [Theory]
    [InlineData(60, HttpStatusCode.Created)]
    [InlineData(61, HttpStatusCode.BadRequest)]
    public async Task Fenster_Grenze_Im_Post(int window, HttpStatusCode expected)
    {
        var k = await KindAsync();
        var res = await k.Father.PostAsJsonAsync("/api/v1/supervisor/class-tests", new
        {
            childId = k.ChildId,
            title = "Grenze",
            scheduledDate = D.AddDays(90).ToString("yyyy-MM-dd"),
            prepWindowDays = window,
        });
        Assert.Equal(expected, res.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
            Assert.Equal("validation_error", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    // AK 1, PATCH. Red when the PATCH skips the validation or the bound moves; the stored window stays on a rejection.
    [Theory]
    [InlineData(60, HttpStatusCode.OK)]
    [InlineData(61, HttpStatusCode.BadRequest)]
    public async Task Fenster_Grenze_Im_Patch(int window, HttpStatusCode expected)
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(90), [], window: 5);

        var res = await AendernAsync(k, arbeit, new { prepWindowDays = window });

        Assert.Equal(expected, res.StatusCode);
        Assert.Equal(expected == HttpStatusCode.OK ? window : 5,
            Read(db => db.Klassenarbeiten.Single(a => a.Id == arbeit).PrepWindowDays));
    }

    // AK 1, role. Red when the PATCH loses its supervisor gate.
    [Fact]
    public async Task Kind_Darf_Die_Arbeit_Nicht_Aendern()
    {
        var k = await KindAsync();
        var arbeit = await ArbeitAsync(k, D.AddDays(90), [], window: 5);
        var child = await TestApi.ChildAsync(factory, k.ChildId, k.Pin);

        var res = await child.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{arbeit}", new { prepWindowDays = 0 });

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal(5, Read(db => db.Klassenarbeiten.Single(a => a.Id == arbeit).PrepWindowDays));
    }

    /// <summary>Rounds per race; the start is a single request window, so a few rounds give a lost update its chance.</summary>
    private const int Rounds = 8;

    // AK 2. Two logins at once start the same test: one position per bundle exercise. On SQLite two guards hold this -
    // the start's transaction opens with BEGIN IMMEDIATE, so the second reconcile reads the first one's positions and
    // NewCandidatesAsync leaves them out; the claim (ExecuteUpdate on PrepStartedOn) is the second layer and carries the
    // load on a database with "read committed". Red when both are gone; either one alone keeps it green.
    [Fact]
    public async Task Zwei_Gleichzeitige_Logins_Legen_Je_Uebung_Eine_Position_An()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var k = await KindAsync();
            var a = await VokabelnAsync(k.Father, words: 3);
            var b = await VokabelnAsync(k.Father, words: 3);
            var arbeit = await ArbeitAsync(k, D.AddDays(3), [a, b]);
            var plan = await PlanAsync(k);
            Assert.Null(Read(db => db.Klassenarbeiten.Single(x => x.Id == arbeit).PrepStartedOn));

            var logins = await Task.WhenAll(
                factory.CreateClient().PostAsJsonAsync("/api/v1/auth/child", new { childId = k.ChildId, pin = k.Pin }),
                factory.CreateClient().PostAsJsonAsync("/api/v1/auth/child", new { childId = k.ChildId, pin = k.Pin }));

            foreach (var l in logins) Assert.True(l.StatusCode == HttpStatusCode.OK, await l.Content.ReadAsStringAsync());
            Assert.Equal([a, b], Positionen(plan).Select(p => p.ExerciseId).Order().ToArray());
        }
    }
}
