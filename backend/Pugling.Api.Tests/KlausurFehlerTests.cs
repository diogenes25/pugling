using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-3203: the mistakes a supervisor enters from a corrected class test - free text with a kind and an optional exercise link,
/// readable and writable only by a supervisor of the child, bounded, and gone with the test while a deleted exercise only
/// loses the link.
/// </summary>
public class KlausurFehlerTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private async Task<(HttpClient Father, int ChildId, int TestId)> FreshTestAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Fehler-Kind"), pin = "8331" }));
        var created = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
            new { childId, title = "Arbeit 2", scheduledDate = Today.AddDays(-2) });
        var detail = await created.Content.ReadFromJsonAsync<JsonElement>();
        return (father, childId, detail.GetProperty("klassenarbeit").GetProperty("id").GetInt32());
    }

    private static string Url(int testId) => $"/api/v1/supervisor/class-tests/{testId}/errors";

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    /// <summary>
    /// Enter, list in entry order, delete; the exercise link carries the title. Red when the list loses its order, the
    /// title is not resolved, or the delete does not remove the row.
    /// </summary>
    [Fact]
    public async Task Fehler_Erfassen_Auflisten_Loeschen()
    {
        var (father, _, testId) = await FreshTestAsync();
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ("la table", "der Tisch"));
        var first = await father.PostAsJsonAsync(Url(testId), new { text = "  Akzent bei « é » vergessen ", art = "Spelling", exerciseId, itemIndex = 0 });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var one = await first.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Akzent bei « é » vergessen", one.GetProperty("text").GetString());
        Assert.Equal("Spelling", one.GetProperty("art").GetString());
        Assert.Equal(exerciseId, one.GetProperty("exerciseId").GetInt32());
        Assert.False(string.IsNullOrEmpty(one.GetProperty("exerciseTitle").GetString()));
        Assert.Equal(0, one.GetProperty("itemIndex").GetInt32());
        Assert.Equal(HttpStatusCode.Created, (await father.PostAsJsonAsync(Url(testId), new { text = "Aufgabe 4 nicht verstanden", art = "Other" })).StatusCode);

        var list = await (await father.GetAsync(Url(testId))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, list.GetArrayLength());
        Assert.Equal("Spelling", list[0].GetProperty("art").GetString());
        Assert.Equal(JsonValueKind.Null, list[1].GetProperty("exerciseId").ValueKind);

        var firstId = one.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"{Url(testId)}/{firstId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await father.DeleteAsync($"{Url(testId)}/{firstId}")).StatusCode);
        Assert.Equal(1, (await (await father.GetAsync(Url(testId))).Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
    }

    /// <summary>
    /// Empty or over-long text, an unknown kind, an itemIndex without an exercise, a missing exercise and the 101st mistake are
    /// refused with 400. Red when any of these checks is missing.
    /// </summary>
    [Fact]
    public async Task Ungueltige_Eingaben_Werden_Abgelehnt()
    {
        var (father, _, testId) = await FreshTestAsync();
        Assert.Equal("validation_error", await CodeAsync(await father.PostAsJsonAsync(Url(testId), new { text = "  ", art = "Spelling" })));
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync(Url(testId), new { text = new string('x', 501), art = "Content" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync(Url(testId), new { text = "x", art = "Quatsch" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync(Url(testId), new { text = "x", art = "Content", itemIndex = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync(Url(testId), new { text = "x", art = "Content", exerciseId = 0, itemIndex = -1 })).StatusCode);
        Assert.Equal("invalid_reference", await CodeAsync(await father.PostAsJsonAsync(Url(testId), new { text = "x", art = "Content", exerciseId = 999999 })));
        for (var i = 0; i < 100; i++)
            Assert.Equal(HttpStatusCode.Created, (await father.PostAsJsonAsync(Url(testId), new { text = $"Fehler {i}", art = "Content" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync(Url(testId), new { text = "zu viel", art = "Content" })).StatusCode);
    }

    /// <summary>
    /// A foreign supervisor and the child itself reach nothing; deleting the test removes its mistakes, deleting the exercise
    /// only the link. Red when the ownership check is missing, when the child may enter mistakes, or when the foreign keys
    /// do not cascade / set null.
    /// </summary>
    [Fact]
    public async Task Fremde_Und_Kind_Kommen_Nicht_Heran_Loeschen_Raeumt_Auf()
    {
        var (father, childId, testId) = await FreshTestAsync();
        Assert.Equal(HttpStatusCode.Created, (await father.PostAsJsonAsync(Url(testId), new { text = "x", art = "Content" })).StatusCode);

        var otherAdult = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremder"), pin = "8332" }));
        var stranger = await TestApi.AdultAsync(factory, otherAdult, "8332");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(Url(testId))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsJsonAsync(Url(testId), new { text = "x", art = "Content" })).StatusCode);
        var child = await TestApi.ChildAsync(factory, childId, "8331");
        Assert.Equal(HttpStatusCode.Forbidden, (await child.GetAsync(Url(testId))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PostAsJsonAsync(Url(testId), new { text = "x", art = "Content" })).StatusCode);

        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ("le chat", "die Katze"));
        var linked = await TestApi.IdAsync(await father.PostAsJsonAsync(Url(testId), new { text = "Katze", art = "Content", exerciseId }));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await db.Exercises.Where(e => e.Id == exerciseId).ExecuteDeleteAsync();
            var row = await db.KlassenarbeitFehlerListe.AsNoTracking().SingleAsync(f => f.Id == linked);
            Assert.Null(row.ExerciseId);
            Assert.Equal("Katze", row.Text);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"/api/v1/supervisor/class-tests/{testId}")).StatusCode);
        using var after = factory.Services.CreateScope();
        Assert.Equal(0, after.ServiceProvider.GetRequiredService<PuglingDbContext>().KlassenarbeitFehlerListe.Count(f => f.KlassenarbeitId == testId));
    }
}
