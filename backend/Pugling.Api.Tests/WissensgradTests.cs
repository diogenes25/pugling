using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1158: the knowledge grade next to the mastery. Practice names how an answer moved it, the read paths carry it, a pause
/// lowers it, and the Leitner mastery stays what it was (goals, missions and reports hang on it). The weights themselves are
/// unit-tested in <see cref="WissensgradRechnerTests"/>. Own fixture, because the cases freeze the shared test clock.
/// </summary>
public class WissensgradTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Setup(HttpClient Child, HttpClient Father, int PlanId, int PositionId, int ExerciseId,
        (string Front, string Back)[] Words);

    // Words of their own per case: the fixture's database is shared, and the grade belongs to the store word of the child.
    private static (string Front, string Back)[] UniqueWords() =>
    [
        (TestApi.UniqueName("mot"), "Wort"),
        (TestApi.UniqueName("bois"), "Holz"),
        (TestApi.UniqueName("eleve"), "Schüler"),
    ];

    private async Task<Setup> SetupAsync()
    {
        var words = UniqueWords();
        // Noon UTC of the real day, so no day boundary sits inside a case.
        var start = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(12), TimeSpan.Zero);
        factory.Clock.FreezeAt(start);
        var father = await TestApi.AdultAsync(factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText);
        var today = DateOnly.FromDateTime(start.UtcDateTime);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = today.AddDays(-30);
            plan.EndDate = today.AddDays(30);
            // Introduced a month ago: past the ladder deadline, so every card is asked typed whatever its box (B-476).
            foreach (var prog in db.PositionItemProgress.Where(p => p.PlanPositionId == positionId))
            {
                prog.Box = 1;
                prog.DueOn = today;
                prog.IntroducedAt = today.AddDays(-30);
                prog.NewBonusPaidAt = start.UtcDateTime.AddDays(-30);
            }
            db.SaveChanges();
        }
        return new Setup(await TestApi.ChildAsync(factory), father, planId, positionId, exerciseId, words);
    }

    private static async Task<JsonElement> ReviewAsync(Setup s, int sessionId, int itemIndex, string answer)
    {
        var res = await TestApi.PositionReviewAsync(s.Child, s.PlanId, s.PositionId, sessionId, itemIndex, givenAnswer: answer);
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<JsonElement> WordsAsync(Setup s) =>
        s.Father.GetFromJsonAsync<JsonElement>("/api/v1/student/children/1/vocabulary-progress/by-word");

    private static JsonElement Word(JsonElement words, string word) =>
        words.EnumerateArray().Single(w => w.GetProperty("word").GetString() == word);

    /// <summary>
    /// AK 1 and 5: a typed hit on a new word takes its knowledge grade from 0 to 100 and says so in the answer, while the mastery
    /// of the same item is just one box up (25 %). Red when the answer carries no jump, when the grade is the box in disguise
    /// (25), or when the new value replaced the old (mastery 100).
    /// </summary>
    [Fact]
    public async Task Ueben_nennt_den_Sprung_und_laesst_die_Beherrschung_in_Ruhe()
    {
        var s = await SetupAsync();
        var session = await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId);

        var outcome = await ReviewAsync(s, session, 0, s.Words[0].Front);

        var jump = outcome.GetProperty("knowledge");
        Assert.Equal(0, jump.GetProperty("from").GetInt32());
        Assert.Equal(100, jump.GetProperty("to").GetInt32());
        int itemId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            itemId = db.ExerciseItems.Where(i => i.ExerciseId == s.ExerciseId).OrderBy(i => i.OrderIndex).First().Id;
        }
        var item = await s.Father.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/1/vocabulary-progress/{itemId}");
        Assert.Equal(25, item.GetProperty("masteryPercent").GetInt32());
        Assert.Equal(100, item.GetProperty("knowledgePercent").GetInt32());
    }

    /// <summary>
    /// AK 5: the word rollup the child's list reads carries the grade. Red when it is missing (0 for a typed word) or averaged
    /// into the mastery.
    /// </summary>
    [Fact]
    public async Task Das_Wort_Rollup_traegt_den_Wissensgrad()
    {
        var s = await SetupAsync();
        await ReviewAsync(s, await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId), 0, s.Words[0].Front);

        var words = await WordsAsync(s);

        Assert.Equal(100, Word(words, s.Words[0].Front).GetProperty("knowledgePercent").GetInt32());
        Assert.Equal(25, Word(words, s.Words[0].Front).GetProperty("avgMasteryPercent").GetInt32());
    }

    /// <summary>
    /// AK 4: a long pause lowers the grade, never the mastery. Box 2 is due after one day; sixty days later the grade is at its
    /// cap of half. Red when the read ignores the pause (100) or the decay reaches the mastery (not 25).
    /// </summary>
    [Fact]
    public async Task Eine_lange_Pause_senkt_den_Wissensgrad_aber_nicht_die_Beherrschung()
    {
        var s = await SetupAsync();
        await ReviewAsync(s, await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId), 0, s.Words[0].Front);

        factory.Clock.Advance(TimeSpan.FromDays(60));
        var word = Word(await WordsAsync(s), s.Words[0].Front);

        Assert.Equal(50, word.GetProperty("knowledgePercent").GetInt32());
        Assert.Equal(25, word.GetProperty("avgMasteryPercent").GetInt32());
    }

    /// <summary>
    /// A right answer after the pause brings the grade back at once (decision 3): the answer's jump runs from the lowered value
    /// to the full one. Red when the grade before the answer ignores the pause (100 → 100) or the repetition does not restore it.
    /// </summary>
    [Fact]
    public async Task Ein_richtiges_Wiederholen_holt_den_Wert_zurueck()
    {
        var s = await SetupAsync();
        await ReviewAsync(s, await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId), 0, s.Words[0].Front);
        factory.Clock.Advance(TimeSpan.FromDays(60));
        using (var scope = factory.Services.CreateScope())
        {
            // The card comes due again in its position after the pause.
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var today = DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);
            foreach (var prog in db.PositionItemProgress.Where(p => p.PlanPositionId == s.PositionId)) prog.DueOn = today;
            db.StudyPlans.Single(p => p.Id == s.PlanId).EndDate = today.AddDays(30);
            db.SaveChanges();
        }

        var outcome = await ReviewAsync(s, await TestApi.StartPositionSessionAsync(s.Child, s.PlanId, s.PositionId), 0, s.Words[0].Front);

        var jump = outcome.GetProperty("knowledge");
        Assert.Equal(50, jump.GetProperty("from").GetInt32());
        Assert.Equal(100, jump.GetProperty("to").GetInt32());
    }

    /// <summary>
    /// AK 6: the test shows the jump on its result and never per question. Red when the result carries none, or when a
    /// question's acknowledgement starts to carry one (the test must not reveal a verdict while it runs).
    /// </summary>
    [Fact]
    public async Task Der_Test_zeigt_den_Sprung_auf_der_Ergebnis_Seite()
    {
        var s = await SetupAsync();
        var baseUrl = $"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await s.Child.PostAsJsonAsync(baseUrl, new { }), "attemptId");

        var submit = await s.Child.PostAsJsonAsync($"{baseUrl}/{attemptId}/submit", new
        {
            answers = new[]
            {
                new { itemIndex = 0, givenAnswer = s.Words[0].Front },
                new { itemIndex = 1, givenAnswer = "falsch" },
                new { itemIndex = 2, givenAnswer = s.Words[2].Front },
            },
        });

        submit.EnsureSuccessStatusCode();
        var items = (await submit.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray()
            .ToDictionary(i => i.GetProperty("itemIndex").GetInt32());
        Assert.Equal(100, items[0].GetProperty("knowledge").GetProperty("to").GetInt32());
        // A first miss on a word never known leaves nothing to take half of.
        Assert.Equal(0, items[1].GetProperty("knowledge").GetProperty("to").GetInt32());
        Assert.Equal(100, items[2].GetProperty("knowledge").GetProperty("to").GetInt32());
    }
}

