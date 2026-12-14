using System.Net.Http.Json;
using System.Text.Json;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// Answer choices on the way to the child (B-73). The creator could type them into a reading or listening
/// question and the child never saw them: the contract carried <c>Question.Choices</c>, both frontends
/// rendered <c>choices</c>, but no exercise type ever answered the question "what are the options here?" for
/// these types. Same shape for matching, whose <c>MatchStage.Distractors</c> delivered cards identical to
/// <c>Direct</c>.
/// <para>
/// Every test here fails against the state before that story – that is the point: the wiring is invisible
/// from the outside, so only a test that reads the card can hold it.
/// </para>
/// </summary>
public class ExerciseChoicesTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory _factory = factory;

    private static readonly string[] Cities = ["Leeds", "York", "Hull"];

    private static async Task<int> CreateAsync(HttpClient father, string route, object config)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName($"Auswahl-{route}") }));
        var seriesId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/textbook-series",
            new
            {
                name = TestApi.UniqueName($"Reihe-{route}"),
                publisherId = (int?)null,
                subjectName = (string?)null,
                subjectId,
                schoolTypes = (string?)null,
                sourceLanguage = (string?)null,
                targetLanguage = (string?)null,
                notes = (string?)null,
            }));
        var seriesUnitId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units", new { label = "Unit 1", orderIndex = 1 }));
        return await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/{route}",
            new { title = TestApi.UniqueName("Auswahl-Übung"), orderIndex = 1, rewardPoints = 5, config }));
    }

    private static async Task<JsonElement> CardsAsync(HttpClient supervisor, int planId, int positionId)
    {
        var baseUrl = TestApi.PracticeBase(planId, positionId);
        var sessionId = await TestApi.IdAsync(await supervisor.PostAsJsonAsync(baseUrl, new { mode = "Info" }));
        return await supervisor.GetFromJsonAsync<JsonElement>($"{baseUrl}/{sessionId}/cards");
    }

    private async Task<JsonElement> PlayAsync(string route, object config, int stage)
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, route, config);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(_factory, exerciseId, stage);
        var child = await TestApi.ChildAsync(_factory);
        return await CardsAsync(father, planId, positionId);
    }

    private static string[] ChoicesOf(JsonElement card) =>
        [.. card.GetProperty("choices").EnumerateArray().Select(c => c.GetString()!)];

    // The options are shuffled per card and session (ChoiceShuffleTests), so these tests compare the set of buttons.
    private static void AssertSameOptions(IEnumerable<string> expected, string[] actual) =>
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));

    // ---- Reading and listening: the creator's list, per question ----

    /// <summary>
    /// The options arrive as the author wrote them - all of them, nothing invented. Their order is shuffled per card
    /// and session (ChoiceShuffleTests): authors tend to list the solution first, and a fixed order taught the
    /// position instead of the value.
    /// </summary>
    [Fact]
    public async Task Leseverstehen_LiefertDieAntwortmoeglichkeiten()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York and works in Leeds.",
            questions = new[] { new { prompt = "Where does B live?", choices = Cities, answer = "York" } },
        }, (int)TestStage.FreeText);

        AssertSameOptions(Cities, ChoicesOf(cards.EnumerateArray().Single()));
    }

    [Fact]
    public async Task Hoerverstehen_LiefertDieAntwortmoeglichkeiten()
    {
        var cards = await PlayAsync("listening", new
        {
            audioUrl = "https://example.invalid/dialogue.mp3",
            questions = new[] { new { prompt = "Where is B from?", choices = Cities, answer = "Leeds" } },
        }, (int)TestStage.FreeText);

        AssertSameOptions(Cities, ChoicesOf(cards.EnumerateArray().Single()));
    }

    /// <summary>
    /// Mixed within one exercise: the decision falls per question, so a run may hold a multiple-choice
    /// question next to a free-text one. A per-position switch would have forced the author to split them.
    /// </summary>
    [Fact]
    public async Task GemischteFragen_NurDieMitMoeglichkeitenBekommenSie()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new object[]
            {
                new { prompt = "Where does B live?", choices = Cities, answer = "York" },
                new { prompt = "Spell the town.", answer = "York" },
            },
        }, (int)TestStage.FreeText);

        var byPrompt = cards.EnumerateArray().ToDictionary(c => c.GetProperty("prompt").GetString()!);
        AssertSameOptions(Cities, ChoicesOf(byPrompt["Where does B live?"]));
        JsonAssert.Null(byPrompt["Spell the town."], "choices");
    }

    /// <summary>
    /// Blank entries drop out. The editor's repeat field can leave an empty row behind, and an option
    /// without a label would arrive as an unlabelled button the child can still pick.
    /// </summary>
    [Fact]
    public async Task LeereMoeglichkeiten_KommenNichtAlsOption()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new[]
            {
                new { prompt = "Where does B live?", choices = new[] { "York", "   ", "Hull" }, answer = "York" },
            },
        }, (int)TestStage.FreeText);

        AssertSameOptions(["York", "Hull"], ChoicesOf(cards.EnumerateArray().Single()));
    }

    /// <summary>
    /// The options never come with the solution. Reading and listening are typed on every stage (the base
    /// class answers <c>true</c>), so <c>Reveal</c> stays empty – picking from a list next to the printed
    /// answer would be a click, not a question.
    /// </summary>
    [Fact]
    public async Task Antwortmoeglichkeiten_DeckenDieLoesungNichtAuf()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = Cities, answer = "York" } },
        }, (int)TestStage.SelfAssess);

        var card = cards.EnumerateArray().Single();
        JsonAssert.NotNull(card, "choices");
        JsonAssert.Null(card, "reveal");
    }

    // ---- B-490: the options always contain an answer the grader accepts ----

    /// <summary>
    /// B-490: options without the answer get it, next to the author's own. Red if the list is passed
    /// through as written - the child could then pick nothing right.
    /// </summary>
    [Theory]
    [InlineData("reading")]
    [InlineData("listening")]
    public async Task Moeglichkeiten_ohne_Loesung_bekommen_sie(string route)
    {
        var questions = new[] { new { prompt = "Where does B live?", choices = new[] { "Leeds", "Hull" }, answer = "York" } };
        object config = route == "reading"
            ? new { text = "B lives in York.", questions }
            : new { audioUrl = "https://example.invalid/dialogue.mp3", questions };

        var cards = await PlayAsync(route, config, (int)TestStage.FreeText);

        AssertSameOptions(["Leeds", "Hull", "York"], ChoicesOf(cards.EnumerateArray().Single()));
    }

    /// <summary>
    /// B-490: an option the grader accepts already answers the question - in another case or with a closing mark - and
    /// nothing is added. Green before the fix too (the list was passed through); it turns red if the completion compares
    /// by exact spelling ("York" would join "york.").
    /// </summary>
    [Fact]
    public async Task Moeglichkeit_in_anderer_Schreibweise_genuegt()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = new[] { "york.", "Hull" }, answer = "York" } },
        }, (int)TestStage.FreeText);

        AssertSameOptions(["york.", "Hull"], ChoicesOf(cards.EnumerateArray().Single()));
    }

    /// <summary>
    /// B-490/B-491: options the grader cannot tell apart are one button, the first one written - the same cleanup as the
    /// word bank. Red if duplicates are kept ("york" would be a second right button).
    /// </summary>
    [Fact]
    public async Task Ununterscheidbare_Moeglichkeiten_kommen_einmal()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = new[] { "York", "Hull", "york" }, answer = "York" } },
        }, (int)TestStage.FreeText);

        AssertSameOptions(["York", "Hull"], ChoicesOf(cards.EnumerateArray().Single()));
    }

    // ---- B-497: what the sink compares and adds ----

    /// <summary>
    /// B-497: an option with a no-break space where the answer has a plain one answers the question - nothing is added.
    /// Red if the comparison splits on the plain space only: the child would see two buttons that look alike, one of
    /// them right.
    /// </summary>
    [Fact]
    public async Task Moeglichkeit_mit_geschuetztem_Leerzeichen_genuegt()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = new[] { "in\u00A0York", "in Hull" }, answer = "in York" } },
        }, (int)TestStage.FreeText);

        AssertSameOptions(["in\u00A0York", "in Hull"], ChoicesOf(cards.EnumerateArray().Single()));
    }

    /// <summary>
    /// B-497: the added answer arrives trimmed, like the author's options. Red if it is added as stored (" York").
    /// </summary>
    [Fact]
    public async Task Ergaenzte_Antwort_kommt_getrimmt()
    {
        var cards = await PlayAsync("reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = new[] { "Leeds", "Hull" }, answer = " York " } },
        }, (int)TestStage.FreeText);

        AssertSameOptions(["Leeds", "Hull", "York"], ChoicesOf(cards.EnumerateArray().Single()));
    }

    // ---- The exam and the supervisor's preview run the same projection ----

    [Fact]
    public async Task Klausur_LiefertDieAntwortmoeglichkeitenEbenfalls()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, "reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = Cities, answer = "York" } },
        });
        var (planId, positionId) = TestApi.SeedLeitnerPosition(
            _factory, exerciseId, (int)TestStage.FreeText, requireTypedTest: true);
        var child = await TestApi.ChildAsync(_factory);

        var testUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(
            await child.PostAsJsonAsync(testUrl, new { stage = (int)TestStage.FreeText }), "attemptId");
        var next = await child.GetFromJsonAsync<JsonElement>($"{testUrl}/{attemptId}/next");

        AssertSameOptions(Cities, ChoicesOf(next.GetProperty("item")));
    }

    /// <summary>
    /// The supervisor tries out the exercise before assigning it – so the preview has to show the form the
    /// child gets, options included, or the try-out would not reveal a broken question form.
    /// </summary>
    [Fact]
    public async Task Testmodus_ZeigtDieAntwortmoeglichkeiten()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, "reading", new
        {
            text = "B lives in York.",
            questions = new[] { new { prompt = "Where does B live?", choices = Cities, answer = "York" } },
        });

        var preview = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/exercises/{exerciseId}/preview");

        AssertSameOptions(Cities, ChoicesOf(preview.GetProperty("items").EnumerateArray().Single()));
    }

    // ---- Matching: the pool is the other column, and only on the stage named after it ----

    /// <summary>
    /// <see cref="MatchStage.Distractors"/> offers the counterparts of the other pairs; the solution is one
    /// of them and never labelled as such. Deliberately no curated distractor list in the config: the
    /// plausible wrong options of a matching exercise <i>are</i> its other right-hand entries.
    /// </summary>
    [Fact]
    public async Task Zuordnung_MitAblenkern_LiefertDieGegenstueckeDerAnderenPaare()
    {
        var pairs = new Dictionary<string, string>
        {
            ["Hund"] = "dog",
            ["Katze"] = "cat",
            ["Maus"] = "mouse",
        };

        var cards = await PlayAsync("matching", new
        {
            instruction = "Ordne zu.",
            pairs = pairs.Select(p => new { left = p.Key, right = p.Value }),
        }, (int)MatchStage.Distractors);

        Assert.Equal(3, cards.GetArrayLength());
        foreach (var card in cards.EnumerateArray())
        {
            var choices = ChoicesOf(card);
            // Every card offers the whole right-hand column here (three pairs, up to three distractors), so
            // the pool must hold the own solution and nothing invented.
            Assert.Contains(pairs[card.GetProperty("prompt").GetString()!], choices);
            Assert.Equal(3, choices.Distinct().Count());
            Assert.All(choices, c => Assert.Contains(c, pairs.Values));
            // The solution must not sit in front on every card, otherwise the first option is the answer key.
            JsonAssert.Null(card, "reveal");
        }

        // That the solution does not sit at a fixed place is the shuffle's guarantee, held in ChoiceShuffleTests.
    }

    /// <summary>
    /// One pair, no distractor to offer – so no pool at all. Otherwise the card would carry exactly one
    /// option, and that option is the solution: the child taps the only button and passes. Same for an
    /// exercise whose pairs all share one counterpart, where deduplication eats the last candidate.
    /// </summary>
    [Theory]
    [InlineData("ein einziges Paar")]
    [InlineData("alle Paare mit derselben rechten Spalte")]
    public async Task Zuordnung_OhneEchtenAblenker_LiefertKeineAuswahl(string fall)
    {
        var pairs = fall == "ein einziges Paar"
            ? new[] { new { left = "Hund", right = "dog" } }
            : [new { left = "Hund", right = "dog" }, new { left = "Köter", right = "dog" }];

        var cards = await PlayAsync("matching", new { instruction = "Ordne zu.", pairs },
            (int)MatchStage.Distractors);

        Assert.All(cards.EnumerateArray(), card => JsonAssert.Null(card, "choices"));
    }

    /// <summary>
    /// A duplicated counterpart is never offered twice: two pairs sharing "dog" plus a third leave one
    /// distinct distractor, not two identical buttons.
    /// </summary>
    [Fact]
    public async Task Zuordnung_DoppelteRechteSpalte_BietetKeineOptionZweimal()
    {
        var cards = await PlayAsync("matching", new
        {
            instruction = "Ordne zu.",
            pairs = new[]
            {
                new { left = "Hund", right = "dog" },
                new { left = "Köter", right = "dog" },
                new { left = "Katze", right = "cat" },
            },
        }, (int)MatchStage.Distractors);

        foreach (var card in cards.EnumerateArray())
        {
            var choices = ChoicesOf(card);
            Assert.Equal(choices.Length, choices.Distinct().Count());
        }
    }

    /// <summary>
    /// Listening in the exam and in the preview. Reading covers both paths above; the second comprehension
    /// type goes through its own <c>Choices</c> override, so "the sibling works" proves nothing about it.
    /// </summary>
    [Fact]
    public async Task Hoerverstehen_KlausurUndTestmodus_LiefernDieMoeglichkeiten()
    {
        var father = await TestApi.AdultAsync(_factory);
        var exerciseId = await CreateAsync(father, "listening", new
        {
            audioUrl = "https://example.invalid/dialogue.mp3",
            questions = new[] { new { prompt = "Where is B from?", choices = Cities, answer = "Leeds" } },
        });

        var preview = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/exercises/{exerciseId}/preview");
        AssertSameOptions(Cities, ChoicesOf(preview.GetProperty("items").EnumerateArray().Single()));

        var (planId, positionId) = TestApi.SeedLeitnerPosition(
            _factory, exerciseId, (int)TestStage.FreeText, requireTypedTest: true);
        var child = await TestApi.ChildAsync(_factory);
        var testUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(
            await child.PostAsJsonAsync(testUrl, new { stage = (int)TestStage.FreeText }), "attemptId");
        var next = await child.GetFromJsonAsync<JsonElement>($"{testUrl}/{attemptId}/next");

        AssertSameOptions(Cities, ChoicesOf(next.GetProperty("item")));
    }

    /// <summary>The other stage keeps free text – <c>Direct</c> is the harder form and stays that way.</summary>
    [Fact]
    public async Task Zuordnung_OhneAblenker_BleibtOhneOptionen()
    {
        var cards = await PlayAsync("matching", new
        {
            instruction = "Ordne zu.",
            pairs = new[] { new { left = "Hund", right = "dog" }, new { left = "Katze", right = "cat" } },
        }, (int)MatchStage.Direct);

        Assert.All(cards.EnumerateArray(), card => JsonAssert.Null(card, "choices"));
    }
}
