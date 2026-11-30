using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-647: <c>?incomplete=true</c> follows decision 2 of B-646 per part of speech and per (source) language, noun details
/// describe the learnt word (with a Latin genitive), and the store refuses a word whose leading article contradicts
/// <c>noun.article</c>. Each entry carries a unique marker in its word, so the filter is read only over this test's rows.
/// </summary>
public class VokabelVollstaendigTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static async Task<HttpResponseMessage> PostAsync(HttpClient c, object body) =>
        await c.PostAsJsonAsync("/api/v1/creator/vocabulary", body);

    private static async Task CreateAsync(HttpClient c, object body) => (await PostAsync(c, body)).EnsureSuccessStatusCode();

    private static async Task AssertProblemAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        Assert.Equal(status, res.StatusCode);
        Assert.Equal(code, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private static async Task<List<string>> IncompleteWordsAsync(HttpClient c, string marker, string extra = "")
    {
        var rows = await c.GetFromJsonAsync<JsonElement>(
            $"/api/v1/creator/vocabulary?incomplete=true&word={Uri.EscapeDataString(marker)}&take=500{extra}");
        return [.. rows.EnumerateArray().Select(v => v.GetProperty("word").GetString()!)];
    }

    // One complete and one incomplete entry per part of speech and language rule. Each "incomplete" row is red when its
    // condition is dropped from VocabularyGrammar.IsIncomplete; each "complete" row is red when the rule demands more
    // than decision 2 (for example the article of an English noun, or a plural of a Latin one).
    [Fact]
    public async Task Incomplete_Folgt_Der_Definition_Je_Wortart_Und_Sprache()
    {
        var father = await TestApi.AdultAsync(factory);
        var m = TestApi.UniqueName("vk");
        string W(string name) => $"{name}{m}";
        object Entry(string lang, string word, string? pos, object? noun = null, object? verb = null, string translation = "x",
            string? baseFormKey = null) =>
            new { sourceLanguage = lang, targetLanguage = "de", word, translation, partOfSpeech = pos, noun, verb, baseFormKey };

        await CreateAsync(father, Entry("fr", W("frComplete"), "Noun", new { article = "la", genus = "Feminine", plural = "les x" }));
        await CreateAsync(father, Entry("fr", W("frNoGenus"), "Noun", new { article = "la", plural = "les x" }));
        await CreateAsync(father, Entry("fr", W("frNoArticle"), "Noun", new { genus = "Feminine", plural = "les x" }));
        await CreateAsync(father, Entry("fr", W("frNoPlural"), "Noun", new { article = "la", genus = "Feminine" }));
        await CreateAsync(father, Entry("fr", W("frNoNoun"), "Noun"));
        await CreateAsync(father, Entry("en", W("enComplete"), "Noun", new { plural = "xs" }));
        await CreateAsync(father, Entry("en", W("enNoPlural"), "Noun", new { article = "the" }));
        await CreateAsync(father, Entry("la", W("laComplete"), "Noun", new { genus = "Masculine", genitive = "patris" }));
        await CreateAsync(father, Entry("la", W("laNoGenitive"), "Noun", new { genus = "Masculine", plural = "patres" }));
        await CreateAsync(father, Entry("la", W("laNoGenus"), "Noun", new { genitive = "patris" }));
        await CreateAsync(father, Entry("en", W("verbBase"), "Verb", verb: new { isBaseForm = true }));
        await CreateAsync(father, Entry("en", W("verbNone"), "Verb"));
        await CreateAsync(father, Entry("en", W("verbFormOrphan"), "Verb", verb: new { isBaseForm = false, tense = "past" }));
        var baseKey = (await (await PostAsync(father, Entry("en", W("verbRoot"), "Verb", verb: new { isBaseForm = true })))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString();
        await CreateAsync(father, Entry("en", W("verbFormLinked"), "Verb", verb: new { isBaseForm = false, tense = "past" },
            baseFormKey: baseKey));
        await CreateAsync(father, Entry("en", W("adjective"), "Adjective"));
        await CreateAsync(father, Entry("en", W("phrase"), "Phrase"));
        await CreateAsync(father, Entry("en", W("other"), null));
        await CreateAsync(father, Entry("en", W("untranslated"), "Adjective", translation: ""));

        var incomplete = await IncompleteWordsAsync(father, m);

        Assert.Equal(
            new[] { "enNoPlural", "frNoArticle", "frNoGenus", "frNoNoun", "frNoPlural", "laNoGenitive", "laNoGenus", "other",
                "untranslated", "verbFormOrphan", "verbNone" }.Select(W).Order(StringComparer.Ordinal),
            incomplete.Order(StringComparer.Ordinal));
    }

    // Red if the in-memory filter pages before narrowing, or the total is counted over the unfiltered query.
    [Fact]
    public async Task Incomplete_Zaehlt_Und_Blaettert_Ueber_Die_Gefilterten_Zeilen()
    {
        var father = await TestApi.AdultAsync(factory);
        var m = TestApi.UniqueName("vp");
        foreach (var i in Enumerable.Range(0, 3))
            await CreateAsync(father, new { sourceLanguage = "en", targetLanguage = "de", word = $"open{i}{m}", translation = "x" });
        await CreateAsync(father, new { sourceLanguage = "en", targetLanguage = "de", word = $"done{m}", translation = "x", partOfSpeech = "Adverb" });

        var res = await father.GetAsync($"/api/v1/creator/vocabulary?incomplete=true&word={Uri.EscapeDataString(m)}&take=2&skip=1&sort=word");
        res.EnsureSuccessStatusCode();
        var page = await res.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("3", res.Headers.GetValues("X-Total-Count").Single());
        Assert.Equal([$"open1{m}", $"open2{m}"], page.EnumerateArray().Select(v => v.GetProperty("word").GetString()));
    }

    // Red if Genitive is missing from the contract (400 unknown_field) or not persisted in the noun JSON.
    [Fact]
    public async Task Genitiv_Wird_Gespeichert_Und_Zurueckgelesen()
    {
        var father = await TestApi.AdultAsync(factory);
        var res = await PostAsync(father, new
        {
            sourceLanguage = "la",
            targetLanguage = "de",
            word = TestApi.UniqueName("pater"),
            translation = "der Vater",
            partOfSpeech = "Noun",
            noun = new { genus = "Masculine", genitive = "patris" },
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var read = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary/{id}");
        Assert.Equal("patris", read.GetProperty("noun").GetProperty("genitive").GetString());
    }

    // Red if the conflict check is removed from create: "la" in the word and "le" declared would both be stored.
    [Fact]
    public async Task Widerspruechlicher_Artikel_Wird_Beim_Anlegen_Abgewiesen()
    {
        var father = await TestApi.AdultAsync(factory);
        var res = await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word = $"la {TestApi.UniqueName("ville")}",
            translation = "die Stadt",
            partOfSpeech = "Noun",
            noun = new { article = "le" },
        });
        await AssertProblemAsync(res, HttpStatusCode.BadRequest, "validation_error");
    }

    // The matching article, the elided one for "le"/"la", and a capitalized word pass. Red if the elision rule goes
    // ("l'ami" with "le"), or the check starts comparing the declared article against the raw, unfolded word.
    [Theory]
    [InlineData("La ville", "la")]
    [InlineData("l’école", "la")]
    [InlineData("l'ami", "l'")]
    [InlineData("l'ami", "le")]
    public async Task Passender_Artikel_Wird_Angenommen(string word, string article)
    {
        var father = await TestApi.AdultAsync(factory);
        var res = await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word = $"{word} {TestApi.UniqueName("w")}",
            translation = "x",
            partOfSpeech = "Noun",
            noun = new { article },
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }

    // A capitalized article and a typographic apostrophe are still the word's article, so a different declared one is a
    // contradiction. Red if LeadingArticle stops folding case ("La" would be no article) or apostrophes ("l’" neither).
    [Theory]
    [InlineData("La gare", "le")]
    [InlineData("l’hôtel", "les")]
    public async Task Gefalteter_Artikel_Im_Wort_Widerspricht_Trotzdem(string word, string article)
    {
        var father = await TestApi.AdultAsync(factory);
        var res = await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word = $"{word} {TestApi.UniqueName("w")}",
            translation = "x",
            partOfSpeech = "Noun",
            noun = new { article },
        });
        await AssertProblemAsync(res, HttpStatusCode.BadRequest, "validation_error");
    }

    // PATCH checks the state after the change: only the word moves onto another article. Red if the check reads the
    // dto alone (no noun sent) or runs before the merge with the stored entry.
    [Fact]
    public async Task Widerspruch_Durch_Patch_Nur_Des_Wortes_Wird_Abgewiesen()
    {
        var father = await TestApi.AdultAsync(factory);
        var u = TestApi.UniqueName("rue");
        var created = await (await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word = $"la {u}",
            translation = "die Straße",
            partOfSpeech = "Noun",
            noun = new { article = "la" },
        })).Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var res = await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{id}", new { word = $"le {u}" });

        await AssertProblemAsync(res, HttpStatusCode.BadRequest, "validation_error");
    }

    // Stock from before B-647 carries the German article in noun.article ("die" on "la ville"). A PATCH of the translation
    // alone must still go through. Red if the article check runs on every PATCH instead of only when word, source
    // language or noun change.
    [Fact]
    public async Task Altbestand_Mit_Deutschem_Artikel_Laesst_Sich_Ohne_Nomen_Patchen()
    {
        var father = await TestApi.AdultAsync(factory);
        var u = TestApi.UniqueName("ville");
        var created = await (await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word = $"la {u}",
            translation = "die Stadt",
            partOfSpeech = "Noun",
            noun = new { article = "la" },
        })).Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();
        using (var scope = factory.Services.CreateScope())
        {
            // The API refuses this state since B-647; only the existing stock still has it.
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var vocab = await db.Vocabularies.SingleAsync(v => v.Id == id);
            vocab.Noun = new NounInfo { Article = "die" };
            await db.SaveChangesAsync();
        }

        // The API caller sends only the translation; the edit form (VaterVocab.save) resends word and noun unchanged.
        // Red if the check refuses the stored contradiction instead of only a new one.
        var res = await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{id}", new { translation = "die Großstadt" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var form = await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{id}",
            new { word = $"la {u}", translation = "die Weltstadt", noun = new { article = "die" } });

        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        Assert.Equal("die Weltstadt", (await form.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("translation").GetString());
    }

    // The article alone moves onto a contradiction. Red if the check stops seeing a changed noun (only the word counted).
    [Fact]
    public async Task Widerspruch_Durch_Patch_Nur_Des_Artikels_Wird_Abgewiesen()
    {
        var father = await TestApi.AdultAsync(factory);
        var u = TestApi.UniqueName("rue");
        var created = await (await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word = $"la {u}",
            translation = "die Straße",
            partOfSpeech = "Noun",
            noun = new { article = "la" },
        })).Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var res = await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{id}", new { noun = new { article = "le" } });

        await AssertProblemAsync(res, HttpStatusCode.BadRequest, "validation_error");
    }

    // The batch saves later items through the same context: a refused item must not ride along. Red if the check runs
    // after the tracked entity is changed (the refused word would be saved with the next item).
    [Fact]
    public async Task Abgewiesener_Batch_Eintrag_Wird_Nicht_Mitgespeichert()
    {
        var father = await TestApi.AdultAsync(factory);
        var u = TestApi.UniqueName("mer");
        async Task<int> NewAsync(string word) => (await (await PostAsync(father, new
        {
            sourceLanguage = "fr",
            targetLanguage = "de",
            word,
            translation = "x",
            partOfSpeech = "Noun",
            noun = new { article = "la" },
        })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var refused = await NewAsync($"la {u}");
        var other = await NewAsync($"la autre{u}");

        var res = await father.PatchAsJsonAsync("/api/v1/creator/vocabulary/batch", new object[]
        {
            new { id = refused, word = $"le {u}" },
            new { id = other, translation = "y" },
        });
        res.EnsureSuccessStatusCode();

        var read = await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary/{refused}");
        Assert.Equal($"la {u}", read.GetProperty("word").GetString());
    }
}