/// <summary>
/// B-1158 on the two paths that need their own setup: the tower game (a pick, so at most 40) and the mixed review (the jump per
/// card on the result). Own fixture, because the mixed review's cases move the shared test clock's day.
/// </summary>
public class WissensgradSpieleTests(PuglingWebAppFactory factory) : MischrundeTestBase(factory), IClassFixture<PuglingWebAppFactory>
{
    /// <summary>
    /// AK 2 and 3: a right assignment in the tower game moves the word's grade to 40 and not further: a pick, however often.
    /// Red when the game is weighted as typed (100) or the result carries no jump.
    /// </summary>
    [Fact]
    public async Task Turmspiel_nennt_den_Sprung_und_hebt_nur_bis_vierzig()
    {
        // A run needs six words (TowerGameService.TokenGroup), more than the mixed review's base has.
        (string Front, string Back)[] towerWords =
            [("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"), ("water", "Wasser"), ("bread", "Brot")];
        var father = await TestApi.AdultAsync(Factory);
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, towerWords);
        var (_, positionId) = TestApi.SeedLeitnerPosition(Factory, exerciseId, stage: 1);
        var child = await TestApi.ChildAsync(Factory);
        var baseUrl = "/api/v1/student/children/1/tower-game";
        var run = (await (await child.PostAsJsonAsync($"{baseUrl}/runs", new StartTowerRunDto(positionId)))
            .Content.ReadFromJsonAsync<TowerRunResponse>())!;

        var result = await (await child.PostAsJsonAsync($"{baseUrl}/assign", new AssignTowerTokenDto(run.RunId,
                run.Tokens.Single(t => t.Word == "dog").TokenId, run.Towers.Single(t => t.Prompt == "Hund").TowerId)))
            .Content.ReadFromJsonAsync<TowerAssignResult>();

        Assert.True(result!.Correct);
        Assert.Equal(new KnowledgeJump(0, 40), result.Knowledge);
    }

    /// <summary>
    /// AK 6: the mixed review names the jump per card on its result. Red when the outcome of a graded card carries none.
    /// </summary>
    [Fact]
    public async Task Mischrunde_nennt_den_Sprung_je_Karte()
    {
        var k = await KidAsync();
        var (_, positionId) = await PositionAsync(k);
        SetDue(positionId, 0, Today);
        var run = await StartAsync(k);
        var card = run.GetProperty("cards").EnumerateArray().Single(c => c.GetProperty("positionId").GetInt32() == positionId);
        var prompt = card.GetProperty("card").GetProperty("prompt").GetString();
        var word = Words.Single(w => w.Front == prompt || w.Back == prompt);

        var res = await k.Child.PostAsJsonAsync($"{Base(k)}/runs/{run.GetProperty("runId").GetInt32()}/submit", new
        {
            answers = new[]
            {
                new
                {
                    cardId = card.GetProperty("cardId").GetInt32(),
                    givenAnswer = word.Front == prompt ? word.Back : word.Front,
                    wasKnown = true,
                },
            },
        });

        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        var outcome = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray().Single();
        Assert.Equal(0, outcome.GetProperty("knowledge").GetProperty("from").GetInt32());
        Assert.Equal(100, outcome.GetProperty("knowledge").GetProperty("to").GetInt32());
    }
}
