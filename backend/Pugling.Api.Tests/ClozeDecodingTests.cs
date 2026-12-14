using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Exercises;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-650: a cloze gap carries the word-for-word decoding of its sentence (Birkenbihl), and the card shows it with every
/// solution blanked - only the learnt word, the gloss stays as the hint ("Tom rennt heim"). The decoding reaches the card
/// unconditionally, so the blanking in the type is the only thing between it and a typed answer.
/// </summary>
public class ClozeDecodingTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory _factory = factory;

    private sealed record Unit(int SeriesId, int SeriesUnitId)
    {
        public string Base => $"/api/v1/creator/textbook-series/{SeriesId}/units/{SeriesUnitId}/cloze";
    }

    private static async Task<Unit> UnitAsync(HttpClient father)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Englisch-Satzkarte") }));
        var seriesId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            "/api/v1/creator/textbook-series", new { name = TestApi.UniqueName("Satzkarte-Reihe"), subjectId }));
        var seriesUnitId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units", new { label = "Unit 1", orderIndex = 1 }));
        return new Unit(seriesId, seriesUnitId);
    }

    private static object Payload(object config) =>
        new { title = TestApi.UniqueName("Satzkarte"), orderIndex = 1, rewardPoints = 10, config };

    private static async Task<int> CreateAsync(HttpClient father, object config) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync((await UnitAsync(father)).Base, Payload(config)));

    private static object Pair(string learningWord, string? gloss, int? vocabularyId = null) =>
        new { wordId = 0, learningWord, gloss, vocabularyId };

    // "Tom runs {{1}}." with "home" - the example of the story.
    private static object HomeConfig(object? gap = null) => new
    {
        text = "Tom runs {{1}}.",
        gaps = new[] { gap ?? new { index = 1, answer = "home", decoding = HomeDecoding } },
    };

    private static readonly object[] HomeDecoding = [Pair("Tom", "Tom"), Pair("runs", "rennt"), Pair("home", "heim")];

    private async Task<JsonElement> CardsAsync(int exerciseId, ClozeStage stage)
    {
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)stage);
        var supervisor = await TestApi.AdultAsync(_factory); // B-3600: Info is the supervisor's preview, not the child's
        var baseUrl = TestApi.PracticeBase(planId, positionId);
        var sessionId = await TestApi.IdAsync(await supervisor.PostAsJsonAsync(baseUrl, new { mode = "Info" }));
        return await supervisor.GetFromJsonAsync<JsonElement>($"{baseUrl}/{sessionId}/cards");
    }

    private static List<(string Word, string? Gloss, int? VocabularyId)> Decoding(JsonElement card) =>
        [.. card.GetProperty("decoding").EnumerateArray().Select(p => (
            p.GetProperty("learningWord").GetString()!,
            p.GetProperty("gloss").ValueKind == JsonValueKind.Null ? null : p.GetProperty("gloss").GetString(),
            p.GetProperty("vocabularyId").ValueKind == JsonValueKind.Null ? (int?)null : p.GetProperty("vocabularyId").GetInt32()))];

    // ---- AK 1: the gap's own word is blanked, the gloss stays ----

    [Fact]
    public async Task Karte_blendet_das_Lernwort_der_Luecke_aus_und_laesst_die_Glosse_stehen()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, HomeConfig());

        var card = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray().Single();

        Assert.Equal([("Tom", "Tom", null), ("runs", "rennt", null), ("", "heim", null)], Decoding(card));
    }

    // ---- AK 2: no pair for the own solution - no decoding at all ----

    [Fact]
    public async Task Ohne_Paar_der_eigenen_Loesung_geht_keine_Dekodierung_hinaus()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, HomeConfig(new
        {
            index = 1,
            answer = "home",
            decoding = new[] { Pair("Tom", "Tom"), Pair("runs", "rennt") },
        }));

        var card = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray().Single();

        JsonAssert.Null(card, "decoding");
    }

    // ---- AK 3: on every cloze stage the solution stands in no field but the stage's own options ----

    // The fields a stage offers the answer in on purpose: the word bank, the scrambled letters, the cue box.
    private static readonly string[] OptionFields = ["choices", "letterTiles", "cueBox"];

    public static TheoryData<ClozeStage> AllStages() => [.. Enum.GetValues<ClozeStage>()];

    [Theory]
    [MemberData(nameof(AllStages))]
    public async Task Auf_keiner_Stufe_steht_die_Loesung_ausserhalb_der_Auswahlfelder(ClozeStage stage)
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, new
        {
            text = "Tom runs {{1}}.",
            gaps = new[]
            {
                new { index = 1, answer = "home", decoding = HomeDecoding,
                    distractors = new[] { "house", "hole" } },
            },
            wordBank = new[] { "home", "house" },
            cueDistractors = new[] { "Haus" },
        });

        var card = (await CardsAsync(exerciseId, stage)).EnumerateArray().Single();

        var outside = JsonNode.Parse(card.GetRawText())!.AsObject();
        foreach (var field in OptionFields) outside.Remove(field);
        Assert.DoesNotContain("home", outside.ToJsonString(), StringComparison.OrdinalIgnoreCase);
        if (stage == ClozeStage.CueBoxFreeText)
        {
            // B-524: the cue box withholds the asked gap's meaning - the gloss under the blank would name it (review fix).
            JsonAssert.Null(card, "decoding");
            return;
        }
        // The case must not hold for want of a decoding: the gloss arrives on every other stage.
        Assert.Contains(("", "heim", (int?)null), Decoding(card));
    }

    /// <summary>
    /// Review fix: a pair is one token of the decoder, and the decoder keeps an elision inside it ("l'école") - a pair may
    /// also carry a comma when written by hand ("home,"). Such a pair holds the solution as one of its words and is blanked
    /// too; otherwise the neighbour gap's card handed "l'école" over, and the own card lost its line for want of an exact pair.
    /// </summary>
    [Fact]
    public async Task Paar_mit_Elision_oder_Satzzeichen_wird_ausgeblendet()
    {
        var father = await TestApi.AdultAsync(_factory);
        object[] french = [Pair("Je", "ich"), Pair("vais", "gehe"), Pair("à", "zu"), Pair("l'école", "die Schule"),
            Pair("avec", "mit"), Pair("Marie", "Marie")];
        var exerciseId = await CreateAsync(father, new
        {
            text = "Je vais à l'{{1}} avec {{2}}.",
            gaps = new[] { new { index = 1, answer = "école", decoding = french }, new { index = 2, answer = "Marie", decoding = french } },
        });
        var homeId = await CreateAsync(father, HomeConfig(new
        {
            index = 1,
            answer = "home",
            decoding = new[] { Pair("Tom", "Tom"), Pair("runs", "rennt"), Pair("home,", "heim") },
        }));

        var cards = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray()
            .OrderBy(c => c.GetProperty("gapIndex").GetInt32()).ToList();
        var home = (await CardsAsync(homeId, ClozeStage.TranslationFreeText)).EnumerateArray().Single();

        Assert.All(cards, card => Assert.Equal(
            [("Je", "ich", null), ("vais", "gehe", null), ("à", "zu", null), ("", "die Schule", null), ("avec", "mit", null), ("", "Marie", null)],
            Decoding(card)));
        Assert.Equal([("Tom", "Tom", null), ("runs", "rennt", null), ("", "heim", null)], Decoding(home));
    }

    /// <summary>
    /// Re-review fix: a solution with an apostrophe ("isn't") is one token, and its hand-written pair with a comma ("isn't,")
    /// split at every non-letter gave "isn" and "t" - neither a solution word. The neighbour gap's card then showed it.
    /// </summary>
    [Fact]
    public async Task Paar_mit_Apostroph_und_Komma_wird_ausgeblendet()
    {
        var father = await TestApi.AdultAsync(_factory);
        object[] pairs = [Pair("He", "er"), Pair("isn't,", "ist nicht"), Pair("Tom", "Tom")];
        var exerciseId = await CreateAsync(father, new
        {
            text = "He {{1}} {{2}}.",
            gaps = new[] { new { index = 1, answer = "isn't", decoding = pairs }, new { index = 2, answer = "Tom", decoding = pairs } },
        });

        var cards = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray()
            .OrderBy(c => c.GetProperty("gapIndex").GetInt32()).ToList();

        Assert.All(cards, card => Assert.Equal([("He", "er", null), ("", "ist nicht", null), ("", "Tom", null)], Decoding(card)));
    }

    /// <summary>
    /// Review fix (the B-386/B-387 pattern): a store entry a gap's decoding links cannot be deleted - the next unchanged PUT
    /// of the exercise would answer invalid_reference, and the editor sends the id back as it is.
    /// </summary>
    [Fact]
    public async Task Vokabel_in_einer_Dekodierung_ist_nicht_loeschbar()
    {
        var father = await TestApi.AdultAsync(_factory);
        var (vocabId, _) = await TestApi.CreateStoreVocabAsync(father, TestApi.UniqueName("runs"), "rennt");
        await CreateAsync(father, HomeConfig(new
        {
            index = 1,
            answer = "home",
            decoding = new[] { Pair("runs", "rennt", vocabId), Pair("home", "heim") },
        }));

        var res = await father.DeleteAsync($"/api/v1/creator/vocabulary/{vocabId}");

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact]
    public async Task Im_Test_steht_die_Loesung_ebenso_nicht_in_der_Dekodierung()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, HomeConfig());
        var (planId, positionId) = TestApi.SeedLeitnerPosition(
            _factory, exerciseId, (int)ClozeStage.FreeText, requireTypedTest: true);
        var child = await TestApi.ChildAsync(_factory);
        var testUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(
            await child.PostAsJsonAsync(testUrl, new { stage = (int)ClozeStage.FreeText }), "attemptId");

        var item = (await child.GetFromJsonAsync<JsonElement>($"{testUrl}/{attemptId}/next")).GetProperty("item");

        Assert.DoesNotContain("home", item.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(("", "heim", (int?)null), Decoding(item));
    }

    /// <summary>
    /// Risk 1: two gaps share one text, so each card blanks the other gap's word too - otherwise the first card would
    /// hand the second gap's answer over. Each card keeps its own decoding.
    /// </summary>
    [Fact]
    public async Task Zwei_Luecken_jede_Karte_blendet_beide_Loesungen_aus()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, new
        {
            text = "Tom runs {{1}} from {{2}}.",
            gaps = new[]
            {
                new { index = 1, answer = "home",
                    decoding = new[] { Pair("Tom", "Tom"), Pair("runs", "rennt"), Pair("home", "heim"), Pair("from", "von"), Pair("school", "Schule") } },
                new { index = 2, answer = "school",
                    decoding = new[] { Pair("Tom", "Tom"), Pair("runs", "rennt"), Pair("home", "heim"), Pair("from", "von"), Pair("school", "Schule") } },
            },
        });

        var cards = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray().ToList();

        Assert.Equal(2, cards.Count);
        Assert.All(cards, card => Assert.Equal(
            [("Tom", "Tom", null), ("runs", "rennt", null), ("", "heim", null), ("from", "von", null), ("", "Schule", null)],
            Decoding(card)));
    }

    /// <summary>
    /// Risk 5: a solution that is also a filler word ("run" ... "to run") is blanked everywhere - accepted, and held here so
    /// that nobody narrows the blanking to one position without seeing this. An alternative counts like the solution, and
    /// so does each word of a solution with two ("get up").
    /// </summary>
    [Fact]
    public async Task Loesung_als_Fuellwort_Alternative_und_Wortgruppe_werden_ueberall_ausgeblendet()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, new
        {
            text = "I {{1}} to run and {{2}}.",
            gaps = new object[]
            {
                new { index = 1, answer = "run", alternatives = new[] { "jog" },
                    decoding = new[] { Pair("I", "ich"), Pair("run", "renne"), Pair("to", "um"), Pair("run", "rennen"), Pair("jog", "joggen") } },
                new { index = 2, answer = "get up",
                    decoding = new[] { Pair("and", "und"), Pair("get", "bekomme"), Pair("up", "auf") } },
            },
        });

        var cards = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray()
            .OrderBy(c => c.GetProperty("gapIndex").GetInt32()).ToList();

        Assert.Equal([("I", "ich", null), ("", "renne", null), ("to", "um", null), ("", "rennen", null), ("", "joggen", null)],
            Decoding(cards[0]));
        Assert.Equal([("and", "und", null), ("", "bekomme", null), ("", "auf", null)], Decoding(cards[1]));
    }

    /// <summary>
    /// The store path (<c>ExerciseContentResolver</c>): the solution is the store word, which the config does not hold - so
    /// the resolver has to blank it, and the store link of the blanked pair goes with it (the entry names the word).
    /// </summary>
    [Fact]
    public async Task Speicherluecke_blendet_das_Speicherwort_und_seinen_Verweis_aus()
    {
        var father = await TestApi.AdultAsync(_factory);
        var word = "home" + new string([.. Guid.NewGuid().ToString("N").Where(char.IsLetter).Take(6)]);
        var (vocabId, key) = await TestApi.CreateStoreVocabAsync(father, word, "heim");
        var (runsId, _) = await TestApi.CreateStoreVocabAsync(father, "runs" + word, "rennt");
        var exerciseId = await CreateAsync(father, new
        {
            text = "Tom runs {{1}}.",
            gaps = new[]
            {
                new { index = 1, answer = "", vocabKey = key,
                    decoding = new[] { Pair("Tom", "Tom"), Pair("runs", "rennt", runsId), Pair(word, "heim", vocabId) } },
            },
        });

        var card = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray().Single();

        Assert.Equal([("Tom", "Tom", null), ("runs", "rennt", runsId), ("", "heim", null)], Decoding(card));
        Assert.DoesNotContain(word, card.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The inline projection cannot know a store gap's word, so it must not let any decoding out - the resolver is the
    /// only path that knows it. The inline gap next to it has its own pair ("runs") and would otherwise go out with the
    /// store word ("home") unblanked. Red if <c>ItemsOf</c> blanks only what it knows and passes the rest.
    /// </summary>
    [Fact]
    public void Inline_Projektion_ohne_Speicherwort_gibt_keine_Dekodierung_heraus()
    {
        var config = JsonSerializer.Serialize(new
        {
            text = "Tom {{1}} {{2}}.",
            gaps = new object[]
            {
                new { index = 1, answer = "runs", decoding = HomeDecoding },
                new { index = 2, answer = "", vocabKey = "en_home_de_heim", decoding = HomeDecoding },
            },
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        var items = new ClozeExerciseType().ItemsOf(config);

        Assert.All(items, item => Assert.Null(item.Decoding));
    }

    // ---- AK 4: the sentence form is the solution, the base form is wrong ----

    [Fact]
    public async Task Satzform_gilt_Grundform_nicht()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, new
        {
            text = "Tom {{1}} home.",
            gaps = new[]
            {
                new { index = 1, answer = "run", form = "runs",
                    decoding = new[] { Pair("Tom", "Tom"), Pair("runs", "rennt"), Pair("home", "heim") } },
            },
        });
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, (int)ClozeStage.TranslationFreeText);
        var child = await TestApi.ChildAsync(_factory);
        var sessionId = await TestApi.StartPositionSessionAsync(child, planId, positionId);

        var sentenceForm = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 0, givenAnswer: "runs"))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.True(sentenceForm, "wasCorrect");

        // ---- AK 5: the answer moves the position's progress of the gap (box 1 -> 2) ----
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var progress = await db.PositionItemProgress.AsNoTracking()
                .SingleAsync(p => p.PlanPositionId == positionId && p.ItemIndex == 0);
            Assert.Equal(2, progress.Box);
        }

        var baseForm = await (await TestApi.PositionReviewAsync(child, planId, positionId, sessionId, 0, givenAnswer: "run"))
            .Content.ReadFromJsonAsync<JsonElement>();
        JsonAssert.False(baseForm, "wasCorrect");
    }

    // ---- AK 7: PUT stores the field, the next card shows the changed version ----

    [Fact]
    public async Task Put_speichert_die_Dekodierung_und_die_naechste_Karte_zeigt_sie()
    {
        var father = await TestApi.AdultAsync(_factory);
        var unit = await UnitAsync(father);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(unit.Base, Payload(HomeConfig())));

        var put = await father.PutAsJsonAsync($"{unit.Base}/{exerciseId}", Payload(HomeConfig(new
        {
            index = 1,
            answer = "home",
            decoding = new object[] { Pair("Tom", "Tom"), new { wordId = 0, learningWord = "runs", gloss = "läuft",
                vocabularyId = (int?)null, _self = "/egal" }, Pair("home", "nach Hause") },
        })));
        put.EnsureSuccessStatusCode();

        // Stored with word ids in reading order and without the derived link.
        var stored = (await father.GetFromJsonAsync<JsonElement>($"{unit.Base}/{exerciseId}"))
            .GetProperty("config").GetProperty("gaps")[0].GetProperty("decoding");
        Assert.Equal([1, 2, 3], stored.EnumerateArray().Select(p => p.GetProperty("wordId").GetInt32()));
        Assert.All(stored.EnumerateArray(), p => Assert.True(
            !p.TryGetProperty("_self", out var self) || self.ValueKind == JsonValueKind.Null));

        var card = (await CardsAsync(exerciseId, ClozeStage.TranslationFreeText)).EnumerateArray().Single();
        Assert.Equal([("Tom", "Tom", null), ("runs", "läuft", null), ("", "nach Hause", null)], Decoding(card));
    }

    [Fact]
    public async Task Unbekannte_Vokabel_in_der_Dekodierung_ist_eine_ungueltige_Referenz()
    {
        var father = await TestApi.AdultAsync(_factory);
        var res = await father.PostAsJsonAsync((await UnitAsync(father)).Base, Payload(HomeConfig(new
        {
            index = 1,
            answer = "home",
            decoding = new[] { Pair("home", "heim", int.MaxValue) },
        })));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("invalid_reference", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
}
