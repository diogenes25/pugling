using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// End-to-end of the new position-based practicing (stage 3): a catalog exercise is played via a
/// study plan position, content comes from the exercise config, Leitner progress runs through
/// <see cref="PositionItemProgress"/>. The position is seeded directly (position CRUD follows in stage 5).
/// </summary>
public class PositionPracticeFlowTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory _factory = factory;

    [Fact]
    public async Task Vokabel_Position_RichtigGetippt_BringtPunkteUndBoxAufstieg()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";

        // Start the session
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(baseUrl, new { }));

        // Cards: both items are new → due; a typed stage → no solution included.
        var cards = await (await child.GetAsync($"{baseUrl}/{sessionId}/cards"))
            .Content.ReadFromJsonAsync<List<JsonElement>>();
        Assert.Equal(2, cards!.Count);
        // B-597: free text shows the German word and expects the learnt one.
        Assert.Equal("hallo", cards[0].GetProperty("prompt").GetString());
        Assert.Equal(JsonValueKind.Null, cards[0].GetProperty("reveal").ValueKind);

        // A correct answer on item 0 → graded
        var review = await child.PostAsJsonAsync($"{baseUrl}/{sessionId}/review",
            new { itemIndex = 0, givenAnswer = "hello" });
        var outcome = await review.Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.True(outcome, "wasCorrect");
        Assert.True(outcome.GetProperty("awarded").GetInt32() > 0);
        Assert.Equal(TestApi.ClimbedBox + 1, outcome.GetProperty("box").GetInt32()); // one box up

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var prog = db.PositionItemProgress.Single(p => p.PlanPositionId == positionId && p.ItemIndex == 0);
        Assert.Equal(TestApi.ClimbedBox + 1, prog.Box);
        Assert.NotNull(prog.IntroducedAt);
        Assert.True(db.ChildPointsEntries.Where(e => e.ChildId == 1 && e.Kind == PointKind.Base).Sum(e => e.Amount) > 0);
    }

    /*
     * Since B-65 every declared translation counts on the typed stages. On self-assessment the CHILD decides,
     * though - and whoever thought of "sehr groß" and is shown only "riesig" marks themselves wrong. The same
     * damage as the original defect, this time self-inflicted (B-70).
     * The direction swap is covered by `PositionTestFlowTests.Rueckwaerts_DecktKeineAlternativeAuf` - the helper
     * that flips the direction lives there.
     */
    [Fact]
    public async Task Selbsteinschaetzung_DecktJedeGleichwertigeUebersetzungAuf()
    {
        var father = await TestApi.AdultAsync(_factory);
        var (_, key) = await TestApi.CreateStoreVocabAsync(father, "huge", "riesig",
            translationAlternatives: ["sehr groß"]);
        var exerciseId = await TestApi.CreateVocabRefExerciseAsync(father, key);
        var child = await TestApi.ChildAsync(_factory);

        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.SelfAssess);
        var karte = await ErsteKarteAsync(child, planId, positionId);
        Assert.Equal("riesig", karte.GetProperty("reveal").GetString());
        Assert.Equal(new[] { "sehr groß" },
            karte.GetProperty("revealAlternatives").EnumerateArray().Select(a => a.GetString()).ToArray());

        // The typed stage keeps withholding both - the alternative is no side door into the solution.
        var (typedPlanId, typedPositionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var getippt = await ErsteKarteAsync(child, typedPlanId, typedPositionId);
        Assert.Equal(JsonValueKind.Null, getippt.GetProperty("reveal").ValueKind);
        Assert.Equal(JsonValueKind.Null, getippt.GetProperty("revealAlternatives").ValueKind);
    }

    /// <summary>The first card of a fresh practice session – shared by the reveal tests.</summary>
    private static async Task<JsonElement> ErsteKarteAsync(HttpClient child, int planId, int positionId)
    {
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(baseUrl, new { }));
        var cards = await child.GetFromJsonAsync<List<JsonElement>>($"{baseUrl}/{sessionId}/cards");
        return cards![0];
    }

    // ─────────────────────────────────── B-66: the letter-box mask fixes punctuation/spacing

    [Fact]
    public async Task LetterBoxes_MehrteiligeLoesung_TraegtDieMaskeMitFestenTrennzeichen()
    {
        var father = await TestApi.AdultAsync(_factory);
        // The learnt word is the typed side on letter boxes (B-597), and it is the one that needs a space to test the mask.
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ("to grow up", "aufwachsen"));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.LetterBoxes);
        var child = await TestApi.ChildAsync(_factory);
        var karte = await ErsteKarteAsync(child, planId, positionId);

        Assert.Equal(10, karte.GetProperty("answerLength").GetInt32()); // "to grow up".Length
        Assert.Equal("__ ____ __", karte.GetProperty("answerPattern").GetString());
        // Still withheld like the length - a typed stage never reveals the solution itself.
        Assert.Equal(JsonValueKind.Null, karte.GetProperty("reveal").ValueKind);
    }

    // ─────────────────────────────────── B-96: ShowBoth is a free display stage, not self-assessment

    [Fact]
    public async Task ShowBoth_ZeigtBeideSeitenSofort_UndIstAlsAnzeigenurMarkiert()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.ShowBoth);
        var child = await TestApi.ChildAsync(_factory);

        var karte = await ErsteKarteAsync(child, planId, positionId);
        // Both sides at once - front (prompt) AND back (reveal), like self-assessment, but flagged distinctly.
        Assert.Equal("hello", karte.GetProperty("prompt").GetString());
        Assert.Equal("hallo", karte.GetProperty("reveal").GetString());
        Assert.True(karte.GetProperty("displayOnly").GetBoolean());
    }

    [Fact]
    public async Task ShowBoth_ZaehltAlsGeuebtAberNichtAlsTrefferOderBoxbewegung()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        // A fresh child: an isolated wallet, so the coin count below is not contaminated by other tests
        // sharing the default child (id 1) in this fixture's database.
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = "ShowBoth-Kind", pin = "7501" }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.ShowBoth, childId: childId);
        var child = await TestApi.ChildAsync(_factory, childId, "7501");
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(baseUrl, new { }));

        // Even a client claiming "wasKnown: true" must not be scored or move the box - the server enforces
        // this from the stage, not from trusting the client's self-report (there is none on this stage).
        var review = await child.PostAsJsonAsync($"{baseUrl}/{sessionId}/review",
            new { itemIndex = 0, wasKnown = true });
        var outcome = await review.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, outcome.GetProperty("awarded").GetInt32());
        Assert.Equal(TestApi.ClimbedBox, outcome.GetProperty("box").GetInt32()); // unmoved (never applied)

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var prog = db.PositionItemProgress.Single(p => p.PlanPositionId == positionId && p.ItemIndex == 0);
        Assert.Equal(TestApi.ClimbedBox, prog.Box);
        Assert.Equal(0, prog.ReviewCount); // ApplyReview never ran - "practiced" is not "reviewed"
        // But it IS counted as practiced: the introduction is stamped, same as any other first contact.
        Assert.NotNull(prog.IntroducedAt);
        Assert.Equal(0, db.ChildPointsEntries.Count(e => e.ChildId == childId && e.Kind == PointKind.Base));
        // The cross-plan history must not carry a verdict either - a spoofed "wasKnown: true" must not turn
        // into a "correctly answered" row on a stage that never judges anything (pugling-reviewer finding).
        var historyRow = db.ItemReviewEvents.Single(e => e.ChildId == childId && e.PlanPositionId == positionId);
        Assert.False(historyRow.WasCorrect);
    }

    [Fact]
    public async Task ShowBoth_AlsKlausurstufe_WirdAbgelehnt()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.ShowBoth);
        var child = await TestApi.ChildAsync(_factory);

        var res = await child.PostAsJsonAsync(
            $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests", new { });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("stage_not_testable", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    /// <summary>
    /// A display-only day must leave exactly one playable way in, and that way has to discharge the duty.
    /// Otherwise the position is a dead end: the daily mission offers only the test button, the test answers
    /// <c>stage_not_testable</c>, and a mandatory cadence books the coin penalty for a duty the product blocks.
    /// </summary>
    [Fact]
    public async Task ShowBoth_OhneLeitner_IstNichtPruefbar_UndDieGespielteRundeErfuelltDiePflicht()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = "Kennenlern-Kind", pin = "7502" }));
        // Exactly the shape the seed and the father's wizard produce: a display stage, no Leitner, daily duty.
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.ShowBoth,
            childId: childId, cadence: GoalCadence.Daily, useLeitner: false);
        var child = await TestApi.ChildAsync(_factory, childId, "7502");

        var vorher = (await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/study-plans/{planId}/overview"))
            .GetProperty("today").GetProperty("positions").EnumerateArray().Single();
        // Not testable TODAY although the type has a check mode - the client must not offer the test button.
        Assert.Equal("StudyPlanTest", vorher.GetProperty("checkMode").GetString());
        Assert.False(vorher.GetProperty("testable").GetBoolean());
        Assert.False(vorher.GetProperty("goalMet").GetBoolean());

        // Play the whole round: two cards, "Weiter" each time (no verdict on this stage).
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(baseUrl, new { }));
        foreach (var itemIndex in new[] { 0, 1 })
            Assert.Equal(HttpStatusCode.OK,
                (await child.PostAsJsonAsync($"{baseUrl}/{sessionId}/review", new { itemIndex })).StatusCode);

        var nachher = (await child.GetFromJsonAsync<JsonElement>($"/api/v1/student/study-plans/{planId}/overview"))
            .GetProperty("today").GetProperty("positions").EnumerateArray().Single();
        JsonAssert.True(nachher, "goalMet");
    }

    /// <summary>
    /// B-117 (found in a browser rollengang of B-114): the position CARD already knew it could not be
    /// tested (<see cref="ShowBoth_OhneLeitner_IstNichtPruefbar_UndDieGespielteRundeErfuelltDiePflicht"/>),
    /// but the SESSION did not - <c>SohnPractice.tsx</c>'s "Weiter zum Test"/"Zum Test" buttons after a
    /// round (or when nothing is due) had no field to gate on and always offered the exam, which then
    /// answered <c>stage_not_testable</c> and rendered its raw English detail text straight to the child.
    /// </summary>
    [Fact]
    public async Task ShowBoth_PracticeSessionTraegtTestableFalse()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = "Kennenlern-Kind-2", pin = "7503" }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.ShowBoth,
            childId: childId, cadence: GoalCadence.Daily, useLeitner: false);
        var child = await TestApi.ChildAsync(_factory, childId, "7503");
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";

        var start = await (await child.PostAsJsonAsync(baseUrl, new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(start.GetProperty("testable").GetBoolean());

        // Re-reading the same session (as the "done"/"empty" screens do) must agree - not just the start response.
        var sessionId = start.GetProperty("id").GetInt32();
        var reread = await child.GetFromJsonAsync<JsonElement>($"{baseUrl}/{sessionId}");
        Assert.False(reread.GetProperty("testable").GetBoolean());
    }

    /// <summary>Counter-proof to <see cref="ShowBoth_PracticeSessionTraegtTestableFalse"/>: a normal typed stage stays
    /// testable.</summary>
    [Fact]
    public async Task GetippteStufe_PracticeSessionTraegtTestableTrue()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";

        var start = await (await child.PostAsJsonAsync(baseUrl, new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(start.GetProperty("testable").GetBoolean());
    }

    [Fact]
    public async Task Vokabel_Position_ZweiteWertungAmSelbenTag_WirdNichtGewertet()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(baseUrl, new { }));

        // The first grading: 200 + a result
        var first = await child.PostAsJsonAsync($"{baseUrl}/{sessionId}/review", new { itemIndex = 0, givenAnswer = "hello" });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Grading the same card again on the same day: only recorded, no further points (anti-farming).
        // The cursor moves on (200), but no points flow.
        var second = await child.PostAsJsonAsync($"{baseUrl}/{sessionId}/review", new { itemIndex = 0, givenAnswer = "hello" });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var secondOutcome = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, secondOutcome.GetProperty("awarded").GetInt32());
    }

    [Fact]
    public async Task Vokabel_Position_FalscheAntwort_BleibtInBox1UndFaellig()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(baseUrl, new { }));

        var review = await child.PostAsJsonAsync($"{baseUrl}/{sessionId}/review", new { itemIndex = 0, givenAnswer = "falsch" });
        var outcome = await review.Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.False(outcome, "wasCorrect");
        Assert.Equal(0, outcome.GetProperty("awarded").GetInt32());
        Assert.Equal(1, outcome.GetProperty("box").GetInt32());
    }

    [Fact]
    public async Task Position_UnbekanntFuerDenPlan_LiefertNotFound()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);

        // A position that does not exist (in this plan) → the start must return 404, not play into the void.
        var res = await child.PostAsJsonAsync(
            $"/api/v1/student/study-plans/{planId}/positions/{positionId + 999}/practice-sessions", new { });
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Sitzung_Wird_Einzeln_Gelesen()
    {
        // The single view of the session (a C3 coverage gap): the client fetches it after a reload to find
        // cursor and mode again without starting a second session.
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var sitzung = await (await child.GetAsync($"{TestApi.PracticeBase(planId, positionId)}/{sessionId}"))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(sessionId, sitzung.GetProperty("id").GetInt32());
        Assert.Equal(positionId, sitzung.GetProperty("positionId").GetInt32());
        Assert.Equal(0, sitzung.GetProperty("reviewCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound,
            (await child.GetAsync($"{TestApi.PracticeBase(planId, positionId)}/{sessionId + 999}")).StatusCode);
    }

    /// <summary>
    /// B-522 AK 1 and AK 3: the practice session reports the exam attempts still startable today, by the same
    /// count that locks the exam start. Red when the field is missing, when an open attempt counts as used up
    /// (the second, still open attempt must leave 1), or when the start's lock got lost in the move.
    /// </summary>
    [Fact]
    public async Task Sitzung_Nennt_Die_Restversuche_Des_Tests()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionUrl = $"{TestApi.PracticeBase(planId, positionId)}/{await TestApi.StartPositionSessionAsync(child, planId, positionId)}";
        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        async Task<int> LeftAsync() => (await child.GetFromJsonAsync<JsonElement>(sessionUrl)).GetProperty("testAttemptsLeft").GetInt32();
        async Task SubmitAsync(int attemptId) => (await child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new
        {
            answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "falsch" } },
        })).EnsureSuccessStatusCode();

        Assert.Equal(2, await LeftAsync());

        var first = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        Assert.Equal(1, await LeftAsync());
        await SubmitAsync(first);
        Assert.Equal(1, await LeftAsync());

        // The second attempt is started but still open: it is resumed, not lost, so one stays startable.
        var second = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
        Assert.Equal(1, await LeftAsync());
        await SubmitAsync(second);
        Assert.Equal(0, await LeftAsync());

        var third = await child.PostAsJsonAsync(testsUrl, new { });
        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("test_attempts_exhausted", (await third.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    /// <summary>
    /// B-522 AK 2: the supervisor is exempt from the cap, so his view of the session shows the daily maximum even
    /// after the child used both attempts. Red when the exemption is missing (he would see 0).
    /// </summary>
    [Fact]
    public async Task Sitzung_Zeigt_Dem_Supervisor_Die_Volle_Versuchszahl()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionUrl = $"{TestApi.PracticeBase(planId, positionId)}/{await TestApi.StartPositionSessionAsync(child, planId, positionId)}";
        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        for (var i = 0; i < 2; i++)
        {
            var attemptId = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
            (await child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new
            {
                answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "goodbye" } },
            })).EnsureSuccessStatusCode();
        }

        Assert.Equal(0, (await child.GetFromJsonAsync<JsonElement>(sessionUrl)).GetProperty("testAttemptsLeft").GetInt32());
        Assert.Equal(2, (await father.GetFromJsonAsync<JsonElement>(sessionUrl)).GetProperty("testAttemptsLeft").GetInt32());
    }

    /// <summary>
    /// Code review (B-522): a token carrying both the supervisor and the student role is capped at the exam start
    /// (the start asks <c>IsStudent</c>), so the session must show it the same count - not the supervisor's maximum.
    /// Red when the session decides by <c>IsSupervisor</c> (it would show 2 while the start answers
    /// <c>test_attempts_exhausted</c>).
    /// </summary>
    [Fact]
    public async Task Doppelrolle_Sieht_Dieselben_Restversuche_Wie_Der_Teststart()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var testsUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        for (var i = 0; i < 2; i++)
        {
            var attemptId = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(testsUrl, new { }), "attemptId");
            (await child.PostAsJsonAsync($"{testsUrl}/{attemptId}/submit", new
            {
                answers = new[] { new { itemIndex = 0, givenAnswer = "hello" }, new { itemIndex = 1, givenAnswer = "falsch" } },
            })).EnsureSuccessStatusCode();
        }
        var both = DualRoleClient(adultId: 1, childId: 1);
        var sessionUrl = $"{TestApi.PracticeBase(planId, positionId)}/{await TestApi.StartPositionSessionAsync(both, planId, positionId)}";

        var start = await both.PostAsJsonAsync(testsUrl, new { });

        Assert.Equal("test_attempts_exhausted", (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(0, (await both.GetFromJsonAsync<JsonElement>(sessionUrl)).GetProperty("testAttemptsLeft").GetInt32());
    }

    /// <summary>
    /// Code review (B-522): the heartbeat fires every few seconds and skips the attempt count, so its answer leaves
    /// <c>testAttemptsLeft</c> null while a read of the same session carries it. Red when the heartbeat counts again.
    /// </summary>
    [Fact]
    public async Task Heartbeat_Zaehlt_Die_Restversuche_Nicht()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionUrl = $"{TestApi.PracticeBase(planId, positionId)}/{await TestApi.StartPositionSessionAsync(child, planId, positionId)}";

        TestApi.BackdateSession(_factory, int.Parse(sessionUrl.Split('/')[^1], System.Globalization.CultureInfo.InvariantCulture), 60);
        var beat = await (await child.PostAsJsonAsync($"{sessionUrl}/heartbeat", new { seconds = 5, active = true }))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(JsonValueKind.Null, beat.GetProperty("testAttemptsLeft").ValueKind);
        Assert.Equal(5, beat.GetProperty("activeSeconds").GetInt32());
        Assert.Equal(2, (await child.GetFromJsonAsync<JsonElement>(sessionUrl)).GetProperty("testAttemptsLeft").GetInt32());
    }

    // A token with the supervisor AND the student role, issued like a login would issue it for an account carrying
    // both profiles. No seeded account has both, so the token is minted directly with the server's own signer.
    private HttpClient DualRoleClient(int adultId, int childId)
    {
        var tokens = _factory.Services.GetRequiredService<Pugling.Api.Auth.TokenService>();
        var (token, _) = tokens.IssueForAccount(new Account { Id = 1, DisplayName = "Doppelrolle" },
        [
            new AccountProfile { Role = ProfileRole.Supervisor, AdultId = adultId },
            new AccountProfile { Role = ProfileRole.Student, ChildId = childId },
        ]);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>
    /// B-529 AK 1 and AK 2: a rule task's hint comes back after the answer as its explanation - on a wrong answer
    /// and on a right one. Red when <c>ReviewOutcome</c> carries no explanation, or only misses get one.
    /// </summary>
    [Fact]
    public async Task Regelaufgabe_Erklaert_Nach_Der_Antwort_Die_Regel()
    {
        var father = await TestApi.AdultAsync(_factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Regel-Fach") }));
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/grammar", new
            {
                title = TestApi.UniqueName("Regelaufgaben"),
                orderIndex = 1,
                rewardPoints = 5,
                config = new
                {
                    instruction = "Setze ein.",
                    tasks = new[]
                    {
                        new { prompt = "Je vais ___ (à + le) cinéma.", answer = "au", ruleHint = "à + le wird zu au" },
                        new { prompt = "Il parle ___ (de + les) amis.", answer = "des", ruleHint = "de + les wird zu des" },
                    },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var wrong = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 0, givenAnswer: "à le"))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.False(wrong, "wasCorrect");
        Assert.Equal("à + le wird zu au", wrong.GetProperty("explanation").GetString());

        var right = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 1, givenAnswer: "des"))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.True(right, "wasCorrect");
        Assert.Equal("de + les wird zu des", right.GetProperty("explanation").GetString());
    }

    /// <summary>
    /// B-1561: a translation sentence may carry an explanation. It comes back with the review of a wrong and of a right
    /// answer, survives the round trip through the creator API, and is no tip before the answer (it may quote the solution).
    /// Red when the type drops the field (the first two reviews) or also hands it out as the hint (hasHint); the GET
    /// goes red when the contract loses the field (400 unknown_field on save).
    /// </summary>
    [Fact]
    public async Task Uebersetzung_Erklaert_Nach_Der_Antwort_Und_Nie_Davor()
    {
        var father = await TestApi.AdultAsync(_factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Satz-Fach") }));
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/translation", new
            {
                title = TestApi.UniqueName("Sätze"),
                orderIndex = 1,
                rewardPoints = 5,
                config = new
                {
                    sourceLang = "de",
                    targetLang = "fr",
                    items = new[]
                    {
                        new { source = "Ich sehe dich nicht.", target = "Je ne te vois pas.", explanation = (string?)"ne … pas umschließt Pronomen und Verb" },
                        new { source = "Er sagt, dass es regnet.", target = "Il dit qu'il pleut.", explanation = (string?)"que wird vor il zu qu'" },
                        new { source = "Es regnet.", target = "Il pleut.", explanation = (string?)null },
                    },
                },
            }));

        var saved = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/exercises/{exerciseId}");
        var items = saved.GetProperty("config").GetProperty("items");
        Assert.Equal("ne … pas umschließt Pronomen und Verb", items[0].GetProperty("explanation").GetString());
        Assert.Equal(JsonValueKind.Null, items[2].GetProperty("explanation").ValueKind);

        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)Exercises.HelpStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var next = await child.GetFromJsonAsync<JsonElement>($"{TestApi.PracticeBase(planId, positionId)}/{sessionId}/next");
        Assert.Equal(0, next.GetProperty("card").GetProperty("itemIndex").GetInt32());
        JsonAssert.False(next.GetProperty("card"), "hasHint");

        var wrong = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 0, givenAnswer: "Je te vois pas."))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.False(wrong, "wasCorrect");
        Assert.Equal("ne … pas umschließt Pronomen und Verb", wrong.GetProperty("explanation").GetString());

        var right = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 1, givenAnswer: "Il dit qu'il pleut."))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.True(right, "wasCorrect");
        Assert.Equal("que wird vor il zu qu'", right.GetProperty("explanation").GetString());

        var plain = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 2, givenAnswer: "Il pleut."))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, plain.GetProperty("explanation").ValueKind);
    }

    /// <summary>
    /// B-529 AK 3: a vocabulary hint is help before the answer ("beginnt mit h"), not an explanation, so the review
    /// of a vocabulary card names none. Red when the outcome hands out <c>ContentItem.Hint</c> instead of
    /// <c>Explanation</c>.
    /// </summary>
    [Fact]
    public async Task Vokabel_Hat_Keine_Erklaerung_Auch_Mit_Tipp()
    {
        var father = await TestApi.AdultAsync(_factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Tipp-Fach") }));
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/vocabulary", new
            {
                title = "Mit Tipp",
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    direction = "front-to-back",
                    sourceLang = "en",
                    targetLang = "de",
                    items = new[] { new { front = "hello", back = "hallo", hint = "beginnt mit h" } },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)TestStage.FreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var wrong = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 0, givenAnswer: "falsch"))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.False(wrong, "wasCorrect");
        Assert.Equal(JsonValueKind.Null, wrong.GetProperty("explanation").ValueKind);
    }
}
