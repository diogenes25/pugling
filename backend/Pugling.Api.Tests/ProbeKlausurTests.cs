using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1750: the mock exam over the bundle of an upcoming class test - a frozen draw of the bundle's checkable cards (direct
/// and tagged exercises), asked strictly one after the other, graded on submit into a percentage and a forecast grade by
/// the grading key. The first round of a day is that day's forecast; the round books nothing anywhere else.
/// </summary>
public class ProbeKlausurTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Father, HttpClient Child, int ChildId, int ClassTestId);

    private static async Task<string?> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static string Probes(Setup s) => $"/api/v1/student/children/{s.ChildId}/class-tests/{s.ClassTestId}/probes";

    /// <summary>A fresh child with one planned class test far in the future (no bundle yet).</summary>
    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Probe-Kind"), pin }));
        var res = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
            new { childId, title = "Vokabeltest", scheduledDate = "2099-05-01" });
        res.EnsureSuccessStatusCode();
        var classTestId = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
        return new Setup(father, await TestApi.ChildAsync(factory, childId, pin), childId, classTestId);
    }

    private static async Task AssignAsync(Setup s, params int[] exerciseIds) =>
        (await s.Father.PostAsJsonAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}/exercises",
            new { exerciseIds })).EnsureSuccessStatusCode();

    private static async Task TagAsync(Setup s, params int[] exerciseIds)
    {
        var tagId = await TestApi.IdAsync(await s.Father.PostAsJsonAsync("/api/v1/creator/tags",
            new { childId = s.ChildId, name = TestApi.UniqueName("Unit") }));
        (await s.Father.PostAsJsonAsync($"/api/v1/creator/tags/{tagId}/exercises", new { exerciseIds })).EnsureSuccessStatusCode();
        (await s.Father.PostAsJsonAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}/tags/{tagId}", new { })).EnsureSuccessStatusCode();
    }

    /// <summary>A vocabulary exercise with two words of its own - both sides unique, since a card may ask either one.</summary>
    private static async Task<(int Id, (string Front, string Back)[] Pairs)> WordsAsync(HttpClient father)
    {
        (string, string)[] pairs = [($"a-{Guid.NewGuid():N}"[..12], $"Apfel-{Guid.NewGuid():N}"[..14]),
            ($"b-{Guid.NewGuid():N}"[..12], $"Birne-{Guid.NewGuid():N}"[..14])];
        return (await TestApi.CreateVocabExerciseAsync(father, pairs), pairs);
    }

    /// <summary>The right answer for a card's prompt: either direction of a known pair, or an arithmetic answer.</summary>
    private static string RightAnswer(JsonElement card, IReadOnlyDictionary<string, string> key)
    {
        var prompt = card.GetProperty("card").GetProperty("prompt").GetString()!;
        return key.TryGetValue(prompt, out var answer) ? answer : throw new InvalidOperationException($"unknown prompt {prompt}");
    }

    private static Dictionary<string, string> KeyOf(params (string Front, string Back)[][] pairs)
    {
        var key = new Dictionary<string, string>();
        foreach (var (front, back) in pairs.SelectMany(p => p))
        {
            key[front] = back;
            key[back] = front;
        }
        return key;
    }

    /// <summary>Answers every card in order; <paramref name="right"/> decides per card (by order) whether to answer right.</summary>
    private static async Task<JsonElement> SitAsync(Setup s, JsonElement run, IReadOnlyDictionary<string, string> key,
        Func<int, bool> right)
    {
        var runId = run.GetProperty("runId").GetInt32();
        var state = run;
        while (state.GetProperty("card").ValueKind != JsonValueKind.Null)
        {
            var card = state.GetProperty("card");
            var order = card.GetProperty("order").GetInt32();
            var res = await s.Child.PostAsJsonAsync($"{Probes(s)}/{runId}/answers", new
            {
                cardId = card.GetProperty("cardId").GetInt32(),
                givenAnswer = right(order) ? RightAnswer(card, key) : "falsch",
            });
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            state = await res.Content.ReadFromJsonAsync<JsonElement>();
        }
        var submit = await s.Child.PostAsync($"{Probes(s)}/{runId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        return await submit.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> StartAsync(Setup s)
    {
        var res = await s.Child.PostAsync(Probes(s), null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>
    /// Merge review 2026-12-12: the father deletes the class test while the child starts its round. The start reads the
    /// test and stores the round under the write lock the delete takes (rule of B-1712/B-1713), so the round is stored first
    /// and the delete then takes it along (200, 204). Red: the start reads outside the lock, the delete runs in between,
    /// the insert meets the foreign key, and the double-tap fallback finds no round - a 500.
    /// </summary>
    [Fact]
    public async Task Probe_Start_Neben_Klassenarbeit_Loeschen_Endet_Nie_Im_500()
    {
        var s = await SetupAsync();
        await TagAsync(s, (await WordsAsync(s.Father)).Id);
        var window = new DeleteInWriteWindow(
            c => c.CommandText.Contains("FROM \"Klassenarbeiten\"", StringComparison.Ordinal),
            () => s.Father.DeleteAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}"));
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(sc => sc.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(window))));
        var child = host.CreateClient();
        child.DefaultRequestHeaders.Authorization = s.Child.DefaultRequestHeaders.Authorization;

        window.Armed = true;
        var started = await child.PostAsync(Probes(s), null);
        Assert.True(window.Deleting is not null, "the delete must have started inside the start request");
        var deleted = await window.Deleting!;

        Assert.True(started.StatusCode == HttpStatusCode.OK, $"start {started.StatusCode}: {await started.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        using var scope = factory.Services.CreateScope();
        Assert.False(scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ProbeRuns.Any(r => r.KlassenarbeitId == s.ClassTestId));
    }

    [Fact]
    public async Task Probe_Fragt_Direkte_Und_Tag_Uebungen()
    {
        // AK 1: both halves of the bundle - a reader of KlassenarbeitExercise alone would ask only the direct words.
        var s = await SetupAsync();
        var direct = await WordsAsync(s.Father);
        var tagged = await WordsAsync(s.Father);
        await AssignAsync(s, direct.Id);
        await TagAsync(s, tagged.Id);

        var run = await StartAsync(s);
        Assert.Equal(4, run.GetProperty("total").GetInt32());

        var result = await SitAsync(s, run, KeyOf(direct.Pairs, tagged.Pairs), _ => true);
        var titles = result.GetProperty("outcomes").EnumerateArray().Select(o => o.GetProperty("prompt").GetString()).ToHashSet();
        Assert.Contains(titles, p => direct.Pairs.Any(x => x.Front == p || x.Back == p));
        Assert.Contains(titles, p => tagged.Pairs.Any(x => x.Front == p || x.Back == p));
    }

    [Theory]
    [InlineData("Cancelled")]
    [InlineData("Written")]
    public async Task Abgesagte_Oder_Geschriebene_Arbeit_Laesst_Sich_Nicht_Proben(string status)
    {
        // AK 1: only an upcoming (planned) test - a reader ignoring Status would rehearse a test that no longer comes.
        var s = await SetupAsync();
        await AssignAsync(s, (await WordsAsync(s.Father)).Id);
        (await s.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}", new { status })).EnsureSuccessStatusCode();

        var res = await s.Child.PostAsync(Probes(s), null);
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("class_test_not_upcoming", await CodeAsync(res));
    }

    [Fact]
    public async Task Vergangene_Arbeit_Laesst_Sich_Nicht_Proben()
    {
        var s = await SetupAsync();
        await AssignAsync(s, (await WordsAsync(s.Father)).Id);
        (await s.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}",
            new { scheduledDate = "2020-01-01" })).EnsureSuccessStatusCode();

        var res = await s.Child.PostAsync(Probes(s), null);
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("class_test_not_upcoming", await CodeAsync(res));
    }

    [Fact]
    public async Task Eine_Frage_Nach_Der_Anderen_Ohne_Loesung_Und_Ohne_Ueberspringen()
    {
        // AK 2: the cursor is frozen - only the card it shows may be answered, and no card carries its solution.
        var s = await SetupAsync();
        var words = await WordsAsync(s.Father);
        await AssignAsync(s, words.Id);

        var run = await StartAsync(s);
        var runId = run.GetProperty("runId").GetInt32();
        var first = run.GetProperty("card");
        Assert.Equal(0, first.GetProperty("order").GetInt32());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("card").GetProperty("reveal").ValueKind);
        Assert.Equal(JsonValueKind.Null, first.GetProperty("card").GetProperty("hint").ValueKind);

        // Resuming returns the same card, not a new draw.
        var again = await StartAsync(s);
        Assert.Equal(runId, again.GetProperty("runId").GetInt32());
        Assert.Equal(first.GetProperty("cardId").GetInt32(), again.GetProperty("card").GetProperty("cardId").GetInt32());

        // Answering a card that is not the current one (skipping ahead) is refused.
        var skip = await s.Child.PostAsJsonAsync($"{Probes(s)}/{runId}/answers",
            new { cardId = first.GetProperty("cardId").GetInt32() + 1, givenAnswer = "x" });
        Assert.Equal(HttpStatusCode.Conflict, skip.StatusCode);
        Assert.Equal("probe_out_of_order", await CodeAsync(skip));

        var next = await (await s.Child.PostAsJsonAsync($"{Probes(s)}/{runId}/answers",
            new { cardId = first.GetProperty("cardId").GetInt32(), givenAnswer = "x" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, next.GetProperty("answered").GetInt32());
        Assert.Equal(1, next.GetProperty("card").GetProperty("order").GetInt32());

        // The answered card cannot be answered again (no going back).
        var back = await s.Child.PostAsJsonAsync($"{Probes(s)}/{runId}/answers",
            new { cardId = first.GetProperty("cardId").GetInt32(), givenAnswer = "y" });
        Assert.Equal("probe_out_of_order", await CodeAsync(back));

        // A submit before the last card is refused.
        var early = await s.Child.PostAsync($"{Probes(s)}/{runId}/submit", null);
        Assert.Equal("probe_incomplete", await CodeAsync(early));
    }

    [Fact]
    public async Task Ergebnis_Rechnet_Prozent_In_Prognose_Note_Nach_Dem_Schluessel()
    {
        // AK 3: 3 of 4 right = 75 % = grade 3 by the default key (92/81/67/50/30); all right = grade 1.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        var key = KeyOf(a.Pairs, b.Pairs);

        var result = await SitAsync(s, await StartAsync(s), key, order => order != 2);
        Assert.Equal(4, result.GetProperty("total").GetInt32());
        Assert.Equal(3, result.GetProperty("correct").GetInt32());
        Assert.Equal(75, result.GetProperty("percent").GetInt32());
        Assert.Equal(3, result.GetProperty("forecastGrade").GetInt32());
        var wrong = Assert.Single(result.GetProperty("outcomes").EnumerateArray(), o => !o.GetProperty("wasCorrect").GetBoolean());
        Assert.Equal("falsch", wrong.GetProperty("givenAnswer").GetString());
        Assert.False(string.IsNullOrEmpty(wrong.GetProperty("expected").GetString()));
    }

    [Fact]
    public async Task Abgabe_Rechnet_Mit_Dem_Schluessel_Der_Arbeit()
    {
        // B-1753: the test's own key grades the submit too. 3 of 4 = 75 % is a 3 by the default key and a 4 by
        // 95/90/80/70/60. Red when the submit still grades with Grading:Thresholds.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        (await s.Father.PatchAsJsonAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}",
            new { gradeThresholds = new[] { 95, 90, 80, 70, 60 } })).EnsureSuccessStatusCode();

        var result = await SitAsync(s, await StartAsync(s), KeyOf(a.Pairs, b.Pairs), order => order != 2);
        Assert.Equal(75, result.GetProperty("percent").GetInt32());
        Assert.Equal(4, result.GetProperty("forecastGrade").GetInt32());
    }

    [Fact]
    public async Task Prognose_Des_Tages_Ist_Die_Erste_Runde()
    {
        // AK 4: a second, better round on the same day does not replace the day's forecast.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        var key = KeyOf(a.Pairs, b.Pairs);

        var first = await SitAsync(s, await StartAsync(s), key, order => order < 2); // 50 % → 4
        Assert.True(first.GetProperty("countsForDay").GetBoolean());
        var second = await SitAsync(s, await StartAsync(s), key, _ => true);         // 100 % → 1
        Assert.False(second.GetProperty("countsForDay").GetBoolean());
        Assert.Equal(1, second.GetProperty("forecastGrade").GetInt32());

        var overview = await s.Father.GetFromJsonAsync<JsonElement>(Probes(s));
        var day = Assert.Single(overview.GetProperty("days").EnumerateArray());
        Assert.Equal(first.GetProperty("runId").GetInt32(), day.GetProperty("runId").GetInt32());
        Assert.Equal(4, day.GetProperty("forecastGrade").GetInt32());
        Assert.Equal(50, day.GetProperty("percent").GetInt32());
    }

    [Fact]
    public async Task Probe_Bucht_Nichts_Und_Beruehrt_Keinen_Lernstand()
    {
        // AK 5: no ledger entry, no item progress, no item history, no position progress.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        await SitAsync(s, await StartAsync(s), KeyOf(a.Pairs), _ => true);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.False(await db.ChildPointsEntries.AnyAsync(e => e.ChildId == s.ChildId));
        Assert.False(await db.ItemProgress.AnyAsync(p => p.ChildId == s.ChildId));
        Assert.False(await db.ItemReviewEvents.AnyAsync(e => e.ChildId == s.ChildId));
        Assert.False(await db.PositionItemProgress.AnyAsync(p => p.PlanPosition!.StudyPlan!.ChildId == s.ChildId));
    }

    /// <summary>
    /// B-1770: the mock exam books no rung of the award ladder (B-221) either. The child has reached rungs that are not
    /// booked yet (a tower run up to wave 27), so any write seam would book them - and after the round the ladder is still
    /// empty. The control evaluation at the end books them, which shows the empty ladder is the round's doing, not the
    /// setup's. Red when submitting (or answering) runs the gamification evaluation.
    /// </summary>
    [Fact]
    public async Task Probe_Bucht_Keine_Leiterstufe()
    {
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, a.Id, (int)TestStage.FreeText, childId: s.ChildId);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.TowerGameRuns.Add(new TowerGameRun
            {
                ChildId = s.ChildId,
                PlanPositionId = positionId,
                Day = DateOnly.FromDateTime(DateTime.UtcNow),
                StartedAt = DateTime.UtcNow,
                LastBeatAt = DateTime.UtcNow,
                EndedAt = DateTime.UtcNow,
                Wave = 27,
            });
            await db.SaveChangesAsync();
        }

        await SitAsync(s, await StartAsync(s), KeyOf(a.Pairs), _ => true);

        using (var scope = factory.Services.CreateScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().LadderAwards
                .AnyAsync(l => l.ChildId == s.ChildId));

        using (var scope = factory.Services.CreateScope())
        {
            var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
            await scope.ServiceProvider.GetRequiredService<GamificationService>().EvaluateAndAwardAsync(s.ChildId, today);
        }
        using (var scope = factory.Services.CreateScope())
            Assert.Equal([5, 10, 25], await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().LadderAwards
                .Where(l => l.ChildId == s.ChildId && l.Metric == ProgressMetric.TowerBestWave)
                .OrderBy(l => l.Threshold).Select(l => l.Threshold).ToListAsync());
    }

    [Fact]
    public async Task Fremdes_Kind_Und_Vater_Start_Werden_Abgewiesen()
    {
        // AK 6: another child gets nothing; the supervisor may read but not write a round.
        var s = await SetupAsync();
        await AssignAsync(s, (await WordsAsync(s.Father)).Id);

        var stranger = await TestApi.ChildAsync(factory); // the seeded child
        var foreign = await stranger.PostAsync(Probes(s), null);
        // 404 like an unknown child (ChildOwnershipFilter): a 403 would confirm that the id exists.
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(Probes(s))).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await s.Father.PostAsync(Probes(s), null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await s.Father.GetAsync(Probes(s))).StatusCode);

        // A class test of another child under this child's route is not found.
        var other = await SetupAsync();
        var crossed = await s.Child.PostAsync($"/api/v1/student/children/{s.ChildId}/class-tests/{other.ClassTestId}/probes", null);
        Assert.Equal(HttpStatusCode.NotFound, crossed.StatusCode);
    }

    [Fact]
    public async Task Buendel_Ohne_Wertbare_Karte_Liefert_No_Checkable_Content()
    {
        // AK 7: an empty bundle - and one holding only a set-graded list - gives no empty exam graded 6.
        var s = await SetupAsync();
        var empty = await s.Child.PostAsync(Probes(s), null);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("no_checkable_content", await CodeAsync(empty));

        await AssignAsync(s, await CreateSetListAsync(s.Father));
        var onlySet = await s.Child.PostAsync(Probes(s), null);
        Assert.Equal("no_checkable_content", await CodeAsync(onlySet));
    }

    [Fact]
    public async Task Andere_Uebungstypen_Spielen_Ihre_Gepruefte_Stufe()
    {
        // The non-vocabulary path: an arithmetic exercise is asked at its fixed checked stage and graded.
        var s = await SetupAsync();
        var (_, _, exerciseId) = await TestApi.CreateArithmeticExerciseAsync(s.Father, ("7 × 6", 42), ("3 + 4", 7));
        await AssignAsync(s, exerciseId);

        var result = await SitAsync(s, await StartAsync(s), new Dictionary<string, string> { ["7 × 6"] = "42", ["3 + 4"] = "7" },
            _ => true);
        Assert.Equal(2, result.GetProperty("total").GetInt32());
        Assert.Equal(1, result.GetProperty("forecastGrade").GetInt32());
    }

    [Fact]
    public async Task Zweite_Abgabe_Wertet_Nicht_Noch_Einmal()
    {
        // AK 8: a round is graded once.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var result = await SitAsync(s, await StartAsync(s), KeyOf(a.Pairs), _ => true);

        var again = await s.Child.PostAsync($"{Probes(s)}/{result.GetProperty("runId").GetInt32()}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("probe_completed", await CodeAsync(again));
    }

    [Fact]
    public async Task Offene_Runde_Von_Gestern_Wird_Verworfen()
    {
        // A round started yesterday may not become yesterday's forecast after a night of looking things up.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var run = await StartAsync(s);
        var runId = run.GetProperty("runId").GetInt32();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var row = await db.ProbeRuns.SingleAsync(r => r.Id == runId);
            row.Day = row.Day.AddDays(-1);
            await db.SaveChangesAsync();
        }

        var answer = await s.Child.PostAsJsonAsync($"{Probes(s)}/{runId}/answers",
            new { cardId = run.GetProperty("card").GetProperty("cardId").GetInt32(), givenAnswer = "x" });
        Assert.Equal("probe_stale", await CodeAsync(answer));

        var fresh = await StartAsync(s);
        Assert.NotEqual(runId, fresh.GetProperty("runId").GetInt32());
        Assert.Equal(0, fresh.GetProperty("answered").GetInt32());
    }

    [Fact]
    public async Task Offene_Runde_Von_Gestern_Weicht_Beim_Start_Einer_Neuen()
    {
        // The start path of the same rule: yesterday's open round is removed and a new draw begins (B-1750 review 3).
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var runId = (await StartAsync(s)).GetProperty("runId").GetInt32();
        await ShiftDayAsync(runId, -1);

        var fresh = await StartAsync(s);
        Assert.NotEqual(runId, fresh.GetProperty("runId").GetInt32());
        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ProbeRuns.AnyAsync(r => r.Id == runId));
    }

    [Fact]
    public async Task Geloeschte_Uebung_Haelt_Die_Runde_Nicht_An()
    {
        // B-1750 review 1: deleting a bundle exercise mid-round takes its cards along (cascade); the round still reaches
        // its end and grades the cards that are left. Red if the current card is read at the cursor (the gap stops it).
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        var run = await StartAsync(s);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            // Delete the exercise of the first card, so the gap sits right at the cursor.
            var firstExercise = (await db.ProbeCards.SingleAsync(c => c.Id == run.GetProperty("card").GetProperty("cardId").GetInt32())).ExerciseId;
            db.Exercises.Remove(await db.Exercises.SingleAsync(e => e.Id == firstExercise));
            await db.SaveChangesAsync();
        }

        var result = await SitAsync(s, await StartAsync(s), KeyOf(a.Pairs, b.Pairs), _ => true);
        Assert.Equal(2, result.GetProperty("total").GetInt32());
        Assert.Equal(2, result.GetProperty("correct").GetInt32());
    }

    // ---- B-1771: a card that vanished under the round is answered by the round's real state, not "already answered" ----

    /// <summary>Deletes an exercise row directly (the cascade takes its round cards along) and answers like a delete would.</summary>
    private async Task<HttpResponseMessage> DeleteExerciseRowAsync(int exerciseId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.Exercises.Remove(await db.Exercises.SingleAsync(e => e.Id == exerciseId));
        await db.SaveChangesAsync();
        return new HttpResponseMessage(HttpStatusCode.NoContent);
    }

    private async Task<int> ExerciseOfCardAsync(int cardId)
    {
        using var scope = factory.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ProbeCards.SingleAsync(c => c.Id == cardId)).ExerciseId;
    }

    /// <summary>A client on a host of its own whose database commands pass <paramref name="window"/>.</summary>
    private HttpClient ChildThrough(Setup s, DeleteInWriteWindow window)
    {
        var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(sc => sc.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(window))));
        var child = host.CreateClient();
        child.DefaultRequestHeaders.Authorization = s.Child.DefaultRequestHeaders.Authorization;
        return child;
    }

    // The window opens at the load of the round, so the delete lands between that load and the request's write.
    private static bool LoadsRound(System.Data.Common.DbCommand c) => c.CommandText.Contains("FROM \"ProbeRuns\"", StringComparison.Ordinal);

    private static object AnswerOf(JsonElement state, IReadOnlyDictionary<string, string> key) => new
    {
        cardId = state.GetProperty("card").GetProperty("cardId").GetInt32(),
        givenAnswer = RightAnswer(state.GetProperty("card"), key),
    };

    /// <summary>
    /// AK 1: the card on screen loses its exercise before the child answers (the everyday case - a card stays up for
    /// seconds). The answer gets the round's current state (200) and the round ends with the cards that are left. Red: the
    /// load no longer holds the card, the cursor shows another one, and the child reads "already answered" (409).
    /// </summary>
    [Fact]
    public async Task Antwort_Auf_Karte_Ohne_Uebung_Liefert_Den_Stand_Der_Runde()
    {
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        var key = KeyOf(a.Pairs, b.Pairs);
        var run = await StartAsync(s);
        await DeleteExerciseRowAsync(await ExerciseOfCardAsync(run.GetProperty("card").GetProperty("cardId").GetInt32()));

        var res = await s.Child.PostAsJsonAsync($"{Probes(s)}/{run.GetProperty("runId").GetInt32()}/answers", AnswerOf(run, key));
        Assert.True(res.StatusCode == HttpStatusCode.OK, $"{res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        var state = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, state.GetProperty("total").GetInt32());
        Assert.Equal(0, state.GetProperty("answered").GetInt32());

        var result = await SitAsync(s, state, key, _ => true);
        Assert.Equal(2, result.GetProperty("total").GetInt32());
    }

    /// <summary>
    /// AK 2: the exercise is deleted between the answer's load and its write. 200 with the round's state. Red: the update
    /// of the vanished card hits no row, and the concurrency fallback answers "already answered" (409).
    /// </summary>
    [Fact]
    public async Task Antwort_Neben_Uebung_Loeschen_Liefert_Den_Stand_Der_Runde()
    {
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        var key = KeyOf(a.Pairs, b.Pairs);
        var run = await StartAsync(s);
        var exerciseId = await ExerciseOfCardAsync(run.GetProperty("card").GetProperty("cardId").GetInt32());
        var window = new DeleteInWriteWindow(LoadsRound, () => DeleteExerciseRowAsync(exerciseId));
        var child = ChildThrough(s, window);

        window.Armed = true;
        var res = await child.PostAsJsonAsync($"{Probes(s)}/{run.GetProperty("runId").GetInt32()}/answers", AnswerOf(run, key));
        Assert.True(window.Deleting is not null, "the delete must have started inside the answer request");
        Assert.Equal(HttpStatusCode.NoContent, (await window.Deleting!).StatusCode);

        Assert.True(res.StatusCode == HttpStatusCode.OK, $"{res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        var state = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, state.GetProperty("total").GetInt32());
        var result = await SitAsync(s, state, key, _ => true);
        Assert.Equal(2, result.GetProperty("total").GetInt32());
    }

    /// <summary>
    /// AK 3: the class test - and with it the round - is deleted between the answer's load and its write. 404, not
    /// "already answered". Red: the concurrency fallback answers 409 probe_out_of_order.
    /// </summary>
    [Fact]
    public async Task Antwort_Neben_Klassenarbeit_Loeschen_Liefert_404()
    {
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var run = await StartAsync(s);
        var window = new DeleteInWriteWindow(LoadsRound, () => s.Father.DeleteAsync($"/api/v1/supervisor/class-tests/{s.ClassTestId}"));
        var child = ChildThrough(s, window);

        window.Armed = true;
        var res = await child.PostAsJsonAsync($"{Probes(s)}/{run.GetProperty("runId").GetInt32()}/answers", AnswerOf(run, KeyOf(a.Pairs)));
        Assert.True(window.Deleting is not null, "the delete must have started inside the answer request");
        Assert.Equal(HttpStatusCode.NoContent, (await window.Deleting!).StatusCode);

        Assert.True(res.StatusCode == HttpStatusCode.NotFound, $"{res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        Assert.Equal("not_found", await CodeAsync(res));
    }

    /// <summary>
    /// AK 4: the exercise of graded cards is deleted between the submit's load and its write. The submit grades the round
    /// as it now stands (the other exercise's two cards), not "already submitted". Red: marking the vanished cards hits
    /// no row, and the concurrency fallback answers 409 probe_completed for an open round.
    /// </summary>
    [Fact]
    public async Task Abgabe_Neben_Uebung_Loeschen_Wertet_Den_Rest()
    {
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        var b = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id, b.Id);
        var key = KeyOf(a.Pairs, b.Pairs);
        var state = await StartAsync(s);
        var runId = state.GetProperty("runId").GetInt32();
        while (state.GetProperty("card").ValueKind != JsonValueKind.Null)
        {
            var next = await s.Child.PostAsJsonAsync($"{Probes(s)}/{runId}/answers", AnswerOf(state, key));
            Assert.Equal(HttpStatusCode.OK, next.StatusCode);
            state = await next.Content.ReadFromJsonAsync<JsonElement>();
        }
        var window = new DeleteInWriteWindow(LoadsRound, () => DeleteExerciseRowAsync(a.Id));
        var child = ChildThrough(s, window);

        window.Armed = true;
        var res = await child.PostAsync($"{Probes(s)}/{runId}/submit", null);
        Assert.True(window.Deleting is not null, "the delete must have started inside the submit request");
        Assert.Equal(HttpStatusCode.NoContent, (await window.Deleting!).StatusCode);

        Assert.True(res.StatusCode == HttpStatusCode.OK, $"{res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        var result = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, result.GetProperty("total").GetInt32());
        Assert.Equal(2, result.GetProperty("correct").GetInt32());
    }

    /// <summary>
    /// AK 5: a true double tap stays named - the second answer to the same card is "already answered". Guards the reload
    /// of AK 1-2 against swallowing the double tap into a 200.
    /// </summary>
    [Fact]
    public async Task Zweite_Antwort_Auf_Dieselbe_Karte_Bleibt_Out_Of_Order()
    {
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var run = await StartAsync(s);
        var url = $"{Probes(s)}/{run.GetProperty("runId").GetInt32()}/answers";
        var body = AnswerOf(run, KeyOf(a.Pairs));
        Assert.Equal(HttpStatusCode.OK, (await s.Child.PostAsJsonAsync(url, body)).StatusCode);

        var again = await s.Child.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("probe_out_of_order", await CodeAsync(again));
    }

    [Fact]
    public async Task Entferntes_Wort_Wird_Uebersprungen()
    {
        // B-1750 review 1, the item case: a word removed from the exercise mid-round has no card to show any more; the
        // round passes it without an answer instead of standing still. Red without the skip in StateAsync.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        Assert.Equal(2, (await StartAsync(s)).GetProperty("total").GetInt32());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var last = await db.ExerciseItems.Where(i => i.ExerciseId == a.Id).OrderByDescending(i => i.OrderIndex).FirstAsync();
            db.ExerciseItems.Remove(last);
            await db.SaveChangesAsync();
        }

        var result = await SitAsync(s, await StartAsync(s), KeyOf(a.Pairs), _ => true);
        Assert.Equal(JsonValueKind.Null, result.GetProperty("forecastGrade").ValueKind); // the content changed: nothing graded
    }

    [Fact]
    public async Task Bearbeitete_Uebung_Gibt_Keine_Prognose()
    {
        // B-1750 review 2: when every exercise of the round was edited since the start, nothing is graded - the result has
        // no percent and no grade (not a grade 6), it is not the day's forecast, and the day's next round takes that place.
        var s = await SetupAsync();
        var a = await WordsAsync(s.Father);
        await AssignAsync(s, a.Id);
        var key = KeyOf(a.Pairs);
        var run = await StartAsync(s);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var exercise = await db.Exercises.SingleAsync(e => e.Id == a.Id);
            exercise.ConfigJson += " ";
            await db.SaveChangesAsync();
        }

        var edited = await SitAsync(s, run, key, _ => true);
        Assert.Equal(0, edited.GetProperty("total").GetInt32());
        Assert.Equal(JsonValueKind.Null, edited.GetProperty("percent").ValueKind);
        Assert.Equal(JsonValueKind.Null, edited.GetProperty("forecastGrade").ValueKind);
        Assert.False(edited.GetProperty("countsForDay").GetBoolean());

        var next = await SitAsync(s, await StartAsync(s), key, _ => true);
        Assert.True(next.GetProperty("countsForDay").GetBoolean());
        var day = Assert.Single((await s.Father.GetFromJsonAsync<JsonElement>(Probes(s))).GetProperty("days").EnumerateArray());
        Assert.Equal(next.GetProperty("runId").GetInt32(), day.GetProperty("runId").GetInt32());
    }

    private async Task ShiftDayAsync(int runId, int days)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var row = await db.ProbeRuns.SingleAsync(r => r.Id == runId);
        row.Day = row.Day.AddDays(days);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Runde_Zieht_Hoechstens_Die_Konfigurierte_Zahl()
    {
        // Decision 3: a large bundle is sampled, not asked whole (default cap 20).
        var s = await SetupAsync();
        var many = Enumerable.Range(0, 25).Select(i => ($"w{i}-{Guid.NewGuid():N}"[..14], $"Wort{i}")).ToArray();
        await AssignAsync(s, await TestApi.CreateLongVocabExerciseAsync(factory, s.Father, "en", "de", many));

        var run = await StartAsync(s);
        Assert.Equal(20, run.GetProperty("total").GetInt32());
    }

    // ---- B-1754: the readiness says whether a mock exam would find a card to ask ----

    private static async Task<bool> HasCheckableCardsAsync(Setup s) =>
        (await s.Child.GetFromJsonAsync<JsonElement>(
            $"/api/v1/student/children/{s.ChildId}/class-tests/{s.ClassTestId}/readiness"))
        .GetProperty("hasCheckableCards").GetBoolean();

    /// <summary>
    /// AK 1-3: the child's readiness carries the mock exam's own answer to "is there anything to ask?" - false for an
    /// empty bundle and for one holding only a set-graded list (the start answers no_checkable_content there), true as
    /// soon as a checkable exercise joins, also behind the set-graded one (the list is the lower id, so a check that stops
    /// at the first exercise instead of the first card would say false). Red without the field, or when the readiness
    /// reads "has exercises" instead of the candidate search.
    /// </summary>
    [Fact]
    public async Task Bereitschaft_Sagt_Ob_Die_Probe_Etwas_Fragen_Kann()
    {
        var s = await SetupAsync();
        Assert.False(await HasCheckableCardsAsync(s));

        var list = await CreateSetListAsync(s.Father);
        await AssignAsync(s, list);
        Assert.False(await HasCheckableCardsAsync(s));
        Assert.Equal("no_checkable_content", await CodeAsync(await s.Child.PostAsync(Probes(s), null)));

        var words = await WordsAsync(s.Father);
        Assert.True(words.Id > list, "the checkable exercise must come after the set-graded one");
        await AssignAsync(s, words.Id);
        Assert.True(await HasCheckableCardsAsync(s));
        Assert.Equal(HttpStatusCode.OK, (await s.Child.PostAsync(Probes(s), null)).StatusCode);
    }

    /// <summary>A set-graded list (ordered: false) - graded as a whole, so it has no single card a mock exam could ask.</summary>
    private static async Task<int> CreateSetListAsync(HttpClient father)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Probe-Liste") }));
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Liste");
        return await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/list", new
            {
                title = TestApi.UniqueName("Drei Länder"),
                orderIndex = 1,
                rewardPoints = 5,
                config = new
                {
                    instruction = "Nenne drei Länder.",
                    ordered = false,
                    items = new object[] { new { value = "Bayern" }, new { value = "Hessen" }, new { value = "Berlin" } },
                },
            }));
    }
}
