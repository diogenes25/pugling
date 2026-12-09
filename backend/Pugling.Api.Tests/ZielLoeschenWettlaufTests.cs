using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1530: deleting a build target (B-700) races a create that names it as target. The delete checks "no
/// prerequisites" and then removes; a prerequisite stored between the two would leave the delete to the foreign key
/// (<c>NoAction</c>) and end as a 500. Whatever the interleaving, the two requests must answer like one after the other.
/// </summary>
public class ZielLoeschenWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded check-then-delete loses at least once on this machine.</summary>
    private const int Rounds = 20;

    private static string Base(int seriesId, int unitId) =>
        $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary";

    private static object Body(string title, int? buildLevel = null, int? buildTargetExerciseId = null) => new
    {
        title,
        orderIndex = 1,
        rewardPoints = 10,
        config = new { direction = "front-to-back", sourceLang = "en", targetLang = "de", items = new[] { new { front = "hello", back = "hallo" } } },
        buildLevel,
        buildTargetExerciseId,
    };

    /// <summary>
    /// <c>POST X {target: T}</c> next to <c>DELETE T</c>. Either the create wins (201, the delete answers
    /// <c>409 exercise_is_build_target</c>) or the delete wins (204, the create answers <c>400 invalid_reference</c>
    /// for the vanished target). Red: the delete checks for prerequisites outside the build-path lock - one round
    /// answers 500.
    /// </summary>
    [Fact]
    public async Task Ziel_Loeschen_Neben_Vorstufe_Anlegen_Endet_Nie_Im_500()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(creator, await TestApi.DefaultSubjectIdAsync(creator));
        for (var round = 0; round < Rounds; round++)
        {
            var t = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("T")));
            var create = creator.PostAsJsonAsync(Base(seriesId, unitId), Body("X", 1, t));
            var delete = creator.DeleteAsync($"{Base(seriesId, unitId)}/{t}");
            var (created, deleted) = (await create, await delete);

            if (created.IsSuccessStatusCode)
            {
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
                Assert.Equal(HttpStatusCode.Conflict, deleted.StatusCode);
                Assert.Equal("exercise_is_build_target", await CodeAsync(deleted));
                Assert.Equal(HttpStatusCode.OK, (await creator.GetAsync($"{Base(seriesId, unitId)}/{t}")).StatusCode);
            }
            else
            {
                Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);
                Assert.Equal("invalid_reference", await CodeAsync(created));
            }
        }
    }

    /// <summary>
    /// The lock is a transaction, so the delete under it must also commit: a 204 means the exercise is gone on the
    /// next read. Red: the commit after the delete's save left out - the delete would roll back with the disposed
    /// transaction while the client heard "deleted".
    /// </summary>
    [Fact]
    public async Task Geloeschte_Uebung_Bleibt_Geloescht()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(creator, await TestApi.DefaultSubjectIdAsync(creator));
        var t = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("T")));

        Assert.Equal(HttpStatusCode.NoContent, (await creator.DeleteAsync($"{Base(seriesId, unitId)}/{t}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await creator.GetAsync($"{Base(seriesId, unitId)}/{t}")).StatusCode);
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
}
