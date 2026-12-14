using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1551: an arithmetic problem with a worked solution ("Rechenweg") is introduced with it in a learn round, shows it again
/// after a wrong answer, and never in the test. A problem without one is asked straight away, as before.
/// </summary>
public class RechenwegTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Steps = "Erst die Potenz: $3^2 = 9$\nDann mal 2: $2 \\cdot 9 = 18$";
    // A marker that occurs only in the worked solution - not in the prompt or the result - so a raw response can be searched.
    private const string StepsMarker = "Erst die Potenz";

    private sealed record Setup(HttpClient Father, HttpClient Child, int SeriesId, int UnitId, int ExerciseId, int PlanId,
        int PositionId);

    // Item 0 has a worked solution, item 1 none, item 2 a blank one (decision 5: counts as none).
    private async Task<Setup> SetupAsync(bool introduced = false, bool useLeitner = true)
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Rechenweg") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Kapitel III");
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(ArithmeticBase(seriesId, unitId), new
        {
            // Unique: the points ledger is matched by "[plan · exercise]", and every test of the class shares the database.
            title = TestApi.UniqueName("Potenzen"),
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                problems = new object[]
                {
                    new { prompt = "2 · 3²", answer = 18m, tolerance = 0m, steps = Steps },
                    new { prompt = "7 × 6", answer = 42m, tolerance = 0m },
                    new { prompt = "5 + 5", answer = 10m, tolerance = 0m, steps = "   " },
                },
            },
        }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText,
            useLeitner: useLeitner, introduced: introduced);
        return new Setup(father, await TestApi.ChildAsync(factory), seriesId, unitId, exerciseId, planId, positionId);
    }

    private static string ArithmeticBase(int seriesId, int unitId) =>
        $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic";

    private static async Task<int> StartAsync(Setup s, string mode = "Lern") =>
        (await (await s.Child.PostAsJsonAsync(TestApi.PracticeBase(s.PlanId, s.PositionId), new { mode }))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

    private static async Task<JsonElement> CardAsync(Setup s, int sessionId, int itemIndex) =>
        (await s.Child.GetFromJsonAsync<List<JsonElement>>($"{TestApi.PracticeBase(s.PlanId, s.PositionId)}/{sessionId}/cards"))!
            .Single(c => c.GetProperty("itemIndex").GetInt32() == itemIndex);

    private static async Task<JsonElement> ReviewAsync(Setup s, int sessionId, int itemIndex, string? givenAnswer)
    {
        var res = await TestApi.PositionReviewAsync(s.Child, s.PlanId, s.PositionId, sessionId, itemIndex, givenAnswer);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private int PointsOf(int positionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var title = db.PlanPositions.Where(p => p.Id == positionId).Select(p => p.StudyPlan!.Title + " · " + p.Exercise!.Title).Single();
        var prefix = "[" + title + "]";
        return db.ChildPointsEntries.Where(e => e.Reason.StartsWith(prefix)).Sum(e => e.Amount);
    }

    private PositionItemProgress Progress(int positionId, int itemIndex)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.PositionItemProgress.AsNoTracking().Single(p => p.PlanPositionId == positionId && p.ItemIndex == itemIndex);
    }

    /// <summary>
    /// AK 2: the creator stores a worked solution per problem and changes it; a problem without one stays valid, and a
    /// misspelt field name is still refused. Red if the contract drops <c>steps</c> (the read-back would be null).
    /// </summary>
    [Fact]
    public async Task Creator_Hinterlegt_Und_Aendert_Den_Rechenweg()
    {
        var s = await SetupAsync();
        var url = $"{ArithmeticBase(s.SeriesId, s.UnitId)}/{s.ExerciseId}";
        var problems = (await s.Father.GetFromJsonAsync<JsonElement>(url)).GetProperty("config").GetProperty("problems");
        Assert.Equal(Steps, problems[0].GetProperty("steps").GetString());
        Assert.Equal(JsonValueKind.Null, problems[1].GetProperty("steps").ValueKind);

        var put = await s.Father.PutAsJsonAsync(url, new
        {
            title = "Potenzen",
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                problems = new object[]
                {
                    new { prompt = "2 · 3²", answer = 18m, tolerance = 0m, steps = "Neu: 9 · 2 = 18" },
                    new { prompt = "7 × 6", answer = 42m, tolerance = 0m },
                    new { prompt = "5 + 5", answer = 10m, tolerance = 0m },
                },
            },
        });
        put.EnsureSuccessStatusCode();
        var changed = (await s.Father.GetFromJsonAsync<JsonElement>(url)).GetProperty("config").GetProperty("problems");
        Assert.Equal("Neu: 9 · 2 = 18", changed[0].GetProperty("steps").GetString());

        var typo = await s.Father.PutAsJsonAsync(url, new
        {
            title = "Potenzen",
            orderIndex = 1,
            rewardPoints = 10,
            config = new { problems = new object[] { new { prompt = "2 · 3²", answer = 18m, tolerance = 0m, step = "x" } } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, typo.StatusCode);
        Assert.Equal("unknown_field", (await typo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    /// <summary>
    /// AK 3 and 5: on first contact the problem with a worked solution is an introduction card - a display card with prompt,
    /// worked solution and result - and the two without one (none, blank) are asked straight away, as before. Red if the
    /// introduction rule stays type-wide (all three introduced or none), if the card withholds the worked solution, or if
    /// the blank one is not trimmed to none.
    /// </summary>
    [Fact]
    public async Task Erster_Kontakt_Zeigt_Nur_Die_Aufgabe_Mit_Rechenweg_Als_Einfuehrung()
    {
        var s = await SetupAsync();
        var sessionId = await StartAsync(s);

        var withSteps = await CardAsync(s, sessionId, 0);
        JsonAssert.True(withSteps, "introduction");
        JsonAssert.True(withSteps, "displayOnly");
        Assert.Equal((int)ArithmeticStage.Steps, withSteps.GetProperty("stage").GetInt32());
        Assert.Equal(Steps, withSteps.GetProperty("steps").GetString());
        Assert.Equal("18", withSteps.GetProperty("reveal").GetString());

        foreach (var index in new[] { 1, 2 })
        {
            var asked = await CardAsync(s, sessionId, index);
            JsonAssert.False(asked, "introduction");
            JsonAssert.False(asked, "displayOnly");
            JsonAssert.Null(asked, "steps");
            JsonAssert.Null(asked, "reveal");
        }
    }

    /// <summary>
    /// AK 3: the introduction card costs and pays nothing and counts as the first contact; the next round asks the problem
    /// typed, without the worked solution. Red if the display card scored (points), if it did not introduce (the next round
    /// would show it again), or if the asked card still carried the worked solution.
    /// </summary>
    [Fact]
    public async Task Einfuehrung_Kostet_Nichts_Und_Die_Naechste_Runde_Fragt_Getippt()
    {
        var s = await SetupAsync();
        var first = await StartAsync(s);
        var outcome = await ReviewAsync(s, first, 0, givenAnswer: null);
        Assert.Equal(0, outcome.GetProperty("awarded").GetInt32());
        JsonAssert.Null(outcome, "steps");
        Assert.Equal(0, PointsOf(s.PositionId));
        Assert.NotNull(Progress(s.PositionId, 0).IntroducedAt);
        Assert.Equal(0, Progress(s.PositionId, 0).ReviewCount);

        var second = await StartAsync(s);
        var asked = await CardAsync(s, second, 0);
        JsonAssert.False(asked, "introduction");
        JsonAssert.False(asked, "displayOnly");
        JsonAssert.Null(asked, "steps");
        JsonAssert.Null(asked, "reveal");
    }

    /// <summary>
    /// B-1560 (decision b): the task whose worked solution introduced it today, typed right in the next round, climbs the box
    /// but pays nothing - the child has just read the result. A task without a worked solution in the same round pays as
    /// ever. Red when the same-day answer pays (points on the introduced task) or leaves the box where it was.
    /// </summary>
    [Fact]
    public async Task Getippte_Antwort_Am_Einfuehrungstag_Steigt_In_Die_Box_Und_Zahlt_Nichts()
    {
        var s = await SetupAsync();
        await ReviewAsync(s, await StartAsync(s), 0, givenAnswer: null);
        var boxAfterIntro = Progress(s.PositionId, 0).Box;
        Assert.Equal(0, PointsOf(s.PositionId));

        var second = await StartAsync(s);
        var typed = await ReviewAsync(s, second, 0, "18");

        JsonAssert.True(typed, "wasCorrect");
        Assert.Equal(0, typed.GetProperty("awarded").GetInt32());
        Assert.Equal(0, PointsOf(s.PositionId));
        Assert.True(Progress(s.PositionId, 0).Box > boxAfterIntro);
        Assert.Equal(0, Progress(s.PositionId, 0).ReviewCount);

        var plain = await ReviewAsync(s, second, 1, "42");
        JsonAssert.True(plain, "wasCorrect");
        Assert.True(plain.GetProperty("awarded").GetInt32() > 0);
    }

    /// <summary>
    /// B-1560, wrong answer: typed wrong on the introduction day the box falls, nothing is paid, the review count stays 0 so the
    /// next day counts as a first graded round again. Red when the miss is booked as a graded review.
    /// </summary>
    [Fact]
    public async Task Falsche_Antwort_Am_Einfuehrungstag_Zahlt_Nichts_Und_Zaehlt_Keine_Wertung()
    {
        var s = await SetupAsync();
        await ReviewAsync(s, await StartAsync(s), 0, givenAnswer: null);

        var wrong = await ReviewAsync(s, await StartAsync(s), 0, "12");

        JsonAssert.False(wrong, "wasCorrect");
        Assert.Equal(0, PointsOf(s.PositionId));
        Assert.Equal(0, Progress(s.PositionId, 0).ReviewCount);
        Assert.Null(Progress(s.PositionId, 0).NewBonusPaidAt);
    }

    /// <summary>
    /// AK 4: after a wrong typed answer the review carries the worked solution next to the result; a right answer and a
    /// problem without one carry none. Red if the review drops it, hands it out on a hit, or reads it from another atom.
    /// </summary>
    [Fact]
    public async Task Falsche_Antwort_Zeigt_Den_Rechenweg_Richtige_Nicht()
    {
        var s = await SetupAsync(introduced: true);
        var session = await StartAsync(s);

        var wrong = await ReviewAsync(s, session, 0, "12");
        JsonAssert.False(wrong, "wasCorrect");
        Assert.Equal("18", wrong.GetProperty("expected").GetString());
        Assert.Equal(Steps, wrong.GetProperty("steps").GetString());

        var wrongWithout = await ReviewAsync(s, session, 1, "41");
        JsonAssert.False(wrongWithout, "wasCorrect");
        JsonAssert.Null(wrongWithout, "steps");

        var other = await SetupAsync(introduced: true);
        var right = await ReviewAsync(other, await StartAsync(other), 0, "18");
        JsonAssert.True(right, "wasCorrect");
        JsonAssert.Null(right, "steps");
    }

    /// <summary>
    /// AK 6: the test shows no worked solution - not with its questions, not after an answer, not in the result. Searched in
    /// the raw responses, so a field added under any name would turn it red.
    /// </summary>
    [Fact]
    public async Task Abschlusstest_Zeigt_Keinen_Rechenweg()
    {
        var s = await SetupAsync(introduced: true);
        var baseUrl = $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests";
        var start = await s.Child.PostAsJsonAsync(baseUrl, new { });
        var startText = await start.Content.ReadAsStringAsync();
        start.EnsureSuccessStatusCode();
        Assert.DoesNotContain(StepsMarker, startText);
        var attemptId = JsonDocument.Parse(startText).RootElement.GetProperty("attemptId").GetInt32();

        var answer = await s.Child.PostAsJsonAsync($"{baseUrl}/{attemptId}/answer", new { itemIndex = 0, givenAnswer = "12" });
        answer.EnsureSuccessStatusCode();
        Assert.DoesNotContain(StepsMarker, await answer.Content.ReadAsStringAsync());

        var submit = await s.Child.PostAsJsonAsync($"{baseUrl}/{attemptId}/submit", new
        {
            answers = new[] { new { itemIndex = 0, givenAnswer = "12" } },
        });
        submit.EnsureSuccessStatusCode();
        Assert.DoesNotContain(StepsMarker, await submit.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// B-433 per card: the problem was served as an introduction, but a second round introduced it meanwhile; the empty
    /// answer that the first round's "next" sends is no verdict. Red if the rule asked the type (arithmetic has no
    /// type-wide introduction) - the empty answer would then be graded wrong and count as a review.
    /// </summary>
    [Fact]
    public async Task Einfuehrung_Aus_Zweitem_Tab_Wertet_Das_Leere_Weiter_Nicht()
    {
        var s = await SetupAsync();
        var tabA = await StartAsync(s);
        JsonAssert.True(await CardAsync(s, tabA, 0), "introduction");
        var tabB = await StartAsync(s);
        await ReviewAsync(s, tabB, 0, givenAnswer: null);

        var late = await ReviewAsync(s, tabA, 0, givenAnswer: null);
        JsonAssert.False(late, "wasCorrect");
        Assert.Equal(0, Progress(s.PositionId, 0).ReviewCount);
    }

    /// <summary>
    /// The introduction card is no day stage: neither the position nor the exercise default may set it, or every problem
    /// would show its result and never be asked. Red if <c>StageValidation</c> lets a display stage through for a type
    /// without a stage selection (it did before B-1551: there the value had no effect).
    /// </summary>
    [Fact]
    public async Task Einfuehrungsstufe_Ist_Nicht_Setzbar()
    {
        var s = await SetupAsync();
        var planId = await TestApi.CreateEmptyPlanAsync(s.Father);
        var position = await s.Father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions",
            new { exerciseId = s.ExerciseId, stage = (int)ArithmeticStage.Steps });
        Assert.Equal(HttpStatusCode.BadRequest, position.StatusCode);
        Assert.Contains("introduction card", await position.Content.ReadAsStringAsync());

        var exercise = await s.Father.PostAsJsonAsync(ArithmeticBase(s.SeriesId, s.UnitId), new
        {
            title = "Mit Stufe",
            orderIndex = 2,
            rewardPoints = 10,
            defaultStage = (int)ArithmeticStage.Steps,
            config = new { problems = new object[] { new { prompt = "1 + 1", answer = 2m, tolerance = 0m } } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, exercise.StatusCode);

        // The ordinary typed stage stays settable: the check rejects the display stage only.
        var typed = await s.Father.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions",
            new { exerciseId = s.ExerciseId, stage = (int)TestStage.FreeText });
        Assert.Equal(HttpStatusCode.Created, typed.StatusCode);
    }

    /// <summary>
    /// Risk 2 of the story: the per-card introduction must not turn arithmetic into a type that "brings new words". The daily
    /// dose ignores a task's new words for it (it would hold back every unplayed problem), and the planner reads the same
    /// type-wide value (<c>DailyPlanner</c>: <c>IntroductionStage(type) is null ? 0</c>). Red if the arithmetic type gets a
    /// type-wide introduction stage.
    /// </summary>
    [Fact]
    public async Task Dosis_Und_Planer_Sehen_Rechenaufgaben_Weiter_Ohne_Neue_Woerter()
    {
        var s = await SetupAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var types = scope.ServiceProvider.GetRequiredService<ExerciseTypeRegistry>();
        var pos = db.PlanPositions.Include(p => p.Exercise).Include(p => p.StudyPlan).Single(p => p.Id == s.PositionId);
        var day = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.Null(PositionPlayService.DoseInForce(pos, types, day, taskNewWords: 2));
        Assert.Null(PositionPlayService.IntroductionStage(types.ByKey(ExerciseTypeKeys.Arithmetic)!));
    }
}
