using System.Net.Http.Json;
using System.Text.Json;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-446 as rebuilt by B-647: the hint derived from a store entry is the article its German translation starts with - a
/// clue to the answer. <c>noun.article</c> describes the learnt word ("la" for "la ville") and only decides whether an
/// entry gets a hint at all. An article the asked word already starts with would repeat the prompt, so none is derived.
/// </summary>
public class VokabelTippTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Hint of the first card of a one-word exercise over a store entry, optionally with a noun article.</summary>
    private async Task<string?> HintAsync(string word, string translation, string src, string? article, string tgt = "de")
    {
        var father = await TestApi.AdultAsync(factory);
        var (id, _) = await TestApi.CreateStoreVocabAsync(father, word, translation, src: src, tgt: tgt);
        if (article is not null)
            (await father.PatchAsJsonAsync($"/api/v1/creator/vocabulary/{id}",
                new { partOfSpeech = "Noun", noun = new { article } })).EnsureSuccessStatusCode();
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Tipp") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", new
            {
                title = "Tipp",
                orderIndex = 1,
                rewardPoints = 10,
                config = new { direction = "front-to-back", refs = new[] { new { vocabularyId = id } } },
            }));
        // The choice: there the German side is the answer the article hints at. A writing stage asks the learnt word and
        // drops the hint with the turn (B-597).
        var data = await father.GetFromJsonAsync<JsonElement>(
            $"/api/v1/creator/exercises/{exerciseId}/preview?stage={(int)TestStage.MultipleChoice}");
        var hint = data.GetProperty("items").EnumerateArray().First().GetProperty("hint");
        return hint.ValueKind == JsonValueKind.Null ? null : hint.GetString();
    }

    // Red if the hint reads noun.article again: that is "la" now, the article of the question side.
    [Fact]
    public async Task Artikel_Der_Uebersetzung_Ist_Der_Tipp() =>
        Assert.Equal("die", await HintAsync($"la {TestApi.UniqueName("ville")}", "die Stadt", "fr", "la"));

    // Red if the translation is compared case-sensitively against the article table.
    [Fact]
    public async Task Gross_Geschriebener_Artikel_Der_Uebersetzung_Ist_Der_Tipp() =>
        Assert.Equal("die", await HintAsync($"la {TestApi.UniqueName("place")}", "Die Platz", "fr", "la"));

    // Red if the gate on noun.article goes: the stock is full of translations starting with an article, and running plans
    // must not sprout a hint on each of them because the field changed its meaning.
    [Fact]
    public async Task Ohne_Nomen_Artikel_Kein_Tipp() =>
        Assert.Null(await HintAsync($"la {TestApi.UniqueName("rue")}", "die Straße", "fr", null));

    // Red if the hint falls back to noun.article when the translation carries no article.
    [Fact]
    public async Task Uebersetzung_Ohne_Artikel_Gibt_Keinen_Tipp() =>
        Assert.Null(await HintAsync($"la {TestApi.UniqueName("gare")}", "Bahnhof", "fr", "la"));

    // Red if the prompt guard goes: a German entry asked with "die Burg" would get "die" as its hint.
    [Fact]
    public async Task Artikel_Den_Das_Fragewort_Traegt_Ist_Kein_Tipp() =>
        Assert.Null(await HintAsync($"die {TestApi.UniqueName("Burg")}", "die Festung", "de", "die"));

    // Red if the seed writes the German article again: noun.article describes the French word ("la", not "die").
    [Fact]
    public async Task Franzoesischer_Seed_Traegt_Den_Artikel_Des_Lernworts()
    {
        var father = await TestApi.AdultAsync(factory);
        var rows = await father.GetFromJsonAsync<JsonElement>("/api/v1/creator/vocabulary?sourceLanguage=fr&word=la%20ville");
        var entry = rows.EnumerateArray().Single(v => v.GetProperty("key").GetString() == "fr_la_ville_de_die_stadt");
        Assert.Equal("la", entry.GetProperty("noun").GetProperty("article").GetString());
        Assert.Equal("Feminine", entry.GetProperty("noun").GetProperty("genus").GetString());
    }
}
