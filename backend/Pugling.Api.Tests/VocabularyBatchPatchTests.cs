using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1222: a batch PATCH entry that is refused (its own base form, an unknown base form key) changes nothing. The batch
/// shares one context, so a refusal after the tracked entity was changed got saved by the next entry's SaveChanges -
/// reported as error, stored anyway.
/// </summary>
public class VocabularyBatchPatchTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static async Task<JsonElement> GetAsync(HttpClient father, int id) =>
        await father.GetFromJsonAsync<JsonElement>($"/api/v1/creator/vocabulary/{id}");

    [Theory]
    [InlineData("own")]
    [InlineData("unknown")]
    public async Task Abgewiesener_Eintrag_bleibt_unveraendert_auch_wenn_ein_spaeterer_speichert(string refusal)
    {
        var father = await TestApi.AdultAsync(factory);
        var (a, aKey) = await TestApi.CreateStoreVocabAsync(father, TestApi.UniqueName("alt"), "alt");
        var (b, _) = await TestApi.CreateStoreVocabAsync(father, TestApi.UniqueName("andere"), "andere");
        var baseFormKey = refusal == "own" ? aKey : "gibt-es-nicht-" + Guid.NewGuid().ToString("N");

        var res = await father.PatchAsJsonAsync("/api/v1/creator/vocabulary/batch", new object[]
        {
            new { id = a, word = "neu", translation = "neu", baseFormKey },
            new { id = b, translation = "geändert" },
        });
        res.EnsureSuccessStatusCode();
        var results = (await res.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();

        Assert.Equal("Error", results[0].GetProperty("status").GetString());
        Assert.Equal("Updated", results[1].GetProperty("status").GetString());
        var stored = await GetAsync(father, a);
        Assert.NotEqual("neu", stored.GetProperty("word").GetString());
        Assert.Equal("alt", stored.GetProperty("translation").GetString());
        Assert.Equal("geändert", (await GetAsync(father, b)).GetProperty("translation").GetString());
    }
}
