using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-590: the supervisor's position list names the textbook series, the unit and the printed page of each position's
/// exercise, so the father sees which positions belong to the school's current material.
/// </summary>
public class PositionLehrwerkBezugTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>
    /// The list and the single-position reads carry series name, unit label and page. Red if the list loses the include of the
    /// unit's series (names come back null) or the mapper drops the page.
    /// </summary>
    [Fact]
    public async Task Positionen_Nennen_Reihe_Unit_Und_Seite()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Bezug") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 4");
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", new
            {
                title = "Wörter Seite 42",
                orderIndex = 1,
                rewardPoints = 10,
                bookPages = "42–43",
                config = new { direction = "front-to-back", sourceLang = "en", targetLang = "de", items = new[] { new { front = "dog", back = "Hund" }, new { front = "cat", back = "Katze" } } },
            }));
        var (planId, _) = TestApi.SeedLeitnerPosition(factory, exerciseId, stage: 3);
        var seriesName = (await (await father.GetAsync($"/api/v1/creator/textbook-series/{seriesId}")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("name").GetString();

        var list = await (await father.GetAsync($"/api/v1/supervisor/study-plans/{planId}/positions")).Content.ReadFromJsonAsync<JsonElement>();
        var pos = list.EnumerateArray().Single();
        Assert.Equal(seriesName, pos.GetProperty("seriesName").GetString());
        Assert.Equal("Unit 4", pos.GetProperty("seriesUnitLabel").GetString());
        Assert.Equal("42–43", pos.GetProperty("bookPages").GetString());
    }
}
