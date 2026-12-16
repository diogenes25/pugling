using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1731, B-1733, B-1742: a writer reads or checks a row outside the write lock, the row's owner deletes it in between, and
/// the writer's save meets the gap - a foreign key on insert, or an update/delete that finds no row. Each case plays the
/// delete into exactly that window with <see cref="DeleteInWriteWindow"/>; without the fix every case answers 500.
/// </summary>
public class SchreibsperreFensterTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string ClassTests = "/api/v1/supervisor/class-tests";

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    private static bool Reads(DbCommand c, string table) =>
        c.CommandText.Contains($"FROM \"{table}\"", StringComparison.Ordinal);

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>Runs <paramref name="write"/> as <paramref name="writer"/> on a host whose database commands carry <paramref name="window"/>.</summary>
    private async Task<(HttpResponseMessage Written, HttpResponseMessage Deleted)> RunAsync(HttpClient writer,
        DeleteInWriteWindow window, Func<HttpClient, Task<HttpResponseMessage>> write)
    {
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(window))));
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = writer.DefaultRequestHeaders.Authorization;
        window.Armed = true;
        var written = await write(client);
        Assert.True(window.Deleting is not null, "the delete must have started inside the writer's request");
        var deleted = await window.Deleting!;
        LastTrace = window.Trace;
        return (written, deleted);
    }

    private string LastTrace = "";

    private async Task AssertPairAsync(HttpResponseMessage written, HttpStatusCode expected, HttpResponseMessage deleted)
    {
        Assert.True(written.StatusCode == expected,
            $"write {written.StatusCode}: {await written.Content.ReadAsStringAsync()} - window: {LastTrace}");
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"delete {deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
    }

    private static async Task<int> ChildAsync(HttpClient father) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Sperre-Kind"), pin = "4" + Random.Shared.Next(100, 999) }));

    private static async Task<int> ClassTestAsync(HttpClient father, int childId)
    {
        var created = await father.PostAsJsonAsync(ClassTests, new
        {
            childId,
            title = TestApi.UniqueName("Sperre-Arbeit"),
            scheduledDate = "2099-01-15",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();
    }

    private static DeleteInWriteWindow ClassTestDelete(HttpClient father, int id) =>
        new(c => Reads(c, "Klassenarbeiten"), () => father.DeleteAsync($"{ClassTests}/{id}"));

    private async Task<(HttpClient Client, int Id)> CreatorAsync(string name)
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName(name), pin = "3333" });
        res.EnsureSuccessStatusCode();
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return (await TestApi.AdultAsync(factory, id, "3333"), id);
    }

    /// <summary>An exercise of <paramref name="owner"/> and the route that deletes it.</summary>
    private static async Task<(int Id, string Route)> ExerciseAsync(HttpClient owner)
    {
        var subjectId = await TestApi.IdAsync(await owner.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Sperre-Fach") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(owner, subjectId);
        var arithmetic = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic";
        var id = await TestApi.IdAsync(await owner.PostAsJsonAsync(arithmetic, new
        {
            title = TestApi.UniqueName("Sperre-Uebung"),
            orderIndex = 1,
            rewardPoints = 10,
            config = new { problems = new[] { new { prompt = "2 + 2", answer = 4, tolerance = 0 } } },
        }));
        return (id, $"{arithmetic}/{id}");
    }

    private static DeleteInWriteWindow ExerciseDelete(HttpClient owner, string route) =>
        new(c => Reads(c, "Exercises"), () => owner.DeleteAsync(route));

    // ---- B-1742: the parent row of an insert vanishes between the read and the lock ----

    /// <summary>
    /// B-1742: <c>POST class-tests/{K}/exercises</c> next to <c>DELETE class-tests/K</c>. The delete wins the window, so the
    /// assign answers like after it (404, 204). Red: the class test is read before the lock and not checked again under it -
    /// the link meets the foreign key, a 500.
    /// </summary>
    [Fact]
    public async Task Klassenarbeit_Uebung_Zuweisen_Neben_Klassenarbeit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await ClassTestAsync(father, await ChildAsync(father));
        var (exerciseId, _) = await ExerciseAsync(father);

        var (assigned, deleted) = await RunAsync(father, ClassTestDelete(father, id),
            client => client.PostAsJsonAsync($"{ClassTests}/{id}/exercises", new { exerciseIds = new[] { exerciseId } }));

        await AssertPairAsync(assigned, HttpStatusCode.NotFound, deleted);
        Assert.False(Read(db => db.KlassenarbeitExercises.Any(x => x.KlassenarbeitId == id)));
    }

    /// <summary>
    /// B-1742, side effect: the father assigns E again while a second tab removes E's assignment. The removal runs first, so
    /// the assign stores E anew and says so (200, E stored). Red: the bundle read before the lock still holds the removed
    /// link - the assign skips E as "already assigned", answers 200 with E, and E is not stored.
    /// </summary>
    [Fact]
    public async Task Zuweisen_Nach_Aufheben_Im_Zweiten_Tab_Speichert_Die_Uebung()
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await ClassTestAsync(father, await ChildAsync(father));
        var (exerciseId, _) = await ExerciseAsync(father);
        var assign = $"{ClassTests}/{id}/exercises";
        (await father.PostAsJsonAsync(assign, new { exerciseIds = new[] { exerciseId } })).EnsureSuccessStatusCode();

        var (assigned, removed) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "Klassenarbeiten"), () => father.DeleteAsync($"{assign}/{exerciseId}")),
            client => client.PostAsJsonAsync(assign, new { exerciseIds = new[] { exerciseId } }));

        await AssertPairAsync(assigned, HttpStatusCode.OK, removed);
        Assert.True(Read(db => db.KlassenarbeitExercises.Any(x => x.KlassenarbeitId == id && x.ExerciseId == exerciseId)),
            "the assign answered with E, so E must be stored");
    }

    /// <summary>
    /// B-1742 (neighbour found at the code): <c>POST class-tests/{K}/tags/{T}</c> next to <c>DELETE class-tests/K</c>
    /// (404, 204). Red: the link is saved under a lock, but the class test was read before it - a 500.
    /// </summary>
    [Fact]
    public async Task Klassenarbeit_Tag_Verknuepfen_Neben_Klassenarbeit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var id = await ClassTestAsync(father, childId);
        var tagId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/tags",
            new { childId, name = TestApi.UniqueName("Sperre-Tag") }));

        var (linked, deleted) = await RunAsync(father, ClassTestDelete(father, id),
            client => client.PostAsync($"{ClassTests}/{id}/tags/{tagId}", null));

        await AssertPairAsync(linked, HttpStatusCode.NotFound, deleted);
        Assert.False(Read(db => db.KlassenarbeitTags.Any(x => x.KlassenarbeitId == id)));
    }

    /// <summary>
    /// B-1742: <c>POST objectives/{Z}/key-results</c> next to <c>DELETE objectives/Z</c>. The objective is checked under the
    /// lock, so the milestone is stored first and the delete takes it along (201, 204). Red: the objective is read before
    /// the lock the milestone is saved under - the milestone meets the foreign key, a 500.
    /// </summary>
    [Fact]
    public async Task Etappe_Hinzufuegen_Neben_Ziel_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Sperre-Ziel-Fach") }));
        var objectives = $"/api/v1/supervisor/children/{childId}/objectives";
        var objectiveId = await TestApi.IdAsync(await father.PostAsJsonAsync(objectives, new
        {
            title = TestApi.UniqueName("Sperre-Ziel"),
            kind = "Committed",
            rewardOnComplete = 0,
            rewardPerKeyResult = 0,
        }));

        var (added, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "Objectives"), () => father.DeleteAsync($"{objectives}/{objectiveId}")),
            client => client.PostAsJsonAsync($"{objectives}/{objectiveId}/key-results",
                new { subjectId, metric = "AvgMastery", targetValue = 80 }));

        await AssertPairAsync(added, HttpStatusCode.Created, deleted);
        Assert.False(Read(db => db.KeyResults.Any(k => k.ObjectiveId == objectiveId)));
    }

    // ---- B-1733: the referenced subject or exercise vanishes between the check and the insert ----

    /// <summary>
    /// B-1733: <c>POST children/{C}/homework {subjectId: S}</c> next to <c>DELETE subjects/S</c>. The homework is stored,
    /// then the delete clears its subject (201, 204). Red: the subject is checked outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Hausaufgabe_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Sperre-HA-Fach") }));
        var text = TestApi.UniqueName("Sperre-Hausaufgabe");

        var (created, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "Subjects"), () => father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}")),
            client => client.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/homework",
                new { subjectId, text, dueOn = "2099-01-15" }));

        await AssertPairAsync(created, HttpStatusCode.Created, deleted);
        Assert.Null(Read(db => db.Homeworks.Single(h => h.Text == text).SubjectId));
    }

    /// <summary>
    /// B-1733: <c>POST exercises/{E}/grants</c> next to <c>DELETE E</c>. The grant is stored, then the delete takes it
    /// along (201, 204). Red: the exercise is checked outside the delete's write lock - the grant meets the foreign key.
    /// </summary>
    [Fact]
    public async Task Recht_Vergeben_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var (owner, _) = await CreatorAsync("Sperre-Autor");
        var (_, otherId) = await CreatorAsync("Sperre-Kollege");
        var (exerciseId, route) = await ExerciseAsync(owner);

        var (granted, deleted) = await RunAsync(owner, ExerciseDelete(owner, route),
            client => client.PostAsJsonAsync($"/api/v1/creator/exercises/{exerciseId}/grants",
                new { creatorId = otherId, permission = "Write" }));

        await AssertPairAsync(granted, HttpStatusCode.Created, deleted);
        Assert.False(Read(db => db.ExerciseGrants.Any(g => g.ExerciseId == exerciseId)));
    }

    /// <summary>
    /// B-1733: <c>PUT exercises/{E}/rating</c> by another creator next to the owner's <c>DELETE E</c> (200, 204). Red: the
    /// exercise is checked outside the delete's write lock; the insert meets the foreign key, and the retry meant for a
    /// unique collision meets it again - a 500.
    /// </summary>
    [Fact]
    public async Task Bewerten_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var (owner, _) = await CreatorAsync("Sperre-Autor");
        var (rater, _) = await CreatorAsync("Sperre-Bewerter");
        var (exerciseId, route) = await ExerciseAsync(owner);

        var (rated, deleted) = await RunAsync(rater, ExerciseDelete(owner, route),
            client => client.PutAsJsonAsync($"/api/v1/creator/exercises/{exerciseId}/rating", new { stars = 4, comment = (string?)null }));

        await AssertPairAsync(rated, HttpStatusCode.OK, deleted);
        Assert.False(Read(db => db.ExerciseRatings.Any(r => r.ExerciseId == exerciseId)));
    }

    /// <summary>
    /// B-1733: <c>POST tags/{T}/exercises {[E]}</c> next to <c>DELETE E</c> (200, 204). Red: the exercise ids are checked
    /// outside the delete's write lock - the marking meets the foreign key, a 500.
    /// </summary>
    [Fact]
    public async Task Uebung_Markieren_Neben_Uebung_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var tagId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/tags",
            new { childId, name = TestApi.UniqueName("Sperre-Tag") }));
        var (exerciseId, route) = await ExerciseAsync(father);

        var (tagged, deleted) = await RunAsync(father, ExerciseDelete(father, route),
            client => client.PostAsJsonAsync($"/api/v1/creator/tags/{tagId}/exercises", new { exerciseIds = new[] { exerciseId } }));

        await AssertPairAsync(tagged, HttpStatusCode.OK, deleted);
        Assert.False(Read(db => db.ExerciseTags.Any(x => x.ExerciseId == exerciseId)));
    }

    // ---- B-1731: the row a change or delete is about vanishes before its own save ----

    /// <summary>
    /// B-1731: <c>PATCH textbook-series/{R}</c> next to <c>DELETE textbook-series/R</c>. The change finds its row gone and
    /// answers <c>409 concurrency_conflict</c>, the delete 204. Red: the update hits no row, EF throws a concurrency
    /// exception nobody handles - a 500.
    /// </summary>
    [Fact]
    public async Task Reihe_Aendern_Neben_Reihe_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Sperre-Reihe-Fach") }));
        var (seriesId, _) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var series = $"/api/v1/creator/textbook-series/{seriesId}";

        var (changed, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "TextbookSeries"), () => father.DeleteAsync(series)),
            client => client.PatchAsJsonAsync(series, new { name = TestApi.UniqueName("Sperre-Reihe-neu") }));

        await AssertPairAsync(changed, HttpStatusCode.Conflict, deleted);
        Assert.Equal("concurrency_conflict", await CodeAsync(changed));
    }

    /// <summary>
    /// B-1731: <c>PATCH class-tests/{K}</c> next to <c>DELETE class-tests/K</c> (409 <c>concurrency_conflict</c>, 204).
    /// Red: the update of the vanished row throws unhandled - a 500.
    /// </summary>
    [Fact]
    public async Task Klassenarbeit_Aendern_Neben_Klassenarbeit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await ClassTestAsync(father, await ChildAsync(father));

        var (changed, deleted) = await RunAsync(father, ClassTestDelete(father, id),
            client => client.PatchAsJsonAsync($"{ClassTests}/{id}", new { title = TestApi.UniqueName("Sperre-Arbeit-neu") }));

        await AssertPairAsync(changed, HttpStatusCode.Conflict, deleted);
        Assert.Equal("concurrency_conflict", await CodeAsync(changed));
    }

    /// <summary>
    /// B-1731, the delete form: <c>DELETE class-tests/{K}/exercises/{E}</c> next to <c>DELETE class-tests/K</c>. The
    /// cascade took the link first, so removing it finds no row (409 <c>concurrency_conflict</c>, 204). Red: unhandled - a 500.
    /// </summary>
    [Fact]
    public async Task Zuweisung_Aufheben_Neben_Klassenarbeit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var id = await ClassTestAsync(father, await ChildAsync(father));
        var (exerciseId, _) = await ExerciseAsync(father);
        (await father.PostAsJsonAsync($"{ClassTests}/{id}/exercises", new { exerciseIds = new[] { exerciseId } })).EnsureSuccessStatusCode();

        var (removed, deleted) = await RunAsync(father, ClassTestDelete(father, id),
            client => client.DeleteAsync($"{ClassTests}/{id}/exercises/{exerciseId}"));

        await AssertPairAsync(removed, HttpStatusCode.Conflict, deleted);
        Assert.Equal("concurrency_conflict", await CodeAsync(removed));
    }
}
