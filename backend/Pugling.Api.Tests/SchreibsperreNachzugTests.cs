using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1781, B-1782, B-1783, B-1784: the writers the review of Sprint 210 found next to its diff, and the sink that answers a
/// vanished reference for every writer still without a lock. Each window case plays the parallel request into exactly the
/// gap with <see cref="DeleteInWriteWindow"/>.
/// </summary>
public class SchreibsperreNachzugTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string ClassTests = "/api/v1/supervisor/class-tests";

    private static bool Reads(DbCommand c, string table) =>
        c.CommandText.Contains($"FROM \"{table}\"", StringComparison.Ordinal);

    private static bool Writes(DbCommand c, string verb, string table) =>
        c.CommandText.TrimStart().StartsWith($"{verb} \"{table}\"", StringComparison.OrdinalIgnoreCase)
        || c.CommandText.TrimStart().StartsWith($"{verb} INTO \"{table}\"", StringComparison.OrdinalIgnoreCase);

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>Runs <paramref name="write"/> as <paramref name="writer"/> on a host whose database commands carry <paramref name="window"/>.</summary>
    private async Task<(HttpResponseMessage Written, HttpResponseMessage Parallel)> RunAsync(HttpClient writer,
        DeleteInWriteWindow window, Func<HttpClient, Task<HttpResponseMessage>> write)
    {
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(window))));
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = writer.DefaultRequestHeaders.Authorization;
        window.Armed = true;
        var written = await write(client);
        Assert.True(window.Deleting is not null, "the parallel request must have started inside the writer's request");
        return (written, await window.Deleting!);
    }

    private static async Task AssertStatusAsync(string what, HttpResponseMessage res, HttpStatusCode expected) =>
        Assert.True(res.StatusCode == expected, $"{what} {(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");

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
            new { name = TestApi.UniqueName("Nachzug-Fach") }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(owner, subjectId);
        var arithmetic = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/arithmetic";
        var id = await TestApi.IdAsync(await owner.PostAsJsonAsync(arithmetic, new
        {
            title = TestApi.UniqueName("Nachzug-Uebung"),
            orderIndex = 1,
            rewardPoints = 10,
            config = new { problems = new[] { new { prompt = "2 + 2", answer = 4, tolerance = 0 } } },
        }));
        return (id, $"{arithmetic}/{id}");
    }

    // ---- B-1781: the last-owner rule is counted under the lock ----

    /// <summary>
    /// B-1781: two owners remove each other at the same time. Under the lock the second sees it is no owner any more (403)
    /// and one owner stays. Red: the owners are counted before the lock - both count two, both delete, the exercise is left
    /// without an owner.
    /// </summary>
    [Fact]
    public async Task Zwei_Owner_Entfernen_Sich_Gegenseitig_Einer_Bleibt()
    {
        var (a, aId) = await CreatorAsync("Owner-A");
        var (b, bId) = await CreatorAsync("Owner-B");
        var (exerciseId, _) = await ExerciseAsync(a);
        var grants = $"/api/v1/creator/exercises/{exerciseId}/grants";
        await AssertStatusAsync("grant B", await a.PostAsJsonAsync(grants, new { creatorId = bId, permission = "Owner" }), HttpStatusCode.Created);

        var window = new DeleteInWriteWindow(
            c => Reads(c, "ExerciseGrants") && c.CommandText.Contains("COUNT(*)", StringComparison.Ordinal),
            () => b.DeleteAsync($"{grants}/{aId}/Owner"));
        var (removedB, removedA) = await RunAsync(a, window, c => c.DeleteAsync($"{grants}/{bId}/Owner"));

        await AssertStatusAsync("A removes B", removedB, HttpStatusCode.NoContent);
        await AssertStatusAsync("B removes A", removedA, HttpStatusCode.Forbidden);
        Assert.Equal([aId], Read(db => db.ExerciseGrants
            .Where(g => g.ExerciseId == exerciseId && g.Permission == GrantPermission.Owner).Select(g => g.CreatorId).ToList()));
    }

    // ---- B-1782: the child's tag delete checks the class-test lock under the write lock ----

    /// <summary>
    /// B-1782: the child deletes a tag while the supervisor links it to a planned class test. Under the lock the delete runs
    /// first and the link finds no tag (400 invalid_reference). Red: the class-test lock is checked before the write lock -
    /// the link commits in between (200) and the child's delete then takes the test's material away.
    /// </summary>
    [Fact]
    public async Task Kind_Loescht_Tag_Neben_Verknuepfen_Mit_Klassenarbeit()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "5" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Tag-Kind"), pin }));
        var child = await TestApi.ChildAsync(factory, childId, pin);
        var tagId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/tags",
            new { childId, name = TestApi.UniqueName("Stoff") }));
        var test = await father.PostAsJsonAsync(ClassTests, new { childId, title = TestApi.UniqueName("Tag-Arbeit"), scheduledDate = "2099-01-15" });
        await AssertStatusAsync("class test", test, HttpStatusCode.Created);
        var testId = (await test.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();

        var window = new DeleteInWriteWindow(c => Reads(c, "KlassenarbeitTags"),
            () => father.PostAsync($"{ClassTests}/{testId}/tags/{tagId}", null));
        var (deleted, linked) = await RunAsync(child, window, c => c.DeleteAsync($"/api/v1/creator/tags/{tagId}"));

        await AssertStatusAsync("child deletes", deleted, HttpStatusCode.NoContent);
        await AssertStatusAsync("father links", linked, HttpStatusCode.BadRequest);
        Assert.Equal("invalid_reference", await CodeAsync(linked));
    }

    /// <summary>
    /// B-1782 decision 2: the child removes an exercise from a tag while the supervisor links the tag to a class test inside
    /// its preparation window. Under the lock the removal runs first and the link freezes a bundle without the exercise - no
    /// duty for it. Red: the class-test lock is checked before the write lock - the link commits in between and freezes the
    /// exercise into a duty the child was told it had removed (204).
    /// </summary>
    [Fact]
    public async Task Kind_Entmarkiert_Uebung_Neben_Verknuepfen_Im_Vorbereitungsfenster()
    {
        var father = await TestApi.AdultAsync(factory);
        var pin = "6" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Fenster-Kind"), pin }));
        var child = await TestApi.ChildAsync(factory, childId, pin);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Englisch-Plan", subjectId, durationDays = 30 }));
        var exerciseId = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de",
            ($"word-{Guid.NewGuid():N}"[..14], "Wort"), ($"word-{Guid.NewGuid():N}"[..14], "Wort2"));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.Exercises.Single(e => e.Id == exerciseId).DefaultUseLeitner = true;
            db.SaveChanges();
        }
        var tagId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/tags",
            new { childId, name = TestApi.UniqueName("Fensterstoff") }));
        await AssertStatusAsync("mark", await father.PostAsJsonAsync($"/api/v1/creator/tags/{tagId}/exercises",
            new { exerciseIds = new[] { exerciseId } }), HttpStatusCode.OK);
        var scheduled = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3).ToString("yyyy-MM-dd");
        var test = await father.PostAsJsonAsync(ClassTests, new { childId, title = TestApi.UniqueName("Fenster-Arbeit"), scheduledDate = scheduled, subjectId });
        await AssertStatusAsync("class test", test, HttpStatusCode.Created);
        var testId = (await test.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("klassenarbeit").GetProperty("id").GetInt32();

        var window = new DeleteInWriteWindow(c => Reads(c, "KlassenarbeitTags"),
            () => father.PostAsync($"{ClassTests}/{testId}/tags/{tagId}", null));
        var (untagged, linked) = await RunAsync(child, window,
            c => c.DeleteAsync($"/api/v1/creator/tags/{tagId}/exercises/{exerciseId}"));

        await AssertStatusAsync("child untags", untagged, HttpStatusCode.NoContent);
        await AssertStatusAsync("father links", linked, HttpStatusCode.OK);
        Assert.Equal(0, Read(db => db.PlanPositions.Count(p => p.StudyPlanId == planId && p.ExerciseId == exerciseId)));
    }

    // ---- B-1783: an objective deleted right after its save is not dereferenced ----

    private static async Task<int> ChildAsync(HttpClient father) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Ziel-Kind"), pin = "4" + Random.Shared.Next(100, 999) }));

    private static string Objectives(int childId) => $"/api/v1/supervisor/children/{childId}/objectives";

    /// <summary>
    /// B-1783: a second tab deletes the objective between its save and its evaluation. The create answers like after the
    /// delete (404). Red: the evaluation's result is dereferenced with <c>!</c> - a NullReferenceException, a 500.
    /// </summary>
    [Fact]
    public async Task Ziel_Anlegen_Und_Gleich_Geloescht_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var window = new DeleteInWriteWindow(c => Writes(c, "INSERT", "Objectives"), () =>
        {
            var id = Read(db => db.Objectives.Where(o => o.ChildId == childId).Max(o => o.Id));
            return father.DeleteAsync($"{Objectives(childId)}/{id}");
        })
        { FireOnAnyCommand = true };

        var (created, deleted) = await RunAsync(father, window, c => c.PostAsJsonAsync(Objectives(childId),
            new { title = TestApi.UniqueName("Ziel"), kind = "Committed", rewardOnComplete = 0, rewardPerKeyResult = 0 }));

        await AssertStatusAsync("create", created, HttpStatusCode.NotFound);
        await AssertStatusAsync("delete", deleted, HttpStatusCode.NoContent);
    }

    /// <summary>
    /// B-1783: the same gap after a change of the objective: 404. Red: <c>eval!</c> in <c>UpdateAsync</c> - a 500.
    /// </summary>
    [Fact]
    public async Task Ziel_Aendern_Und_Gleich_Geloescht_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var objectiveId = await TestApi.IdAsync(await father.PostAsJsonAsync(Objectives(childId),
            new { title = TestApi.UniqueName("Ziel"), kind = "Committed", rewardOnComplete = 0, rewardPerKeyResult = 0 }));
        var window = new DeleteInWriteWindow(c => Writes(c, "UPDATE", "Objectives"),
            () => father.DeleteAsync($"{Objectives(childId)}/{objectiveId}"))
        { FireOnAnyCommand = true };

        var (changed, deleted) = await RunAsync(father, window,
            c => c.PatchAsJsonAsync($"{Objectives(childId)}/{objectiveId}", new { title = "Umbenannt" }));

        await AssertStatusAsync("change", changed, HttpStatusCode.NotFound);
        await AssertStatusAsync("delete", deleted, HttpStatusCode.NoContent);
    }

    // ---- B-1784: one sink answers a vanished reference ----

    private async Task<(bool Handled, int Status, string Body)> HandleAsync(Exception exception)
    {
        using var scope = factory.Services.CreateScope();
        var handler = ActivatorUtilities.CreateInstance<ConcurrencyExceptionHandler>(scope.ServiceProvider);
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Response.Body = new MemoryStream();
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);
        context.Response.Body.Position = 0;
        return (handled, context.Response.StatusCode, await new StreamReader(context.Response.Body).ReadToEndAsync());
    }

    /// <summary>
    /// B-1784 AK 1: an unhandled foreign-key abort (SQLite 19/787) becomes <c>409 concurrency_conflict</c>. Red: the sink
    /// handles only <see cref="DbUpdateConcurrencyException"/> - the foreign key stays a 500.
    /// </summary>
    [Fact]
    public async Task Senke_Beantwortet_Fremdschluessel_Mit_409()
    {
        var (handled, status, body) = await HandleAsync(new DbUpdateException("save", new SqliteException("FOREIGN KEY constraint failed", 19, 787)));

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, status);
        Assert.Equal("concurrency_conflict", JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }

    /// <summary>
    /// B-1784 AK 2: unique (2067, 1555) and trigger aborts (1811) are no race - the sink leaves them to the 500. Red: the
    /// sink keys on the primary code 19 or on any <see cref="DbUpdateException"/>.
    /// </summary>
    [Theory]
    [InlineData(2067)]
    [InlineData(1555)]
    [InlineData(1811)]
    public async Task Senke_Laesst_Andere_Constraints_Durch(int extendedCode)
    {
        var (handled, _, _) = await HandleAsync(new DbUpdateException("save", new SqliteException("constraint failed", 19, extendedCode)));

        Assert.False(handled);
    }

    /// <summary>
    /// B-3300: the card's unique index (child, word) lost to a parallel answer: 409 instead of 500. Red: the sink leaves every
    /// unique violation (2067) to the 500. The other unique index stays a 500 (see the theory above).
    /// </summary>
    [Fact]
    public async Task Senke_Beantwortet_Karten_Rennen_Mit_409()
    {
        var (handled, status, _) = await HandleAsync(new DbUpdateException("save",
            new SqliteException("SQLite Error 19: 'UNIQUE constraint failed: CollectedCards.ChildId, CollectedCards.VocabularyId'.", 19, 2067)));

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, status);
    }

    /// <summary>
    /// B-1784 AK 4: a writer that still checks outside the lock - a remark's exercise context (deferred in B-1733) - meets a
    /// parallel exercise delete: 409 and 204. Red: without the sink the insert's foreign key answers 500.
    /// </summary>
    [Fact]
    public async Task Anmerkung_Neben_Uebung_Loeschen_Antwortet_409()
    {
        var owner = await TestApi.AdultAsync(factory);
        var (exerciseId, route) = await ExerciseAsync(owner);
        var window = new DeleteInWriteWindow(c => Reads(c, "Exercises"), () => owner.DeleteAsync(route));

        var (remarked, deleted) = await RunAsync(owner, window, c => c.PostAsJsonAsync("/api/v1/remarks",
            new { text = "Fensterprobe", context = new { exerciseId } }));

        await AssertStatusAsync("remark", remarked, HttpStatusCode.Conflict);
        Assert.Equal("concurrency_conflict", await CodeAsync(remarked));
        await AssertStatusAsync("delete", deleted, HttpStatusCode.NoContent);
    }
}
