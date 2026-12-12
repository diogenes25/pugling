using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1713, B-1730: a writer that checks a catalog row (unit, series, subject) and then inserts or updates a row pointing at
/// it, while the row's owner deletes it. The delete checks and removes under the write lock (B-1710, B-1711); a writer that
/// checks outside that lock lets the delete in between, and its own write meets the foreign key - a 500.
/// <see cref="DeleteInWriteWindow"/> plays the delete into exactly that window, so each case is red without the lock on every
/// run, and with it shows the order "writer first, then the delete".
/// </summary>
public class KatalogLoeschenFensterTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    private static bool Reads(DbCommand c, string table) =>
        c.CommandText.Contains($"FROM \"{table}\"", StringComparison.Ordinal);

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>Runs <paramref name="write"/> on a host whose database commands carry <paramref name="window"/>.</summary>
    private async Task<(HttpResponseMessage Written, HttpResponseMessage Deleted)> RunAsync(HttpClient father,
        DeleteInWriteWindow window, Func<HttpClient, Task<HttpResponseMessage>> write)
    {
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(window))));
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = father.DefaultRequestHeaders.Authorization;
        window.Armed = true;
        var written = await write(client);
        Assert.True(window.Deleting is not null, "the delete must have started inside the writer's request");
        return (written, await window.Deleting!);
    }

    private static object Vocabulary(string title) => new
    {
        title,
        orderIndex = 1,
        rewardPoints = 10,
        config = new
        {
            direction = "front-to-back",
            sourceLang = "en",
            targetLang = "de",
            items = new[] { new { front = TestApi.UniqueName("word"), back = "Wort" } },
        },
    };

    private static async Task<int> SubjectAsync(HttpClient father) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName("Fenster-Fach") }));

    /// <summary>
    /// B-1713 point 2: <c>POST …/units/{U}/vocabulary</c> next to <c>DELETE unit U</c>. The exercise is stored, then the
    /// delete takes it along (201, 204). Red: the create checks the unit outside the delete's write lock, the delete runs
    /// through, and the insert meets the foreign key - a 500.
    /// </summary>
    [Fact]
    public async Task Uebung_Anlegen_Neben_Unit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, await SubjectAsync(father));
        var unit = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}";
        var title = TestApi.UniqueName("Fenster-Uebung");

        var (created, deleted) = await RunAsync(father, new DeleteInWriteWindow(c => Reads(c, "SeriesUnits"), () => father.DeleteAsync(unit)),
            client => client.PostAsJsonAsync($"{unit}/vocabulary", Vocabulary(title)));

        Assert.True(created.StatusCode == HttpStatusCode.Created, $"create {created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        Assert.False(Read(db => db.Exercises.Any(e => e.Title == title)));
    }

    /// <summary>
    /// B-1713 point 2: the father's weak-word review (<c>POST …/positions/from-words</c>) files its exercise in the unit the
    /// words were learned in, next to <c>DELETE unit</c>. The review is stored first and then holds the unit
    /// (201, <c>409 unit_content_in_use</c>). Red: the review reads the unit outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Wiederholung_Aus_Woertern_Neben_Unit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Fenster-Kind"), pin = "4" + Random.Shared.Next(100, 999) }));
        var subjectId = await SubjectAsync(father);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var unit = $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}";
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync($"{unit}/vocabulary", Vocabulary("Wörter")));
        // Learning state of the child for the exercise's word: the only words a review takes.
        var vocabularyId = Read(db =>
        {
            var item = db.ExerciseItems.Single(i => i.ExerciseId == exerciseId);
            db.ItemProgress.Add(new ItemProgress { ChildId = childId, ItemId = item.Id, ExerciseId = exerciseId, VocabularyId = item.VocabularyId });
            db.SaveChanges();
            return item.VocabularyId;
        });
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Plan", durationDays = 7, subjectId }));

        var (created, deleted) = await RunAsync(father, new DeleteInWriteWindow(c => Reads(c, "SeriesUnits"), () => father.DeleteAsync(unit)),
            client => client.PostAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}/positions/from-words",
                new { vocabularyIds = new[] { vocabularyId } }));

        Assert.True(created.StatusCode == HttpStatusCode.Created, $"review {created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        Assert.Equal("unit_content_in_use", await CodeAsync(deleted));
    }

    /// <summary>
    /// B-1713 point 3: <c>POST textbook-series {subjectId: S}</c> next to <c>DELETE subject S</c>. The series is stored, then
    /// the delete finds no exercise under S and goes through, leaving the series without a subject (201, 204). Red: the
    /// create checks the subject outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Reihe_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await SubjectAsync(father);
        var name = TestApi.UniqueName("Fenster-Reihe");

        var (created, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "Subjects"), () => father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}")),
            client => client.PostAsJsonAsync("/api/v1/creator/textbook-series", new { name, subjectId }));

        Assert.True(created.StatusCode == HttpStatusCode.Created, $"create {created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        Assert.Null(Read(db => db.TextbookSeries.Single(s => s.Name == name).SubjectId));
    }

    /// <summary>
    /// B-1713 point 3: <c>PATCH textbook-series/{R} {subjectId: S}</c> on a series with an exercise, next to
    /// <c>DELETE subject S</c>. The move is stored first, so the delete finds the exercise under S (200,
    /// <c>409 subject_in_use</c>) - never a series with exercises and no subject (B-404). Red: the change checks the subject
    /// outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Reihe_Fach_Aendern_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, await SubjectAsync(father));
        (await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", Vocabulary("Wörter")))
            .EnsureSuccessStatusCode();
        var target = await SubjectAsync(father);

        var (changed, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "Subjects"), () => father.DeleteAsync($"/api/v1/creator/subjects/{target}")),
            client => client.PatchAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}", new { subjectId = target }));

        Assert.True(changed.StatusCode == HttpStatusCode.OK, $"change {changed.StatusCode}: {await changed.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.Conflict, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        Assert.Equal("subject_in_use", await CodeAsync(deleted));
        Assert.Equal(target, Read(db => db.TextbookSeries.Single(s => s.Id == seriesId).SubjectId));
    }

    /// <summary>
    /// B-1730: <c>POST textbook-series/{R}/units</c> next to <c>DELETE textbook-series R</c>. The unit is stored, then the
    /// delete takes it along (201, 204). Red: the create reads the series outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Unit_Anlegen_Neben_Reihe_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, _) = await TestApi.CreateSeriesAndUnitAsync(father, await SubjectAsync(father));
        var label = TestApi.UniqueName("Fenster-Unit");

        var (created, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "TextbookSeries"), () => father.DeleteAsync($"/api/v1/creator/textbook-series/{seriesId}")),
            client => client.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units", new { label }));

        Assert.True(created.StatusCode == HttpStatusCode.Created, $"create {created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        Assert.False(Read(db => db.SeriesUnits.Any(u => u.Label == label)));
    }

    private static async Task<int> ChildAsync(HttpClient father) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Fenster-Kind"), pin = "4" + Random.Shared.Next(100, 999) }));

    private static DeleteInWriteWindow SubjectDelete(HttpClient father, int subjectId) =>
        new(c => Reads(c, "Subjects"), () => father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}"));

    private static DeleteInWriteWindow SeriesDelete(HttpClient father, int seriesId) =>
        new(c => Reads(c, "TextbookSeries"), () => father.DeleteAsync($"/api/v1/creator/textbook-series/{seriesId}"));

    private static async Task AssertStoredThenDeletedAsync(HttpResponseMessage written, HttpStatusCode expected, HttpResponseMessage deleted)
    {
        Assert.True(written.StatusCode == expected, $"write {written.StatusCode}: {await written.Content.ReadAsStringAsync()}");
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"{deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
    }

    /// <summary>
    /// B-1732: <c>POST study-plans {subjectId: S}</c> next to <c>DELETE subject S</c>. The plan is stored, then the delete
    /// clears its subject (201, 204). Red: the create checks the subject outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Plan_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var subjectId = await SubjectAsync(father);
        var title = TestApi.UniqueName("Fenster-Plan");

        var (created, deleted) = await RunAsync(father, SubjectDelete(father, subjectId),
            client => client.PostAsJsonAsync("/api/v1/supervisor/study-plans", new { childId, title, durationDays = 7, subjectId }));

        await AssertStoredThenDeletedAsync(created, HttpStatusCode.Created, deleted);
        Assert.Null(Read(db => db.StudyPlans.Single(p => p.Title == title).SubjectId));
    }

    /// <summary>
    /// B-1732: <c>PATCH study-plans/{P} {seriesUnitId: U}</c> next to <c>DELETE unit U</c>. The plan takes the unit, then
    /// the delete clears it (200, 204). Red: the change reads the unit outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Plan_Unit_Setzen_Neben_Unit_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var subjectId = await SubjectAsync(father);
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId);
        var planId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/study-plans",
            new { childId, title = "Plan", durationDays = 7, subjectId }));

        var (changed, deleted) = await RunAsync(father,
            new DeleteInWriteWindow(c => Reads(c, "SeriesUnits"),
                () => father.DeleteAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}")),
            client => client.PatchAsJsonAsync($"/api/v1/supervisor/study-plans/{planId}", new { seriesUnitId = unitId }));

        await AssertStoredThenDeletedAsync(changed, HttpStatusCode.OK, deleted);
        Assert.Null(Read(db => db.StudyPlans.Single(p => p.Id == planId).SeriesUnitId));
    }

    /// <summary>
    /// B-1732: <c>POST children/{C}/textbooks {seriesId: R}</c> next to <c>DELETE textbook-series R</c>. The book is stored,
    /// then the delete clears its series (201, 204). Red: the create checks the series outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Lehrbuch_Anlegen_Neben_Reihe_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var (seriesId, _) = await TestApi.CreateSeriesAndUnitAsync(father, await SubjectAsync(father));
        var title = TestApi.UniqueName("Fenster-Buch");

        var (created, deleted) = await RunAsync(father, SeriesDelete(father, seriesId),
            client => client.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/textbooks", new { title, seriesId }));

        await AssertStoredThenDeletedAsync(created, HttpStatusCode.Created, deleted);
        Assert.Null(Read(db => db.Textbooks.Single(t => t.Title == title).SeriesId));
    }

    /// <summary>
    /// B-1732: <c>PATCH children/{C}/textbooks/{B} {subjectId: S}</c> next to <c>DELETE subject S</c>. The book takes the
    /// subject, then the delete clears it (200, 204). Red: the change checks the subject outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Lehrbuch_Fach_Aendern_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await ChildAsync(father);
        var subjectId = await SubjectAsync(father);
        var book = $"/api/v1/supervisor/children/{childId}/textbooks";
        var bookId = await TestApi.IdAsync(await father.PostAsJsonAsync(book, new { title = "Buch" }));

        var (changed, deleted) = await RunAsync(father, SubjectDelete(father, subjectId),
            client => client.PatchAsJsonAsync($"{book}/{bookId}", new { subjectId }));

        await AssertStoredThenDeletedAsync(changed, HttpStatusCode.OK, deleted);
        Assert.Null(Read(db => db.Textbooks.Single(t => t.Id == bookId).SubjectId));
    }

    /// <summary>
    /// B-1732: <c>POST creator/profiles {subjectId: S}</c> next to <c>DELETE subject S</c>. The profile is stored, then the
    /// delete clears its subject (201, 204). Red: the create checks the subject outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Profil_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await SubjectAsync(father);
        var name = TestApi.UniqueName("Fenster-Profil");

        var (created, deleted) = await RunAsync(father, SubjectDelete(father, subjectId),
            client => client.PostAsJsonAsync("/api/v1/creator/profiles", new { name, subjectId }));

        await AssertStoredThenDeletedAsync(created, HttpStatusCode.Created, deleted);
        Assert.Null(Read(db => db.CreatorProfiles.Single(p => p.Name == name).SubjectId));
    }

    /// <summary>
    /// B-1732: <c>PATCH creator/profiles/{P} {seriesId: R}</c> next to <c>DELETE textbook-series R</c>. The profile takes the
    /// series, then the delete clears it (200, 204). Red: the change checks the series outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Profil_Reihe_Aendern_Neben_Reihe_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var (seriesId, _) = await TestApi.CreateSeriesAndUnitAsync(father, await SubjectAsync(father));
        var profileId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/profiles",
            new { name = TestApi.UniqueName("Fenster-Profil") }));

        var (changed, deleted) = await RunAsync(father, SeriesDelete(father, seriesId),
            client => client.PatchAsJsonAsync($"/api/v1/creator/profiles/{profileId}", new { seriesId }));

        await AssertStoredThenDeletedAsync(changed, HttpStatusCode.OK, deleted);
        Assert.Null(Read(db => db.CreatorProfiles.Single(p => p.Id == profileId).SeriesId));
    }

    /// <summary>
    /// B-1732: <c>POST subjects/{S}/categories</c> next to <c>DELETE subject S</c>. The category is stored, then the delete
    /// takes it along (201, 204). Red: the create checks the subject outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Kategorie_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await SubjectAsync(father);
        var name = TestApi.UniqueName("Fenster-Kategorie");

        var (created, deleted) = await RunAsync(father, SubjectDelete(father, subjectId),
            client => client.PostAsJsonAsync($"/api/v1/creator/subjects/{subjectId}/categories", new { name }));

        await AssertStoredThenDeletedAsync(created, HttpStatusCode.Created, deleted);
        Assert.False(Read(db => db.ExerciseCategories.Any(c => c.Name == name)));
    }

    /// <summary>
    /// B-1732: <c>POST grammar-topics {subjectId: S}</c> next to <c>DELETE subject S</c>. The topic is stored, then the delete
    /// takes it along (201, 204). Red: the create reads the subject outside the delete's write lock - a 500.
    /// </summary>
    [Fact]
    public async Task Grammatikthema_Anlegen_Neben_Fach_Loeschen_Endet_Nie_Im_500()
    {
        var father = await TestApi.AdultAsync(factory);
        var subjectId = await SubjectAsync(father);
        var label = TestApi.UniqueName("Fenster-Thema");

        var (created, deleted) = await RunAsync(father, SubjectDelete(father, subjectId),
            client => client.PostAsJsonAsync("/api/v1/creator/grammar-topics", new { label, subjectId }));

        await AssertStoredThenDeletedAsync(created, HttpStatusCode.Created, deleted);
        Assert.False(Read(db => db.GrammarTopics.Any(t => t.Label == label)));
    }
}
