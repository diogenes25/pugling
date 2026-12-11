using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1420: the cloze-text store checks the store ids of a gap's word-for-word decoding like the cloze exercise does
/// (<c>VocabularyIdsProblemAsync</c>, B-386/B-387). The store is never played, but an id that points nowhere would leave
/// the link dangling, and the editor sends it back unchanged.
/// </summary>
public class ClozeTextDecodingIdsTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static object Body(int? vocabularyId) => new
    {
        key = $"cz_ids_{Guid.NewGuid():N}",
        title = "Heimweg",
        sourceLanguage = "en",
        targetLanguage = "de",
        text = "Tom runs {{1}}.",
        gaps = new[]
        {
            new
            {
                index = 1,
                answer = "home",
                decoding = new[] { new { wordId = 0, learningWord = "home", gloss = "heim", vocabularyId } },
            },
        },
    };

    private static object Gaps(int? vocabularyId) => new
    {
        gaps = new[]
        {
            new
            {
                index = 1,
                answer = "home",
                decoding = new[] { new { wordId = 0, learningWord = "home", gloss = "heim", vocabularyId } },
            },
        },
    };

    private static async Task<string?> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Anlegen_prueft_die_Ids_der_Dekodierung()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (vocabId, _) = await TestApi.CreateStoreVocabAsync(creator, TestApi.UniqueName("home"), "heim");

        var unknown = await creator.PostAsJsonAsync("/api/v1/creator/cloze-texts", Body(int.MaxValue));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("invalid_reference", await CodeAsync(unknown));

        var malformed = await creator.PostAsJsonAsync("/api/v1/creator/cloze-texts", Body(0));
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal("validation_error", await CodeAsync(malformed));

        var valid = await creator.PostAsJsonAsync("/api/v1/creator/cloze-texts", Body(vocabId));
        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
    }

    [Fact]
    public async Task Aendern_prueft_die_Ids_der_Dekodierung()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (vocabId, _) = await TestApi.CreateStoreVocabAsync(creator, TestApi.UniqueName("home"), "heim");
        var id = await TestApi.IdAsync(await creator.PostAsJsonAsync("/api/v1/creator/cloze-texts", Body(null)));

        var unknown = await creator.PatchAsJsonAsync($"/api/v1/creator/cloze-texts/{id}", Gaps(int.MaxValue));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("invalid_reference", await CodeAsync(unknown));

        var malformed = await creator.PatchAsJsonAsync($"/api/v1/creator/cloze-texts/{id}", Gaps(-1));
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal("validation_error", await CodeAsync(malformed));

        var valid = await creator.PatchAsJsonAsync($"/api/v1/creator/cloze-texts/{id}", Gaps(vocabId));
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
    }
}
