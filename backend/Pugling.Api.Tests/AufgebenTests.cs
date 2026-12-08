using System.Net.Http.Json;
using System.Text.Json;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1561, stage 1: every checked card of a learn round can be given up. The review then shows the solution with its
/// explanation, pays nothing, and the card comes back at the end of the round - where copying the solution pays nothing
/// either.
/// </summary>
public class AufgebenTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Round(HttpClient Child, int PlanId, int PositionId, int SessionId)
    {
        public string Base => $"{TestApi.PracticeBase(PlanId, PositionId)}/{SessionId}";
    }

    /// <summary>
    /// Two rule tasks ("au", "des") with a rule hint each, every task introduced, typed as free text - or, with
    /// <paramref name="selfAssessed"/>, two words on the self-assessment stage (rule tasks have no stage to choose); <paramref name="vocabulary"/> types
    /// those two words as free text.
    /// </summary>
    private async Task<Round> RoundAsync(bool useLeitner, bool selfAssessed = false, bool vocabulary = false, bool asSupervisor = false)
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Aufgeben-Fach") }));
        var (seriesId, seriesUnitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var units = $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}";
        var exerciseId = await TestApi.IdAsync(selfAssessed || vocabulary
            ? await father.PostAsJsonAsync($"{units}/vocabulary", new
            {
                title = TestApi.UniqueName("Aufgeben"),
                orderIndex = 1,
                rewardPoints = 5,
                config = new
                {
                    direction = "front-to-back",
                    sourceLang = "en",
                    targetLang = "de",
                    items = new[] { new { front = "hello", back = "hallo" }, new { front = "goodbye", back = "tschüss" } },
                },
            })
            : await father.PostAsJsonAsync($"{units}/grammar", new
            {
                title = TestApi.UniqueName("Aufgeben"),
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
        var stage = (int)(selfAssessed ? TestStage.SelfAssess : TestStage.FreeText);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage, useLeitner: useLeitner);
        // The supervisor's catch-up (B-542) plays the same child's round; adult 1 looks after child 1.
        var child = asSupervisor ? await TestApi.AdultAsync(factory) : await TestApi.ChildAsync(factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        return new Round(child, planId, positionId, sessionId);
    }

    private static readonly string[] Answers = ["au", "des"];

    private static async Task<JsonElement> CurrentCardAsync(Round r) =>
        (await r.Child.GetFromJsonAsync<JsonElement>($"{r.Base}/next")).GetProperty("card");

    private static async Task<JsonElement> ReviewAsync(Round r, int itemIndex, string? givenAnswer = null,
        bool gaveUp = false, bool? wasKnown = null)
    {
        var res = await r.Child.PostAsJsonAsync($"{r.Base}/review", new { itemIndex, givenAnswer, wasKnown, gaveUp });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>
    /// The card offers giving up, and giving up resolves it: solution and rule, no coins, and the card is appended to the
    /// round. Red when the flag is read on the learn card only (no repeat, round ends after two cards).
    /// </summary>
    [Fact]
    public async Task Aufgeben_Zeigt_Loesung_Und_Erklaerung_Und_Die_Karte_Kommt_Am_Ende_Wieder()
    {
        var r = await RoundAsync(useLeitner: true);
        var first = await CurrentCardAsync(r);
        JsonAssert.True(first, "canGiveUp");
        var index = first.GetProperty("itemIndex").GetInt32();

        var gaveUp = await ReviewAsync(r, index, gaveUp: true);

        JsonAssert.False(gaveUp, "wasCorrect");
        Assert.Equal(Answers[index], gaveUp.GetProperty("expected").GetString());
        Assert.False(string.IsNullOrEmpty(gaveUp.GetProperty("explanation").GetString()));
        Assert.Equal(0, gaveUp.GetProperty("awarded").GetInt32());
        JsonAssert.True(gaveUp, "repeatsAtEnd");
        JsonAssert.False(gaveUp, "done");

        var other = gaveUp.GetProperty("next").GetProperty("itemIndex").GetInt32();
        Assert.NotEqual(index, other);
        var second = await ReviewAsync(r, other, Answers[other]);
        JsonAssert.False(second, "done");
        Assert.Equal(index, second.GetProperty("next").GetProperty("itemIndex").GetInt32());
    }

    /// <summary>
    /// The repeat after giving up pays nothing, also on a position without a card box, where a miss leaves no stamp. Red
    /// when giving up does not stamp the card for the day: the copied solution would pay like the other card does.
    /// </summary>
    [Fact]
    public async Task Abgeschriebene_Loesung_Nach_Dem_Aufgeben_Zahlt_Nichts()
    {
        var r = await RoundAsync(useLeitner: false);
        var index = (await CurrentCardAsync(r)).GetProperty("itemIndex").GetInt32();

        var gaveUp = await ReviewAsync(r, index, gaveUp: true);
        var other = gaveUp.GetProperty("next").GetProperty("itemIndex").GetInt32();
        var known = await ReviewAsync(r, other, Answers[other]);
        var copied = await ReviewAsync(r, index, Answers[index]);

        // The control: a card answered without help pays on this position, so the 0 below is the rule and not the setup.
        Assert.True(known.GetProperty("awarded").GetInt32() > 0);
        JsonAssert.True(copied, "wasCorrect");
        Assert.Equal(0, copied.GetProperty("awarded").GetInt32());
        JsonAssert.False(copied, "repeatsAtEnd");
        JsonAssert.True(copied, "done");
    }

    /// <summary>
    /// The same in a supervisor's catch-up: the copied solution pays the child nothing. Red when giving up stamps the card
    /// for the child's own answer only - the father's repeat would then book coins to the child.
    /// </summary>
    [Fact]
    public async Task Abgeschriebene_Loesung_Im_Nachtrag_Des_Vaters_Zahlt_Nichts()
    {
        var r = await RoundAsync(useLeitner: false, asSupervisor: true);
        var index = (await CurrentCardAsync(r)).GetProperty("itemIndex").GetInt32();

        var gaveUp = await ReviewAsync(r, index, gaveUp: true);
        JsonAssert.True(gaveUp, "repeatsAtEnd");
        var other = gaveUp.GetProperty("next").GetProperty("itemIndex").GetInt32();
        var known = await ReviewAsync(r, other, Answers[other]);
        var copied = await ReviewAsync(r, index, Answers[index]);

        // The control: the catch-up pays for a card answered without help, so the 0 below is the rule.
        Assert.True(known.GetProperty("awarded").GetInt32() > 0);
        JsonAssert.True(copied, "wasCorrect");
        Assert.Equal(0, copied.GetProperty("awarded").GetInt32());
    }

    /// <summary>
    /// Giving up is a miss whatever text comes along. Red when the answer sent with the flag is still graded: "show me the
    /// solution" and "here is the solution" in one request would be a hit that also repeats.
    /// </summary>
    [Fact]
    public async Task Aufgeben_Mit_Mitgeschickter_Antwort_Bleibt_Ein_Fehlversuch()
    {
        var r = await RoundAsync(useLeitner: true);
        var index = (await CurrentCardAsync(r)).GetProperty("itemIndex").GetInt32();

        var outcome = await ReviewAsync(r, index, Answers[index], gaveUp: true);

        JsonAssert.False(outcome, "wasCorrect");
        Assert.Equal(0, outcome.GetProperty("awarded").GetInt32());
    }

    /// <summary>
    /// A self-assessed card offers no giving up and does not read the flag: the solution is behind "uncover" there anyway.
    /// Red when the flag is read on every stage - the "known" claim would turn into a miss and the card would repeat.
    /// </summary>
    [Fact]
    public async Task Selbsteinschaetzung_Bietet_Kein_Aufgeben_Und_Liest_Das_Flag_Nicht()
    {
        var r = await RoundAsync(useLeitner: true, selfAssessed: true);
        var card = await CurrentCardAsync(r);
        JsonAssert.False(card, "canGiveUp");

        var outcome = await ReviewAsync(r, card.GetProperty("itemIndex").GetInt32(), gaveUp: true, wasKnown: true);

        JsonAssert.True(outcome, "wasCorrect");
        JsonAssert.False(outcome, "repeatsAtEnd");
    }

    /// <summary>
    /// A typed vocabulary card can be given up, but it does not grow the round: a repeat there is a learn card, another
    /// form than the card given up, and the box brings the word back. Red when the round is grown for every type.
    /// </summary>
    [Fact]
    public async Task Vokabelkarte_Laesst_Sich_Aufgeben_Aber_Wiederholt_Nicht_In_Der_Runde()
    {
        var r = await RoundAsync(useLeitner: true, vocabulary: true);
        var card = await CurrentCardAsync(r);
        JsonAssert.True(card, "canGiveUp");
        // Stage 3 guard: the vocabulary ladder stays with the learn card. Red if every type with a ladder eases every card.
        JsonAssert.False(card, "canEase");

        var outcome = await ReviewAsync(r, card.GetProperty("itemIndex").GetInt32(), gaveUp: true);

        JsonAssert.False(outcome, "wasCorrect");
        Assert.False(string.IsNullOrEmpty(outcome.GetProperty("expected").GetString()));
        JsonAssert.False(outcome, "repeatsAtEnd");
    }
}
