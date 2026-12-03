using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-860: the one-level rule of the build path (B-700) must hold under two simultaneous edits, not only for one edit
/// at a time. Two PUTs that each pass the check on their own (<c>X → T</c> and <c>T → Y</c>; <c>A → B</c> and
/// <c>B → A</c>) must not both land: the stored state would be a chain or a cycle the check exists to forbid.
/// </summary>
public class AufbauStufeWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    /// <summary>Rounds per race; enough that an unguarded check-then-write loses at least once on this machine.</summary>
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

    /// <summary>Counts the exercises whose target is itself a prerequisite: a chain or a cycle, zero when the rule holds.</summary>
    private int TwoLevelLinks(IReadOnlyCollection<int> ids)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        return db.Exercises.AsNoTracking()
            .Count(e => ids.Contains(e.Id) && e.BuildTarget != null && e.BuildTarget.BuildTargetExerciseId != null);
    }

    /// <summary>
    /// <c>PUT X {target: T}</c> and <c>PUT T {target: Y}</c> at once. Exactly one may win; the other answers 400. Red:
    /// the rule checked only before the write - measured before the fix, see the story's Verlauf.
    /// </summary>
    [Fact]
    public async Task Gleichzeitige_Bearbeitungen_Bauen_Keine_Kette()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(creator, await TestApi.DefaultSubjectIdAsync(creator));
        var ids = new List<int>();
        for (var round = 0; round < Rounds; round++)
        {
            var x = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("X")));
            var t = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("T")));
            var y = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("Y")));
            ids.AddRange([x, t, y]);
            var answers = await Task.WhenAll(
                creator.PutAsJsonAsync($"{Base(seriesId, unitId)}/{x}", Body("X", 1, t)),
                creator.PutAsJsonAsync($"{Base(seriesId, unitId)}/{t}", Body("T", 1, y)));
            // Whatever the interleaving, exactly one edit lands: each is valid alone, not both together.
            Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
            await AssertLosersAsync(answers);
        }
        Assert.Equal(0, TwoLevelLinks(ids));
    }

    /// <summary>
    /// The create path is the second writer of the target: <c>POST X {target: T}</c> next to <c>PUT T {target: Y}</c>.
    /// Red: the lock taken in Update only.
    /// </summary>
    [Fact]
    public async Task Gleichzeitiges_Anlegen_Und_Bearbeiten_Bauen_Keine_Kette()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(creator, await TestApi.DefaultSubjectIdAsync(creator));
        var ids = new List<int>();
        for (var round = 0; round < Rounds; round++)
        {
            var t = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("T")));
            var y = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("Y")));
            ids.AddRange([t, y]);
            var answers = await Task.WhenAll(
                creator.PostAsJsonAsync(Base(seriesId, unitId), Body("X", 1, t)),
                creator.PutAsJsonAsync($"{Base(seriesId, unitId)}/{t}", Body("T", 1, y)));
            Assert.Single(answers, a => a.IsSuccessStatusCode);
            await AssertLosersAsync(answers);
            if (answers[0].IsSuccessStatusCode) ids.Add(await TestApi.IdAsync(answers[0]));
        }
        Assert.Equal(0, TwoLevelLinks(ids));
    }

    /// <summary>
    /// The lock is a transaction, so a write under it must also commit: a PUT that sets a target answers 200 and the
    /// target is there on the next read, in a fresh scope. Red: the commit after the PUT's save left out - the edit would
    /// roll back with the disposed transaction while the client heard "saved".
    /// </summary>
    [Fact]
    public async Task Bearbeitung_Mit_Ziel_Bleibt_Gespeichert()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(creator, await TestApi.DefaultSubjectIdAsync(creator));
        var t = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("T")));
        var x = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("X")));

        var put = await creator.PutAsJsonAsync($"{Base(seriesId, unitId)}/{x}", Body("X geändert", 2, t));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var read = await creator.GetFromJsonAsync<JsonElement>($"{Base(seriesId, unitId)}/{x}");
        Assert.Equal("X geändert", read.GetProperty("title").GetString());
        Assert.Equal(2, read.GetProperty("buildLevel").GetInt32());
        Assert.Equal(t, read.GetProperty("buildTargetExerciseId").GetInt32());
    }

    /// <summary>The losing edit hears the same thing as an edit sent after the winner: 400 validation_error.</summary>
    private static async Task AssertLosersAsync(IEnumerable<HttpResponseMessage> answers)
    {
        foreach (var r in answers.Where(r => !r.IsSuccessStatusCode))
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("validation_error", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }
    }

    /// <summary><c>PUT A {target: B}</c> and <c>PUT B {target: A}</c> at once must not store a cycle.</summary>
    [Fact]
    public async Task Gleichzeitige_Bearbeitungen_Bauen_Keinen_Kreis()
    {
        var creator = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(creator, await TestApi.DefaultSubjectIdAsync(creator));
        var ids = new List<int>();
        for (var round = 0; round < Rounds; round++)
        {
            var a = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("A")));
            var b = await TestApi.IdAsync(await creator.PostAsJsonAsync(Base(seriesId, unitId), Body("B")));
            ids.AddRange([a, b]);
            var answers = await Task.WhenAll(
                creator.PutAsJsonAsync($"{Base(seriesId, unitId)}/{a}", Body("A", 1, b)),
                creator.PutAsJsonAsync($"{Base(seriesId, unitId)}/{b}", Body("B", 1, a)));
            Assert.Single(answers, r => r.StatusCode == HttpStatusCode.OK);
            await AssertLosersAsync(answers);
        }
        Assert.Equal(0, TwoLevelLinks(ids));
    }
}
