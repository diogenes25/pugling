using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// Integration tests for the Birkenbihl exercise type: the inherited CRUD (typed read-back of the config)
/// as well as the vocabulary-driven automation - automatic decoding of a sentence against the vocabulary store,
/// individually swapping words (homonym correction), candidates for ambiguous words, the stateless
/// preview and the role protection of the new endpoints.
/// </summary>
public class BirkenbihlExerciseTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Creates a subject + textbook series + unit and returns the base route of the Birkenbihl exercises.</summary>
    private static async Task<string> CreateSeriesUnitAsync(HttpClient father)
    {
        var subjectRes = await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = "Birkenbihl-Test" });
        var subjectId = (await subjectRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var seriesRes = await father.PostAsJsonAsync("/api/v1/creator/textbook-series",
            new { name = TestApi.UniqueName("Birkenbihl-Reihe"), subjectId });
        var seriesId = (await seriesRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var unitRes = await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units",
            new { label = "Lektion 1", orderIndex = 1 });
        var unitId = (await unitRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        return $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/birkenbihl";
    }

    /// <summary>Creates an empty Birkenbihl exercise with a language pair and returns (base route, exercise id).</summary>
    private static async Task<(string Route, int ExerciseId)> CreateExerciseAsync(
        HttpClient father, string learningLang = "en", string nativeLang = "de")
    {
        var route = await CreateSeriesUnitAsync(father);
        var res = await father.PostAsJsonAsync(route, new
        {
            title = "Birkenbihl",
            orderIndex = 1,
            rewardPoints = 10,
            config = new { learningLang, nativeLang },
        });
        res.EnsureSuccessStatusCode();
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return (route, id);
    }

    /// <summary>Creates a store vocabulary entry and returns its id (via the shared helper).</summary>
    private static async Task<int> CreateVocabAsync(HttpClient father, string word, string translation) =>
        (await TestApi.CreateStoreVocabAsync(father, word, translation)).id;

    private static bool IsNull(JsonElement e, string prop) =>
        e.GetProperty(prop).ValueKind == JsonValueKind.Null;

    [Fact]
    public async Task CrudRoundtrip_ConfigBleibtTypisiertErhalten()
    {
        var father = await TestApi.AdultAsync(factory);
        var route = await CreateSeriesUnitAsync(father);

        var payload = new
        {
            title = "Getting to know each other",
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                learningLang = "en",
                nativeLang = "de",
                nextSentenceId = 2,
                nextWordId = 5,
                sentences = new[]
                {
                    new
                    {
                        sentenceId = 1,
                        learningSentence = "What is your name?",
                        naturalTranslation = "Wie heißt du?",
                        decoding = new[]
                        {
                            new { wordId = 1, learningWord = "What", gloss = "Was", vocabularyId = (int?)null },
                            new { wordId = 2, learningWord = "is", gloss = "ist", vocabularyId = (int?)null },
                            new { wordId = 3, learningWord = "your", gloss = "dein", vocabularyId = (int?)null },
                            new { wordId = 4, learningWord = "name", gloss = "Name", vocabularyId = (int?)null },
                        },
                    },
                },
            },
        };

        var createRes = await father.PostAsJsonAsync(route, payload);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var exerciseId = (await createRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var body = await (await father.GetAsync($"{route}/{exerciseId}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Birkenbihl", body.GetProperty("type").GetString());
        var config = body.GetProperty("config");
        Assert.Equal("en", config.GetProperty("learningLang").GetString());

        var sentence = config.GetProperty("sentences").EnumerateArray().Single();
        Assert.Equal(1, sentence.GetProperty("sentenceId").GetInt32());
        Assert.Equal("What is your name?", sentence.GetProperty("learningSentence").GetString());
        Assert.Equal("Wie heißt du?", sentence.GetProperty("naturalTranslation").GetString());

        var decoding = sentence.GetProperty("decoding").EnumerateArray().ToArray();
        Assert.Equal(4, decoding.Length);
        Assert.Equal("What", decoding[0].GetProperty("learningWord").GetString());
        Assert.Equal("Was", decoding[0].GetProperty("gloss").GetString());
        Assert.Equal(4, decoding[3].GetProperty("wordId").GetInt32());
    }

    /// <summary>
    /// The creation form supplies sentences WITHOUT ids/counters (just like the frontend client). The server must
    /// assign exercise-wide unique sentenceId/wordId on save (NormalizeConfig) so the word endpoints
    /// work - and a later AddSentence must not reissue a wordId that has already been assigned.
    /// </summary>
    [Fact]
    public async Task Create_OhneIds_VergibtEindeutigeIds_UndAddSentenceKollidiertNicht()
    {
        var father = await TestApi.AdultAsync(factory);
        var route = await CreateSeriesUnitAsync(father);

        // Exactly the shape the supervisor's form sends: no sentenceId/wordId, no counters.
        var payload = new
        {
            title = "Ohne IDs",
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                learningLang = "en",
                nativeLang = "de",
                sentences = new[]
                {
                    new
                    {
                        learningSentence = "What is your name?",
                        naturalTranslation = "Wie heißt du?",
                        decoding = new[]
                        {
                            new { learningWord = "What", gloss = "Was" },
                            new { learningWord = "is", gloss = "ist" },
                        },
                    },
                },
            },
        };

        var createRes = await father.PostAsJsonAsync(route, payload);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var exerciseId = (await createRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var config = (await (await father.GetAsync($"{route}/{exerciseId}")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("config");
        var sentence = config.GetProperty("sentences").EnumerateArray().Single();
        // The sentence text is preserved (not null) + unique, positive ids are assigned.
        Assert.Equal("What is your name?", sentence.GetProperty("learningSentence").GetString());
        Assert.True(sentence.GetProperty("sentenceId").GetInt32() > 0);
        var words = sentence.GetProperty("decoding").EnumerateArray()
            .Select(w => w.GetProperty("wordId").GetInt32()).ToArray();
        Assert.All(words, id => Assert.True(id > 0));
        Assert.Equal(words.Length, words.Distinct().Count());

        // Add a new sentence - its wordIds must not overlap with the existing ones.
        var addRes = await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "Good morning", naturalTranslation = "Guten Morgen" });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var after = (await (await father.GetAsync($"{route}/{exerciseId}")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("config");
        var allWordIds = after.GetProperty("sentences").EnumerateArray()
            .SelectMany(s => s.GetProperty("decoding").EnumerateArray())
            .Select(w => w.GetProperty("wordId").GetInt32()).ToArray();
        Assert.Equal(allWordIds.Length, allWordIds.Distinct().Count());
        var sentenceIds = after.GetProperty("sentences").EnumerateArray()
            .Select(s => s.GetProperty("sentenceId").GetInt32()).ToArray();
        Assert.Equal(sentenceIds.Length, sentenceIds.Distinct().Count());
    }

    /// <summary>
    /// B-398: the natural translation is optional when adding a sentence and in the decode preview -
    /// the handlers always meant it (<c>?? ""</c>). Red if a field goes back to non-nullable (400 "field is required").
    /// </summary>
    [Fact]
    public async Task Natuerliche_Uebersetzung_Ist_Optional()
    {
        var father = await TestApi.AdultAsync(factory);
        var (route, exerciseId) = await CreateExerciseAsync(father);

        var weggelassen = await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences", new { learningSentence = "Hello." });
        Assert.Equal(HttpStatusCode.Created, weggelassen.StatusCode);
        Assert.Equal("", (await weggelassen.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("naturalTranslation").GetString());

        var ausdruecklichNull = await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "Bye.", naturalTranslation = (string?)null });
        Assert.Equal(HttpStatusCode.Created, ausdruecklichNull.StatusCode);

        var vorschau = await father.PostAsJsonAsync("/api/v1/creator/birkenbihl/decode",
            new { learningLang = "en", nativeLang = "de", learningSentence = "Hello." });
        Assert.Equal(HttpStatusCode.OK, vorschau.StatusCode);
    }

    [Fact]
    public async Task AddSentence_VerlinktBekannteWoerter_LaesstUnbekannteLeer()
    {
        var father = await TestApi.AdultAsync(factory);
        var (route, exerciseId) = await CreateExerciseAsync(father);
        var howId = await CreateVocabAsync(father, "How", "Wie");
        var areId = await CreateVocabAsync(father, "are", "bist");

        var res = await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "How are you?", naturalTranslation = "Wie geht es dir?" });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, body.GetProperty("sentenceId").GetInt32());
        var result = body.GetProperty("result").EnumerateArray().ToArray();
        Assert.Equal(3, result.Length);

        Assert.Equal("How", result[0].GetProperty("learningWord").GetString());
        Assert.Equal("Wie", result[0].GetProperty("gloss").GetString());
        Assert.Equal(howId, result[0].GetProperty("vocabularyId").GetInt32());
        Assert.Equal($"/api/v1/creator/vocabulary/{howId}", result[0].GetProperty("_self").GetString());

        Assert.Equal("bist", result[1].GetProperty("gloss").GetString());
        Assert.Equal(areId, result[1].GetProperty("vocabularyId").GetInt32());

        // "you" is not in the store → everything null.
        Assert.Equal("you", result[2].GetProperty("learningWord").GetString());
        Assert.True(IsNull(result[2], "gloss"));
        Assert.True(IsNull(result[2], "vocabularyId"));
        Assert.True(IsNull(result[2], "_self"));

        // Word ids are assigned uniquely across the exercise.
        Assert.Equal([1, 2, 3], result.Select(w => w.GetProperty("wordId").GetInt32()).ToArray());
    }

    [Fact]
    public async Task Homonym_LiefertKandidaten_UndWirdPerWortEndpunktKorrigiert()
    {
        var father = await TestApi.AdultAsync(factory);
        var (route, exerciseId) = await CreateExerciseAsync(father);
        var geldId = await CreateVocabAsync(father, "bank", "Bank");
        var uferId = await CreateVocabAsync(father, "bank", "Ufer");

        var add = await (await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "the bank", naturalTranslation = "das Ufer" })).Content.ReadFromJsonAsync<JsonElement>();
        var bank = add.GetProperty("result").EnumerateArray().Single(w => w.GetProperty("learningWord").GetString() == "bank");
        var wordId = bank.GetProperty("wordId").GetInt32();

        // Ambiguous → both cards as candidates.
        var candidates = bank.GetProperty("candidates").EnumerateArray().ToArray();
        Assert.Equal(2, candidates.Length);
        Assert.Contains(candidates, c => c.GetProperty("vocabularyId").GetInt32() == geldId);
        Assert.Contains(candidates, c => c.GetProperty("vocabularyId").GetInt32() == uferId);

        // The dedicated candidate endpoint returns both as well.
        var epCandidates = await (await father.GetAsync($"{route}/{exerciseId}/words/{wordId}/candidates"))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, epCandidates.EnumerateArray().Count());

        // Correct the wrong meaning specifically to "Ufer".
        var put = await father.PutAsJsonAsync($"{route}/{exerciseId}/words/{wordId}", new { vocabularyId = uferId });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var updated = await put.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Ufer", updated.GetProperty("gloss").GetString());
        Assert.Equal(uferId, updated.GetProperty("vocabularyId").GetInt32());

        // Persisted: reading the exercise again shows the correction.
        var config = (await (await father.GetAsync($"{route}/{exerciseId}")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("config");
        var stored = config.GetProperty("sentences").EnumerateArray().Single()
            .GetProperty("decoding").EnumerateArray().Single(w => w.GetProperty("wordId").GetInt32() == wordId);
        Assert.Equal("Ufer", stored.GetProperty("gloss").GetString());
        Assert.Equal(uferId, stored.GetProperty("vocabularyId").GetInt32());
    }

    [Fact]
    public async Task GleichesWort_InZweiSaetzen_HatEigeneWordId_UndWirdUnabhaengigGeaendert()
    {
        var father = await TestApi.AdultAsync(factory);
        var (route, exerciseId) = await CreateExerciseAsync(father);
        await CreateVocabAsync(father, "red", "rot");

        var s1 = await (await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "red apple", naturalTranslation = "roter Apfel" })).Content.ReadFromJsonAsync<JsonElement>();
        var s2 = await (await father.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "red car", naturalTranslation = "rotes Auto" })).Content.ReadFromJsonAsync<JsonElement>();

        int RedId(JsonElement s) => s.GetProperty("result").EnumerateArray()
            .Single(w => w.GetProperty("learningWord").GetString() == "red").GetProperty("wordId").GetInt32();
        var red1 = RedId(s1);
        var red2 = RedId(s2);
        Assert.NotEqual(red1, red2);

        // Set only the "red" in the second sentence to a free gloss (without a card).
        await father.PutAsJsonAsync($"{route}/{exerciseId}/words/{red2}", new { gloss = "ROT-FREI" });

        var config = (await (await father.GetAsync($"{route}/{exerciseId}")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("config");
        var allWords = config.GetProperty("sentences").EnumerateArray()
            .SelectMany(s => s.GetProperty("decoding").EnumerateArray()).ToArray();

        var w1 = allWords.Single(w => w.GetProperty("wordId").GetInt32() == red1);
        var w2 = allWords.Single(w => w.GetProperty("wordId").GetInt32() == red2);
        Assert.Equal("rot", w1.GetProperty("gloss").GetString());
        Assert.False(IsNull(w1, "vocabularyId"));
        Assert.Equal("ROT-FREI", w2.GetProperty("gloss").GetString());
        // A free gloss is now created in the store automatically & linked (its own entry, independent of w1).
        Assert.False(IsNull(w2, "vocabularyId"));
        Assert.NotEqual(w1.GetProperty("vocabularyId").GetInt32(), w2.GetProperty("vocabularyId").GetInt32());
    }

    [Fact]
    public async Task Decode_Zustandslos_LiefertTupelOhnePersistenz()
    {
        var father = await TestApi.AdultAsync(factory);
        var dogId = await CreateVocabAsync(father, "dog", "Hund");

        var res = await father.PostAsJsonAsync("/api/v1/creator/birkenbihl/decode", new
        {
            learningLang = "en",
            nativeLang = "de",
            learningSentence = "dog cat",
            naturalTranslation = "Hund Katze",
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();

        // Ephemeral: no stored ids.
        Assert.Equal(0, body.GetProperty("sentenceId").GetInt32());
        var result = body.GetProperty("result").EnumerateArray().ToArray();
        Assert.All(result, w => Assert.Equal(0, w.GetProperty("wordId").GetInt32()));

        Assert.Equal("Hund", result[0].GetProperty("gloss").GetString());
        Assert.Equal(dogId, result[0].GetProperty("vocabularyId").GetInt32());
        Assert.True(IsNull(result[1], "gloss"));
    }

    [Fact]
    public async Task Kind_KannKeinenSatzHinzufuegen_Liefert403()
    {
        var father = await TestApi.AdultAsync(factory);
        var (route, exerciseId) = await CreateExerciseAsync(father);

        var child = await TestApi.ChildAsync(factory);
        var res = await child.PostAsJsonAsync($"{route}/{exerciseId}/sentences",
            new { learningSentence = "How are you?", naturalTranslation = "Wie geht es dir?" });

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    /*
     * B-93: the exam question must not show less material than the practice card - both hang off the same
     * PositionPlayService.CardFacets projection, but the exam's TestItem used to drop the decoding on the
     * floor (B-78's own contract only carried it on PracticeCard/PreviewItem).
     */
    [Fact]
    public async Task PositionsTest_ZeigtDieselbeDekodierungWieDieUebungskarte()
    {
        var father = await TestApi.AdultAsync(factory);
        var route = await CreateSeriesUnitAsync(father);
        var createRes = await father.PostAsJsonAsync(route, new
        {
            title = "Satz",
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                learningLang = "en",
                nativeLang = "de",
                sentences = new[]
                {
                    new
                    {
                        sentenceId = 1,
                        learningSentence = "What is your name?",
                        naturalTranslation = "Wie heißt du?",
                        decoding = new[]
                        {
                            new { wordId = 1, learningWord = "What", gloss = "Was", vocabularyId = (int?)null },
                            new { wordId = 2, learningWord = "is", gloss = "ist", vocabularyId = (int?)null },
                        },
                    },
                },
            },
        });
        var exerciseId = (await createRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 0, useLeitner: false);
        var child = await TestApi.ChildAsync(factory);
        var baseUrl = $"/api/v1/student/study-plans/{planId}/positions/{positionId}/tests";
        var attemptId = await TestApi.IdWithKeyAsync(await child.PostAsJsonAsync(baseUrl, new { }), "attemptId");

        var next = await (await child.GetAsync($"{baseUrl}/{attemptId}/next")).Content.ReadFromJsonAsync<JsonElement>();
        var decoding = next.GetProperty("item").GetProperty("decoding").EnumerateArray().ToArray();
        Assert.Equal(2, decoding.Length);
        Assert.Equal("What", decoding[0].GetProperty("learningWord").GetString());
        Assert.Equal("Was", decoding[0].GetProperty("gloss").GetString());
        Assert.Equal("is", decoding[1].GetProperty("learningWord").GetString());
    }

    /*
     * B-108: the same failure class as B-93, one level up. PlanPositionsController already rejects an
     * unfulfillable requireTypedTest at the POSITION - but only when a supervisor later assigns this
     * default, not when the creator sets it here. Birkenbihl's IsTypedStage is constantly false, so
     * defaultRequireTypedTest: true can never score on this type.
     */
    [Fact]
    public async Task DefaultRequireTypedTest_AufEinemTypOhneGetippteStufe_WirdAbgewiesen()
    {
        var father = await TestApi.AdultAsync(factory);
        var route = await CreateSeriesUnitAsync(father);

        var create = await father.PostAsJsonAsync(route, new
        {
            title = "Birkenbihl",
            orderIndex = 1,
            rewardPoints = 10,
            defaultRequireTypedTest = true,
            config = new { learningLang = "en", nativeLang = "de" },
        });
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal("validation_error",
            (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // Not on PUT either: otherwise Update would let in exactly what Create rejects. Same route/series -
        // CreateExerciseAsync would spin up its own series and mismatch the ids used below.
        var validId = await TestApi.IdAsync(await father.PostAsJsonAsync(route, new
        {
            title = "Birkenbihl",
            orderIndex = 1,
            rewardPoints = 10,
            config = new { learningLang = "en", nativeLang = "de" },
        }));
        var update = await father.PutAsJsonAsync($"{route}/{validId}", new
        {
            title = "Birkenbihl",
            orderIndex = 1,
            rewardPoints = 10,
            defaultRequireTypedTest = true,
            config = new { learningLang = "en", nativeLang = "de" },
        });
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }
    // ---- B-648 -------------------------------------------------------------------------------------------------

    private static object TextConfig(string native, int? idWithGloss = null) => new
    {
        learningLang = "en",
        nativeLang = native,
        sentences = new[]
        {
            new
            {
                learningSentence = "Dogs bark loudly.",
                naturalTranslation = "Hunde bellen laut.",
                decoding = new object[]
                {
                    new { learningWord = "Dogs", gloss = "Hunde", vocabularyId = idWithGloss },
                    new { learningWord = "bark", gloss = "bellen" },
                    new { learningWord = "loudly", gloss = (string?)null },
                },
            },
        },
    };

    private static async Task<JsonElement[]> WordsAsync(HttpClient father, string route, int id) =>
        [.. (await (await father.GetAsync($"{route}/{id}")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("config").GetProperty("sentences")[0].GetProperty("decoding").EnumerateArray()];

    private static async Task<JsonElement[]> StoreAsync(HttpClient father, string native) =>
        [.. (await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary?sourceLanguage=en&targetLanguage={Uri.EscapeDataString(native)}&take=500"))
            .EnumerateArray()];

    // AK 2: red if NormalizeConfigAsync is removed (ids stay null) or GetOrCreate becomes a blind create (second replace
    // adds a second entry); the word without a gloss stays without id and without entry.
    [Fact]
    public async Task Anlegen_Und_Ersetzen_Verankern_Woerter_Mit_Glosse()
    {
        var father = await TestApi.AdultAsync(factory);
        var native = TestApi.UniqueName("n");
        var route = await CreateSeriesUnitAsync(father);
        var created = await father.PostAsJsonAsync(route, new { title = "Anker", orderIndex = 1, rewardPoints = 10, config = TextConfig(native) });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var words = await WordsAsync(father, route, id);
        Assert.False(IsNull(words[0], "vocabularyId"));
        Assert.False(IsNull(words[1], "vocabularyId"));
        Assert.True(IsNull(words[2], "vocabularyId"));
        var store = await StoreAsync(father, native);
        Assert.Equal(["Dogs=Hunde", "bark=bellen"], store.Select(v => $"{v.GetProperty("word").GetString()}={v.GetProperty("translation").GetString()}")
            .Order(StringComparer.Ordinal));

        // Replace with the form's shape (no ids) twice: the same entries are found again, nothing is added.
        foreach (var _ in Enumerable.Range(0, 2))
            (await father.PutAsJsonAsync($"{route}/{id}", new { title = "Anker", orderIndex = 1, rewardPoints = 10, config = TextConfig(native) }))
                .EnsureSuccessStatusCode();
        var after = await WordsAsync(father, route, id);
        Assert.Equal(words[0].GetProperty("vocabularyId").GetInt32(), after[0].GetProperty("vocabularyId").GetInt32());
        Assert.Equal(2, (await StoreAsync(father, native)).Length);
    }

    private async Task<(HttpClient Father, string Route, int ExerciseId, int WordId, int BaseId, string Native)> FormSetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var native = TestApi.UniqueName("n");
        var (route, id) = await CreateExerciseAsync(father, "en", native);
        var (baseId, _) = await TestApi.CreateStoreVocabAsync(father, "(to) be", "sein", src: "en", tgt: native);
        var added = await (await father.PostAsJsonAsync($"{route}/{id}/sentences", new { learningSentence = "It is late." }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var isWord = added.GetProperty("result").EnumerateArray().Single(w => w.GetProperty("learningWord").GetString() == "is");
        // The decoder suggests the stored base form for the unknown form.
        Assert.Equal(baseId, isWord.GetProperty("baseFormSuggestion").GetProperty("vocabularyId").GetInt32());
        return (father, route, id, isWord.GetProperty("wordId").GetInt32(), baseId, native);
    }

    // AK 3: red if the field is missing in the contract (400 unknown_field), BaseFormId is left out, or the form is
    // created twice on a second confirmation.
    [Fact]
    public async Task Grundform_Bestaetigen_Legt_Die_Form_Einmal_An_Und_Verknuepft()
    {
        var (father, route, id, wordId, baseId, native) = await FormSetupAsync();
        var body = new { baseForm = new { baseFormId = baseId, tense = "present", person = "3", number = "singular" } };

        var res = await father.PutAsJsonAsync($"{route}/{id}/words/{wordId}", body);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var word = await res.Content.ReadFromJsonAsync<JsonElement>();
        var formId = word.GetProperty("vocabularyId").GetInt32();
        var form = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary/{formId}");
        Assert.Equal(baseId, form.GetProperty("baseFormId").GetInt32());
        Assert.False(form.GetProperty("verb").GetProperty("isBaseForm").GetBoolean());
        Assert.Equal("present", form.GetProperty("verb").GetProperty("tense").GetString());
        Assert.Equal("Verb", form.GetProperty("partOfSpeech").GetString());

        var again = await (await father.PutAsJsonAsync($"{route}/{id}/words/{wordId}", body)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(formId, again.GetProperty("vocabularyId").GetInt32());
        Assert.Single(await StoreAsync(father, native), v => v.GetProperty("word").GetString() == "is");
    }

    // AK 3: red if the language-pair check is left out (a base form from another pair would be linked).
    [Fact]
    public async Task Grundform_Aus_Fremdem_Sprachpaar_Ist_Invalid_Reference()
    {
        var (father, route, id, wordId, _, _) = await FormSetupAsync();
        var (foreignId, _) = await TestApi.CreateStoreVocabAsync(father, "(to) be", "sein", src: "en", tgt: TestApi.UniqueName("x"));

        var res = await father.PutAsJsonAsync($"{route}/{id}/words/{wordId}", new { baseForm = new { baseFormId = foreignId } });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("invalid_reference", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
    // Review fix (B-648): the endpoint holds the decoder's rule for a base form. Red if the check goes - an inflected
    // form would become a base (chain), a noun a verb's infinitive.
    [Theory]
    [InlineData("inflected")]
    [InlineData("noun")]
    public async Task Grundform_Muss_Eine_Grundform_Sein(string kind)
    {
        var (father, route, id, wordId, baseId, native) = await FormSetupAsync();
        int candidate;
        if (kind == "noun")
        {
            (candidate, _) = await TestApi.CreateStoreVocabAsync(father, "beach", "Strand", src: "en", tgt: native);
            (await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{candidate}", new { partOfSpeech = "Noun" })).EnsureSuccessStatusCode();
        }
        else
        {
            var baseKey = (await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary/{baseId}")).GetProperty("key").GetString();
            var res0 = await father.PostAsJsonAsync("/api/v1/creator/vocabulary", new
            {
                sourceLanguage = "en",
                targetLanguage = native,
                word = "was",
                translation = "war",
                baseFormKey = baseKey,
            });
            candidate = (await res0.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        }

        var res = await father.PutAsJsonAsync($"{route}/{id}/words/{wordId}", new { baseForm = new { baseFormId = candidate } });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("validation_error", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    // Review fix (B-648): an existing entry with the same word and gloss that already belongs to another base form is
    // refused, not rewritten. Red if ConfirmFormAsync overwrites its verb details (Infinitive would name the new base
    // while BaseFormId kept the old one).
    [Fact]
    public async Task Fremd_Verknuepfte_Form_Wird_Nicht_Umgeschrieben()
    {
        var (father, route, id, wordId, baseId, native) = await FormSetupAsync();
        var (otherBase, otherKey) = await TestApi.CreateStoreVocabAsync(father, "(to) exist", "existieren", src: "en", tgt: native);
        var existing = (await (await father.PostAsJsonAsync("/api/v1/creator/vocabulary", new
        {
            sourceLanguage = "en",
            targetLanguage = native,
            word = "is",
            translation = "sein",
            baseFormKey = otherKey,
            partOfSpeech = "Verb",
            verb = new { isBaseForm = false, infinitive = "(to) exist" },
        })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var res = await father.PutAsJsonAsync($"{route}/{id}/words/{wordId}", new { baseForm = new { baseFormId = baseId } });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var stored = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary/{existing}");
        Assert.Equal(otherBase, stored.GetProperty("baseFormId").GetInt32());
        Assert.Equal("(to) exist", stored.GetProperty("verb").GetProperty("infinitive").GetString());
    }
}
