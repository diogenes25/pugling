using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-625 AK 1-3, 6, 7: a word-list entry with several forms is asked one form per field on every path the child types -
/// practice, position test, bonus training, the supervisor's preview. The card names the fields (and their masks on the
/// letter-box stage), the answer carries the fields, the result says per field whether it hit. Practice counts at least
/// half of the parts half (B-624's outcome), the test stays binary. The rule itself is unit-tested in
/// <see cref="EingabefeldJeTeilTests"/>.
/// </summary>
public class EingabefeldJeTeilPfadTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Child, HttpClient Father, int PlanId, int PositionId, int ExerciseId,
        DateTimeOffset Start);

    private const string Quel = "quel / quelle / quels / quelles";
    private static readonly string[] All = ["quelles", "quel", "quels", "quelle"];
    private static readonly string[] ThreeOfFour = ["quel", "quelle", "quels", "quell"];
    private static readonly string[] OneOfFour = ["quel", "x", "y", "z"];

    private static readonly (string, string)[] Words =
        [(Quel, "welcher"), ("un mono / une mono", "ein Einsprachiger"), ("le vélo / la bicyclette", "das Fahrrad")];

    /// <summary>
    /// AK 1, card: the letter-box stage names four fields, one mask per form, none with the separators. Red when the
    /// facets leave the fields out or build the mask over the whole entry.
    /// </summary>
    [Fact]
    public async Task Kaestchen_Karte_Hat_Eine_Reihe_Je_Form()
    {
        var s = await SetupAsync(startBox: 3, TestStage.LetterBoxes);
        var cards = await s.Child.GetFromJsonAsync<JsonElement>(
            $"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{await SessionAsync(s)}/cards");
        var card = cards.EnumerateArray().Single(c => c.GetProperty("itemIndex").GetInt32() == 0);

        Assert.Equal(4, card.GetProperty("answerFields").GetInt32());
        Assert.Equal(["____", "______", "_____", "_______"],
            card.GetProperty("answerPatterns").EnumerateArray().Select(p => p.GetString()!).ToArray());
    }

    /// <summary>AK 1, free text: four fields, no masks. Red when the field count is missing outside the letter boxes.</summary>
    [Fact]
    public async Task Freitext_Karte_Hat_Vier_Felder()
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var cards = await s.Child.GetFromJsonAsync<JsonElement>(
            $"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{await SessionAsync(s)}/cards");
        var card = cards.EnumerateArray().Single(c => c.GetProperty("itemIndex").GetInt32() == 0);

        Assert.Equal(4, card.GetProperty("answerFields").GetInt32());
        Assert.Equal(JsonValueKind.Null, card.GetProperty("answerPatterns").ValueKind);
    }

    /// <summary>
    /// AK 2, practice: all four forms in another order → right, box 3 → 4, per field all hit. Red when the fields are not
    /// assigned in any order (or one meaning still counts for the card).
    /// </summary>
    [Fact]
    public async Task Ueben_Alle_Formen_In_Beliebiger_Reihenfolge_Richtig()
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var outcome = await ReviewAsync(s, await SessionAsync(s), 0, All);

        Assert.True(outcome.GetProperty("wasCorrect").GetBoolean());
        Assert.False(outcome.GetProperty("partlyRight").GetBoolean());
        Assert.Equal([true, true, true, true], Fields(outcome));
        Assert.Equal(4, Progress(s.PositionId, 0).Box);
    }

    /// <summary>
    /// AK 3, practice: three of four → half: not right, box holds at 3 and comes back after box 3's interval, no coins,
    /// the fourth field marked. Red when the partial answer runs the miss branch (box 1), pays, or is not flagged.
    /// </summary>
    [Fact]
    public async Task Ueben_Drei_Von_Vier_Zaehlt_Halb()
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var coinsBefore = Coins();
        var outcome = await ReviewAsync(s, await SessionAsync(s), 0, ThreeOfFour);

        Assert.False(outcome.GetProperty("wasCorrect").GetBoolean());
        Assert.True(outcome.GetProperty("partlyRight").GetBoolean());
        Assert.False(outcome.GetProperty("accentSlip").GetBoolean());
        Assert.False(outcome.GetProperty("misspelled").GetBoolean());
        Assert.Equal([true, true, true, false], Fields(outcome));
        Assert.Equal(0, outcome.GetProperty("awarded").GetInt32());
        var prog = Progress(s.PositionId, 0);
        Assert.Equal(3, prog.Box);
        Assert.Equal(DateOnly.FromDateTime(s.Start.UtcDateTime).AddDays(4), prog.DueOn);
        Assert.Equal(coinsBefore, Coins());
        // B-1493: the history keeps the half apart from the accent slip, so the grade reads x3/4 and the accent report stays empty.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var row = db.ItemReviewEvents.Single(e => e.PlanPositionId == s.PositionId);
        Assert.True(row.PartlyRight);
        Assert.False(row.AccentSlip);
        // The stored flag reaches the grade: red when AnswerOf drops it (the word would be cut to half, not three quarters).
        Assert.True(KnowledgeCalculator.AnswerOf(row, DateTime.MinValue).PartlyRight);
    }

    /// <summary>AK 3, practice: one of four → wrong, box 1. Red when the half threshold is below a half.</summary>
    [Fact]
    public async Task Ueben_Einer_Von_Vier_Ist_Falsch()
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var outcome = await ReviewAsync(s, await SessionAsync(s), 0, OneOfFour);

        Assert.False(outcome.GetProperty("wasCorrect").GetBoolean());
        Assert.False(outcome.GetProperty("partlyRight").GetBoolean());
        Assert.Equal(1, Progress(s.PositionId, 0).Box);
        using var scope = factory.Services.CreateScope();
        Assert.False(scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ItemReviewEvents
            .Any(e => e.PlanPositionId == s.PositionId && e.PartlyRight));
    }

    /// <summary>
    /// Decision 3, combo: hit, half, hit → combo 1, 1, 2. Red when the partial answer breaks the streak (third 1) or
    /// extends it (second 2).
    /// </summary>
    [Fact]
    public async Task Ueben_Halb_Reisst_Die_Combo_Nicht()
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var session = await SessionAsync(s);
        var combos = new List<int>
        {
            (await ReviewAsync(s, session, 1, ["un mono", "une mono"])).GetProperty("combo").GetInt32(),
            (await ReviewAsync(s, session, 0, ThreeOfFour)).GetProperty("combo").GetInt32(),
            (await ReviewAsync(s, session, 2, ["la bicyclette", "le vélo"])).GetProperty("combo").GetInt32(),
        };
        Assert.Equal([1, 1, 2], combos);
    }

    /// <summary>
    /// AK 3 and 7, test: three of four is wrong in the test, all four right; the result names each field. Red when the
    /// test counts the partial answer, or the result carries no field verdicts.
    /// </summary>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task Abschlusstest_Bleibt_Binaer(bool all, int correctItems)
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var baseUrl = $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await s.Child.PostAsJsonAsync(baseUrl, new { }), "attemptId");
        var given = all ? All : ThreeOfFour;
        var submit = await s.Child.PostAsJsonAsync($"{baseUrl}/{attemptId}/submit", new
        {
            answers = new object[]
            {
                new { itemIndex = 0, givenParts = given },
                new { itemIndex = 1, givenParts = new[] { "x", "y" } },
                new { itemIndex = 2, givenParts = new[] { "x", "y" } },
            },
        });

        Assert.True(submit.IsSuccessStatusCode, await submit.Content.ReadAsStringAsync());
        var res = await submit.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(correctItems, res.GetProperty("correctItems").GetInt32());
        var item = res.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("itemIndex").GetInt32() == 0);
        Assert.Equal(all ? [true, true, true, true] : [true, true, true, false], Fields(item));
        Assert.Equal(string.Join(" / ", given), item.GetProperty("givenAnswer").GetString());
    }

    /// <summary>AK 6, preview: same rule, result per field. Red when the preview grades a single meaning as right.</summary>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task Vorschau_Wertet_Je_Feld(bool all, int correct)
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var res = await s.Father.PostAsJsonAsync($"/api/v1/creator/exercises/{s.ExerciseId}/preview/check", new
        {
            answers = new[] { new { itemIndex = 0, givenAnswer = (string?)null, wasKnown = (bool?)null, givenParts = all ? All : ThreeOfFour } },
            stage = (int)TestStage.FreeText,
        });

        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(correct, body.GetProperty("correct").GetInt32());
        var item = body.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("itemIndex").GetInt32() == 0);
        Assert.Equal(4, Fields(item).Length);
    }

    /// <summary>
    /// AK 6, bonus training (typed form after four completed runs): the card names the fields and the run grades them.
    /// Red when the bonus card lacks the fields or its grading drops the sent fields.
    /// </summary>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task Bonustraining_Wertet_Je_Feld(bool all, int correct)
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Felder-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, (Quel, "welcher"));
        TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId, cadence: GoalCadence.None);
        SeedCompletedRuns(childId, exerciseId);
        var child = await TestApi.ChildAsync(factory, childId, pin);
        var baseUrl = $"/api/v1/student/children/{childId}/extra-training";

        var startRes = await child.PostAsync($"{baseUrl}/{exerciseId}/runs", null);
        Assert.True(startRes.IsSuccessStatusCode, await startRes.Content.ReadAsStringAsync());
        var run = await startRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Typed", run.GetProperty("form").GetString());
        var card = run.GetProperty("cards").EnumerateArray().Single();
        Assert.Equal(4, card.GetProperty("answerFields").GetInt32());
        var submit = await child.PostAsJsonAsync($"{baseUrl}/runs/{run.GetProperty("runId").GetInt32()}/submit", new
        {
            answers = new[] { new { itemIndex = card.GetProperty("itemIndex").GetInt32(), givenAnswer = (string?)null,
                wasKnown = (bool?)null, givenParts = all ? All : ThreeOfFour } },
        });

        Assert.True(submit.IsSuccessStatusCode, await submit.Content.ReadAsStringAsync());
        var body = await submit.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(correct, body.GetProperty("correct").GetInt32());
        Assert.Equal(4, Fields(body.GetProperty("items").EnumerateArray().Single()).Length);
    }

    /// <summary>
    /// B-1460, practice: on a lenient position "le velo" in one of two fields counts toward the half - half, box holds;
    /// off the lenient position it is a miss, box 1. Red when the grading ignores the position's leniency per field.
    /// </summary>
    [Theory]
    [InlineData(true, true, 3)]
    [InlineData(false, false, 1)]
    public async Task Ueben_Akzent_Im_Feld_Zaehlt_Auf_Nachsichtiger_Position_Halb(bool lenient, bool partly, int box)
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText, accentLenient: lenient);
        var outcome = await ReviewAsync(s, await SessionAsync(s), 2, ["le velo", ""]);

        Assert.False(outcome.GetProperty("wasCorrect").GetBoolean());
        Assert.Equal(partly, outcome.GetProperty("partlyRight").GetBoolean());
        Assert.Equal(box, Progress(s.PositionId, 2).Box);
    }

    /// <summary>
    /// Merge review B-1203, practice: on a lenient position one form of a four-form card with a wrong accent ("quél" as
    /// the whole answer, no fields) is a plain miss - box 1, no accent slip, no half - as the same form spelled right
    /// ("quel", one of four) is. Red when the whole-answer accent slip also runs on a card with fields: it folds "quél"
    /// onto the single meaning "quel" and holds the box. The history row carries no spelling kind either: red when the
    /// classifier measures the whole answer on a card with fields (Accent, which the knowledge grade rates above the
    /// right spelling's wrong word).
    /// </summary>
    [Fact]
    public async Task Ueben_Akzentfehler_In_Einer_Form_Einer_Mehrfeld_Karte_Ist_Falsch()
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText, accentLenient: true);
        var res = await s.Child.PostAsJsonAsync($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{await SessionAsync(s)}/review",
            new { itemIndex = 0, givenAnswer = "quél", wasKnown = (bool?)null });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var outcome = await res.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(outcome.GetProperty("wasCorrect").GetBoolean());
        Assert.False(outcome.GetProperty("accentSlip").GetBoolean());
        Assert.False(outcome.GetProperty("partlyRight").GetBoolean());
        Assert.Equal(1, Progress(s.PositionId, 0).Box);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.False(db.ItemReviewEvents.Any(e => e.PlanPositionId == s.PositionId && e.AccentSlip));
        AssertNoSpellingKind(db.ItemReviewEvents.Single(e => e.PlanPositionId == s.PositionId && e.GivenAnswer == "quél").ErrorKind);
    }

    /// <summary>
    /// Merge review B-1203, test: both ways of answering store no spelling kind for "quél" on the four-form card - neither on
    /// the test row nor in the history - as the practice does. Red when a test path classifies the whole answer on a card
    /// with fields (Accent on both rows).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Test_Akzentfehler_In_Einer_Form_Einer_Mehrfeld_Karte_Traegt_Keine_Schreibart(bool bulk)
    {
        var s = await SetupAsync(startBox: 3, TestStage.FreeText);
        var baseUrl = $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await s.Child.PostAsJsonAsync(baseUrl, new { }), "attemptId");
        var answers = new Dictionary<int, string> { [0] = "quél", [1] = "x", [2] = "y" };
        if (!bulk)
        {
            for (var i = 0; i < answers.Count; i++)
            {
                var next = await s.Child.GetFromJsonAsync<JsonElement>($"{baseUrl}/{attemptId}/next");
                var index = next.GetProperty("item").GetProperty("itemIndex").GetInt32();
                var answer = await s.Child.PostAsJsonAsync($"{baseUrl}/{attemptId}/answer",
                    new { itemIndex = index, givenAnswer = answers[index] });
                Assert.True(answer.IsSuccessStatusCode, await answer.Content.ReadAsStringAsync());
            }
        }
        var submit = await s.Child.PostAsJsonAsync($"{baseUrl}/{attemptId}/submit", new
        {
            answers = bulk ? answers.Select(a => new { itemIndex = a.Key, givenAnswer = a.Value }) : null,
        });
        Assert.True(submit.IsSuccessStatusCode, await submit.Content.ReadAsStringAsync());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        AssertNoSpellingKind(db.Set<TestItemResult>().Single(r => r.TestAttemptId == attemptId && r.ItemIndex == 0).ErrorKind);
        AssertNoSpellingKind(db.ItemReviewEvents.Single(e => e.PlanPositionId == s.PositionId && e.GivenAnswer == "quél").ErrorKind);
    }

    // A miss on a card of several fields still has a kind, just not one measured against the whole entry.
    private static void AssertNoSpellingKind(AnswerErrorKind? kind)
    {
        Assert.NotNull(kind);
        Assert.NotEqual(AnswerErrorKind.Accent, kind);
        Assert.NotEqual(AnswerErrorKind.Typo, kind);
    }

    /// <summary>
    /// Review finding B4: on the choice stage the card shows no fields, so the result has no verdict per field either - the
    /// choice asks the German side, here "rennen, laufen" of two parts. Red when the grading splits the chosen option into
    /// parts (two verdicts for a card with buttons).
    /// </summary>
    [Fact]
    public async Task Auswahl_Stufe_Hat_Kein_Ergebnis_Je_Feld()
    {
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, "fr", "de",
            ("courir", "rennen, laufen"), ("manger", "essen"), ("boire", "trinken"));
        var res = await father.PostAsJsonAsync($"/api/v1/creator/exercises/{exerciseId}/preview/check", new
        {
            answers = new[] { new { itemIndex = 0, givenAnswer = "rennen, laufen", wasKnown = (bool?)null } },
            stage = (int)TestStage.MultipleChoice,
        });

        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var item = body.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("itemIndex").GetInt32() == 0);
        Assert.True(item.GetProperty("wasCorrect").GetBoolean(), body.ToString());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("fieldResults").ValueKind);
    }

    /// <summary>
    /// Review finding B1: a learn card eased to the letter boxes asks one row per form and grades the rows in any order.
    /// Red when the learn card's review still checks the joined text as one meaning (all four forms counted wrong).
    /// </summary>
    [Fact]
    public async Task Erleichterte_Lernkarte_Wertet_Je_Feld()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Lernkarten-Felder"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, "fr", "de", Words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            introduced: false);
        var child = await TestApi.ChildAsync(factory, childId, pin);
        var practice = TestApi.PracticeBase(planId, positionId);
        var sessionId = await TestApi.IdAsync(await child.PostAsJsonAsync(practice, new { mode = "Lern" }));

        var easeRes = await child.PostAsJsonAsync($"{practice}/{sessionId}/easier", new { itemIndex = 0 });
        Assert.True(easeRes.IsSuccessStatusCode, await easeRes.Content.ReadAsStringAsync());
        var eased = await easeRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)TestStage.LetterBoxes, eased.GetProperty("stage").GetInt32());
        Assert.Equal(4, eased.GetProperty("answerFields").GetInt32());

        var res = await child.PostAsJsonAsync($"{practice}/{sessionId}/review",
            new { itemIndex = 0, givenAnswer = (string?)null, wasKnown = (bool?)null, givenParts = All });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        Assert.True((await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("wasCorrect").GetBoolean());
    }

    private static bool[] Fields(JsonElement outcome) =>
        [.. outcome.GetProperty("fieldResults").EnumerateArray().Select(f => f.GetBoolean())];

    private async Task<Setup> SetupAsync(int startBox, TestStage stage, bool accentLenient = false)
    {
        // Noon UTC of the real day, so no day boundary sits inside a case.
        var start = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(12), TimeSpan.Zero);
        factory.Clock.FreezeAt(start);
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, "fr", "de", Words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)stage);
        var today = DateOnly.FromDateTime(start.UtcDateTime);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = today.AddDays(-30);
            plan.EndDate = today.AddDays(30);
            // The half here must come from the parts, not from B-624's accent leniency - unless a case asks for it.
            db.PlanPositions.Single(p => p.Id == positionId).AccentLenient = accentLenient;
            // Introduced a month ago: past the ladder deadline, so every card is asked typed whatever its box (B-476).
            foreach (var prog in db.PositionItemProgress.Where(p => p.PlanPositionId == positionId))
            {
                prog.Box = startBox;
                prog.DueOn = today;
                prog.IntroducedAt = today.AddDays(-30);
                prog.NewBonusPaidAt = start.UtcDateTime.AddDays(-30);
            }
            db.SaveChanges();
        }
        return new Setup(await TestApi.ChildAsync(factory), father, planId, positionId, exerciseId, start);
    }

    private Task<int> SessionAsync(Setup s) => TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId);

    private static async Task<JsonElement> ReviewAsync(Setup s, int sessionId, int itemIndex, string[] fields)
    {
        var res = await s.Child.PostAsJsonAsync($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{sessionId}/review",
            new { itemIndex, givenAnswer = (string?)null, wasKnown = (bool?)null, givenParts = fields });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private int Coins()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.ChildPointsEntries.Where(e => e.ChildId == 1).Sum(e => e.Amount);
    }

    private PositionItemProgress Progress(int positionId, int itemIndex)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.PositionItemProgress.Single(p => p.PlanPositionId == positionId && p.ItemIndex == itemIndex);
    }

    // Four runs completed yesterday make the next run the typed form (two self-assessed, two choices) - as in
    // PlatzhalterPfadTests.
    private void SeedCompletedRuns(int childId, int exerciseId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var yesterday = factory.Clock.GetUtcNow().UtcDateTime.AddDays(-1);
        for (var i = 0; i < 4; i++)
        {
            db.ExtraTrainingRuns.Add(new ExtraTrainingRun
            {
                ChildId = childId,
                ExerciseId = exerciseId,
                Day = DateOnly.FromDateTime(yesterday),
                Pass = i + 1,
                Form = i < 2 ? ExtraForm.SelfAssess : ExtraForm.Choice,
                Stage = i < 2 ? (int)TestStage.SelfAssess : (int)TestStage.MultipleChoice,
                StartedAt = yesterday,
                CompletedAt = yesterday,
                ItemCount = 1,
            });
        }
        db.SaveChanges();
    }
}
