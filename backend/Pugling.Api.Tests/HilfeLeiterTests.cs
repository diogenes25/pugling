using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1561, stage 3: rule tasks and translations can be made easier in a learn round - word starts in letter boxes, then
/// the answer's pieces to sort. The help is derived from the solution, pays nothing and is never a position's stage.
/// </summary>
public class HilfeLeiterTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string Sentence = "Je suis très fatigué.";

    private sealed record Round(HttpClient Father, HttpClient Child, int PlanId, int PositionId, int SessionId)
    {
        public string Base => $"{TestApi.PracticeBase(PlanId, PositionId)}/{SessionId}";
    }

    // One exercise with a single atom, so the round's first card is the one the case is about.
    private async Task<Round> RoundAsync(bool translation)
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Hilfe-Leiter-Fach") }));
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var units = $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}";
        var exerciseId = await TestApi.IdAsync(translation
            ? await father.PostAsJsonAsync($"{units}/translation", new
            {
                title = TestApi.UniqueName("Hilfe-Leiter"),
                orderIndex = 1,
                rewardPoints = 5,
                config = new { sourceLang = "de", targetLang = "fr", items = new[] { new { source = "Ich bin sehr müde.", target = Sentence } } },
            })
            : await father.PostAsJsonAsync($"{units}/grammar", new
            {
                title = TestApi.UniqueName("Hilfe-Leiter"),
                orderIndex = 1,
                rewardPoints = 5,
                config = new
                {
                    instruction = "Setze ein.",
                    tasks = new[] { new { prompt = "Je vais ___ (à + le) cinéma.", answer = "au", ruleHint = "à + le wird zu au" } },
                },
            }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, useLeitner: true);
        var child = await TestApi.ChildAsync(factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        return new Round(father, child, planId, positionId, sessionId);
    }

    private static async Task<JsonElement> CurrentCardAsync(Round r) =>
        (await r.Child.GetFromJsonAsync<JsonElement>($"{r.Base}/next")).GetProperty("card");

    private static async Task<JsonElement> EasierAsync(Round r)
    {
        var res = await r.Child.PostAsJsonAsync($"{r.Base}/easier", new { itemIndex = 0 });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Strings(JsonElement card, string property) =>
        [.. card.GetProperty(property).EnumerateArray().Select(e => e.GetString()!)];

    /// <summary>
    /// A rule task goes free text, word start, scrambled letters, and then no further. Red if the ease call stays with
    /// cloze and learn cards (409 at the first press), or if the word-start mask hides the first letter.
    /// </summary>
    [Fact]
    public async Task Regelaufgabe_Wird_Leichter_Wortanfang_Dann_Buchstaben_Sortieren()
    {
        var r = await RoundAsync(translation: false);
        JsonAssert.True(await CurrentCardAsync(r), "canEase");

        var starts = await EasierAsync(r);
        Assert.Equal((int)HelpStage.WordStarts, starts.GetProperty("stage").GetInt32());
        Assert.Equal("a_", starts.GetProperty("answerPattern").GetString());
        Assert.Equal(2, starts.GetProperty("answerLength").GetInt32());
        JsonAssert.True(starts, "canEase");

        var sorted = await EasierAsync(r);
        Assert.Equal((int)HelpStage.Sort, sorted.GetProperty("stage").GetInt32());
        Assert.Equal(["a", "u"], Strings(sorted, "letterTiles").Order());
        Assert.Equal(JsonValueKind.Null, sorted.GetProperty("wordTiles").ValueKind);
        JsonAssert.False(sorted, "canEase");

        var refused = await r.Child.PostAsJsonAsync($"{r.Base}/easier", new { itemIndex = 0 });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
    }

    /// <summary>
    /// A sentence shows its word starts, then its words to sort - all of them, not in the answer's order, and without
    /// letter tiles. Red if a sentence is scrambled letter by letter, or if the tiles arrive in order.
    /// </summary>
    [Fact]
    public async Task Satz_Zeigt_Wortanfaenge_Und_Dann_Seine_Woerter_Zum_Sortieren()
    {
        var r = await RoundAsync(translation: true);

        var starts = await EasierAsync(r);
        Assert.Equal("J_ s___ t___ f______.", starts.GetProperty("answerPattern").GetString());

        var sorted = await EasierAsync(r);
        var tiles = Strings(sorted, "wordTiles");
        string[] words = ["Je", "suis", "très", "fatigué."];
        Assert.Equal(words.Order(), tiles.Order());
        Assert.NotEqual(words, tiles);
        Assert.Equal(JsonValueKind.Null, sorted.GetProperty("letterTiles").ValueKind);
        Assert.Equal(JsonValueKind.Null, sorted.GetProperty("answerLength").ValueKind);
        JsonAssert.False(sorted, "canEase");
    }

    /// <summary>
    /// Anti-farming: the sorted sentence is right and pays half (B-1561, decision of 2026-12-16): more than nothing, at most
    /// half of what the same sentence pays typed without help. Red if an eased hit is paid in full or not at all.
    /// </summary>
    [Fact]
    public async Task Sortierter_Satz_Ist_Richtig_Und_Zahlt_Die_Haelfte()
    {
        var r = await RoundAsync(translation: true);
        await EasierAsync(r);
        await EasierAsync(r);

        var res = await r.Child.PostAsJsonAsync($"{r.Base}/review", new { itemIndex = 0, givenAnswer = "Je suis très fatigué." });
        var outcome = await res.Content.ReadFromJsonAsync<JsonElement>();

        JsonAssert.True(outcome, "wasCorrect");

        var control = await RoundAsync(translation: true);
        var plain = await control.Child.PostAsJsonAsync($"{control.Base}/review",
            new { itemIndex = 0, givenAnswer = "Je suis très fatigué." });
        var full = (await plain.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("awarded").GetInt32();
        Assert.True(full > 0);
        Assert.InRange(outcome.GetProperty("awarded").GetInt32(), 1, full / 2);
    }

    /// <summary>
    /// Control for the case above: the same sentence typed without help pays. Red if the help ladder itself stops the
    /// type from paying - then the zero above would prove nothing.
    /// </summary>
    [Fact]
    public async Task Derselbe_Satz_Ohne_Hilfe_Zahlt()
    {
        var r = await RoundAsync(translation: true);

        var res = await r.Child.PostAsJsonAsync($"{r.Base}/review", new { itemIndex = 0, givenAnswer = "Je suis très fatigué." });
        var outcome = await res.Content.ReadFromJsonAsync<JsonElement>();

        JsonAssert.True(outcome, "wasCorrect");
        Assert.True(outcome.GetProperty("awarded").GetInt32() > 0);
    }

    /// <summary>
    /// A help form cannot be set as a position's stage: there it would pay in full. Red if the stage of a type without a
    /// stage selection is still accepted unseen.
    /// </summary>
    [Fact]
    public async Task Hilfe_Form_Ist_Keine_Stufe_Einer_Position()
    {
        var r = await RoundAsync(translation: true);

        var res = await r.Father.PatchAsJsonAsync($"/api/v1/supervisor/study-plans/{r.PlanId}/positions/{r.PositionId}",
            new { stage = (int)HelpStage.Sort });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("validation_error", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    /// <summary>
    /// The mask keeps the first letter of each word of two letters or more and every separator; a word of one letter keeps
    /// its box. Red if a one-letter word is given away, or an apostrophe is counted as a letter.
    /// </summary>
    [Theory]
    [InlineData("au", "a_")]
    [InlineData("à", "_")]
    [InlineData("l'école", "_'é____")]
    [InlineData("Il y a un chat.", "I_ _ _ u_ c___.")]
    public void Wortanfang_Maske(string answer, string mask) =>
        Assert.Equal(mask, StageMechanics.WordStartPattern(answer));

    /// <summary>
    /// An answer that can be sorted neither by words nor by letters ends at the word starts: the sort rung would show
    /// the same boxes again. Red if the ladder offers a rung that changes nothing.
    /// </summary>
    [Fact]
    public void Nicht_Sortierbare_Antwort_Endet_Bei_Den_Wortanfaengen()
    {
        var type = new GrammarExerciseType();
        var config = JsonSerializer.Serialize(new { tasks = new[] { new { prompt = "die Schule", answer = "l'école" } } },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var items = type.ItemsOf(config);

        Assert.Equal((int)HelpStage.WordStarts,
            PositionPlayService.EasierStage(type, config, items, items[0], (int)TestStage.FreeText));
        Assert.Null(PositionPlayService.EasierStage(type, config, items, items[0], (int)HelpStage.WordStarts));
    }

    /// <summary>The shuffled words never come in the answer's own order. Red without the rotation for an unlucky seed.</summary>
    [Fact]
    public void Woerter_Kommen_Nie_In_Der_Reihenfolge_Der_Loesung()
    {
        string[] words = ["Je", "suis", "très", "fatigué."];
        Assert.All(Enumerable.Range(0, 200), seed => Assert.NotEqual(words, StageMechanics.ScrambleWords(words, seed)));
    }
}
