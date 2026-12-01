using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1221: anchoring a glossed Birkenbihl word (create, replace, free gloss on the word endpoint) takes the entry the
/// decoder's folded search finds before it creates one - "ville"/"Stadt" is the stored "la ville"/"die Stadt", not a second
/// entry beside it. Confirming an inflected form finds its earlier entry whatever the case of its first letter.
/// </summary>
public class BirkenbihlAnchorTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    // Letters only, so the word stays one token of the decoder.
    private static string Letters() => new([.. Guid.NewGuid().ToString("N").Where(char.IsLetter).Take(6)]);

    private static async Task<string> RouteAsync(HttpClient father)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Birkenbihl-Anker") }));
        var seriesId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/textbook-series",
            new { name = TestApi.UniqueName("Anker-Reihe"), subjectId }));
        var unitId = await TestApi.IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units",
            new { label = "Lektion 1", orderIndex = 1 }));
        return $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/birkenbihl";
    }

    private static object Payload(string word, string? gloss) => new
    {
        title = "Anker",
        orderIndex = 1,
        rewardPoints = 10,
        config = new
        {
            learningLang = "fr",
            nativeLang = "de",
            sentences = new[]
            {
                new
                {
                    learningSentence = $"Une {word}.", naturalTranslation = "",
                    decoding = new object[] { new { learningWord = "Une", gloss = (string?)null }, new { learningWord = word, gloss } },
                },
            },
        },
    };

    private static async Task<JsonElement[]> WordsAsync(HttpClient father, string route, int id) =>
        [.. (await father.GetFromJsonAsync<JsonElement>($"{route}/{id}"))
            .GetProperty("config").GetProperty("sentences")[0].GetProperty("decoding").EnumerateArray()];

    private static async Task<int> StoreCountAsync(HttpClient father, string word) =>
        (await father.GetFromJsonAsync<JsonElement>(
            $"/api/v1/creator/vocabulary?sourceLanguage=fr&targetLanguage=de&search={Uri.EscapeDataString(word)}&take=50"))
        .GetArrayLength();

    // Red if NormalizeConfigAsync creates by the spelling as written (a second entry "ville"/"Stadt" beside "la ville").
    [Fact]
    public async Task Anlegen_verankert_am_gespeicherten_Eintrag_mit_Artikel()
    {
        var father = await TestApi.AdultAsync(factory);
        var word = "ville" + Letters();
        var (storedId, _) = await TestApi.CreateStoreVocabAsync(father, $"la {word}", $"die Stadt{word}", src: "fr", tgt: "de");
        var route = await RouteAsync(father);

        var id = await TestApi.IdAsync(await father.PostAsJsonAsync(route, Payload(word, $"Stadt{word}")));

        Assert.Equal(storedId, (await WordsAsync(father, route, id))[1].GetProperty("vocabularyId").GetInt32());
        Assert.Equal(1, await StoreCountAsync(father, word));
    }

    // Red if the free gloss on the word endpoint still creates by the spelling as written.
    [Fact]
    public async Task Freie_Glosse_am_Wort_verankert_am_gespeicherten_Eintrag_mit_Artikel()
    {
        var father = await TestApi.AdultAsync(factory);
        var word = "ville" + Letters();
        var (storedId, _) = await TestApi.CreateStoreVocabAsync(father, $"la {word}", $"die Stadt{word}", src: "fr", tgt: "de");
        var route = await RouteAsync(father);
        var id = await TestApi.IdAsync(await father.PostAsJsonAsync(route, Payload(word, null)));
        var wordId = (await WordsAsync(father, route, id))[1].GetProperty("wordId").GetInt32();

        var res = await father.PutAsJsonAsync($"{route}/{id}/words/{wordId}", new { gloss = $"Stadt{word}" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(storedId, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("vocabularyId").GetInt32());
        Assert.Equal(1, await StoreCountAsync(father, word));
    }

    // A gloss that means something else is another word: the folded hit is no match, the entry is created as written.
    // Red if the anchoring links any folded hit regardless of its meaning.
    [Fact]
    public async Task Andere_Bedeutung_legt_einen_eigenen_Eintrag_an()
    {
        var father = await TestApi.AdultAsync(factory);
        var word = "ville" + Letters();
        var (storedId, _) = await TestApi.CreateStoreVocabAsync(father, $"la {word}", $"die Stadt{word}", src: "fr", tgt: "de");
        var route = await RouteAsync(father);

        var id = await TestApi.IdAsync(await father.PostAsJsonAsync(route, Payload(word, $"Dorf{word}")));

        Assert.NotEqual(storedId, (await WordsAsync(father, route, id))[1].GetProperty("vocabularyId").GetInt32());
        Assert.Equal(2, await StoreCountAsync(father, word));
    }

    /// <summary>
    /// The confirmed form was first stored as it stood at the start of a sentence ("Étaitxy"). A second confirmation of
    /// "étaitxy" without a gloss must find it: SQLite's lower() folds ASCII only, so "É" never met "é" in the query, and
    /// with the base form's gloss ("sein" instead of "war") the store's identity did not match either - a second entry.
    /// </summary>
    [Fact]
    public async Task Zweites_Bestaetigen_findet_die_Form_trotz_grossem_Akzentbuchstaben()
    {
        var father = await TestApi.AdultAsync(factory);
        var suffix = Letters();
        var (baseId, _) = await TestApi.CreateStoreVocabAsync(father, $"être{suffix}", $"sein{suffix}", src: "fr", tgt: "de");
        var route = await RouteAsync(father);
        var id = await TestApi.IdAsync(await father.PostAsJsonAsync(route, new
        {
            title = "Anker",
            orderIndex = 1,
            rewardPoints = 10,
            config = new
            {
                learningLang = "fr",
                nativeLang = "de",
                sentences = new[]
                {
                    new { learningSentence = "x", naturalTranslation = "",
                        decoding = new object[] { new { learningWord = $"Était{suffix}", gloss = (string?)null } } },
                    new { learningSentence = "y", naturalTranslation = "",
                        decoding = new object[] { new { learningWord = $"était{suffix}", gloss = (string?)null } } },
                },
            },
        }));
        var config = (await father.GetFromJsonAsync<JsonElement>($"{route}/{id}")).GetProperty("config").GetProperty("sentences");
        var first = config[0].GetProperty("decoding")[0].GetProperty("wordId").GetInt32();
        var second = config[1].GetProperty("decoding")[0].GetProperty("wordId").GetInt32();

        var a = await (await father.PutAsJsonAsync($"{route}/{id}/words/{first}",
            new { gloss = $"war{suffix}", baseForm = new { baseFormId = baseId } })).Content.ReadFromJsonAsync<JsonElement>();
        var b = await (await father.PutAsJsonAsync($"{route}/{id}/words/{second}",
            new { baseForm = new { baseFormId = baseId } })).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(a.GetProperty("vocabularyId").GetInt32(), b.GetProperty("vocabularyId").GetInt32());
    }
}
