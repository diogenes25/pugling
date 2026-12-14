using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-3202: the scanned pages of a corrected class test - stored beside the database, never public, readable only by a
/// supervisor of the child, re-encoded, at most ten per test, deleted 90 days after the upload while the row stays, and
/// gone with the test.
/// </summary>
public class KlausurScanTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private async Task<(HttpClient Father, int ChildId, int TestId)> FreshTestAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Scan-Kind"), pin = "8321" }));
        var created = await father.PostAsJsonAsync("/api/v1/supervisor/class-tests",
            new { childId, title = "Arbeit 1", scheduledDate = Today.AddDays(-2) });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var detail = await created.Content.ReadFromJsonAsync<JsonElement>();
        return (father, childId, detail.GetProperty("klassenarbeit").GetProperty("id").GetInt32());
    }

    private static string Url(int testId) => $"/api/v1/supervisor/class-tests/{testId}/scans";

    private static MultipartFormDataContent Pages(int count = 1, byte[]? content = null)
    {
        var form = new MultipartFormDataContent();
        for (var i = 0; i < count; i++)
        {
            var file = new ByteArrayContent(content ?? TestApi.PhotoPng());
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(file, "pages", $"seite{i + 1}.png");
        }
        return form;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    private string[] FilesOf(int childId)
    {
        var folder = Path.Combine(factory.HomeworkPhotosPath, childId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return Directory.Exists(folder) ? Directory.GetFiles(folder) : [];
    }

    private T WithDb<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>
    /// The page lands re-encoded as WebP in the child's folder and the supervisor reads it (no-store); a foreign supervisor, the
    /// child itself and the public media path do not. Red when the route loses its ownership check, serves the file under the
    /// media URL or caches it.
    /// </summary>
    [Fact]
    public async Task Seite_Hochladen_Und_Lesen_Nur_Eigener_Supervisor()
    {
        var (father, childId, testId) = await FreshTestAsync();
        var added = await JsonAsync(await father.PostAsync(Url(testId), Pages(2)));
        Assert.Equal(2, added.GetArrayLength());
        var scanId = added[0].GetProperty("id").GetInt32();
        Assert.Equal(40, added[0].GetProperty("width").GetInt32());
        Assert.Equal(JsonValueKind.Null, added[0].GetProperty("deletedAt").ValueKind);
        Assert.Equal(2, FilesOf(childId).Length);

        var read = await father.GetAsync($"{Url(testId)}/{scanId}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal("image/webp", read.Content.Headers.ContentType?.MediaType);
        Assert.True(read.Headers.CacheControl?.NoStore, "a scanned test must not be cached");
        var bytes = await read.Content.ReadAsByteArrayAsync();
        Assert.Equal("WEBP", Encoding.ASCII.GetString(bytes, 8, 4));

        var list = await JsonAsync(await father.GetAsync(Url(testId)));
        Assert.Equal(2, list.GetArrayLength());

        var otherAdult = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremder"), pin = "8322" }));
        var stranger = await TestApi.AdultAsync(factory, otherAdult, "8322");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Url(testId)}/{scanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(Url(testId))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync(Url(testId), Pages())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"{Url(testId)}/{scanId}")).StatusCode);

        var child = await TestApi.ChildAsync(factory, childId, "8321");
        Assert.Equal(HttpStatusCode.Forbidden, (await child.GetAsync($"{Url(testId)}/{scanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PostAsync(Url(testId), Pages())).StatusCode);

        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"{Url(testId)}/{scanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/media/{childId}/{Path.GetFileName(FilesOf(childId)[0])}")).StatusCode);
    }

    /// <summary>
    /// A file that is no image, an empty upload and an eleventh page are refused with 400 and leave no file or row behind.
    /// Red when the decode, the per-test count or the per-upload bound is missing.
    /// </summary>
    [Fact]
    public async Task Kein_Bild_Und_Elfte_Seite_Werden_Abgelehnt()
    {
        var (father, childId, testId) = await FreshTestAsync();
        var junk = await father.PostAsync(Url(testId), Pages(1, Encoding.UTF8.GetBytes("kein bild")));
        Assert.Equal(HttpStatusCode.BadRequest, junk.StatusCode);
        Assert.Equal("media_not_an_image", await CodeAsync(junk));
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsync(Url(testId), new MultipartFormDataContent())).StatusCode);
        Assert.Empty(FilesOf(childId));

        // Six in one upload: over the per-upload bound before anything is decoded.
        var six = await father.PostAsync(Url(testId), Pages(6));
        Assert.Equal("class_test_scan_limit", await CodeAsync(six));

        Assert.Equal(HttpStatusCode.Created, (await father.PostAsync(Url(testId), Pages(5))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await father.PostAsync(Url(testId), Pages(5))).StatusCode);
        var eleventh = await father.PostAsync(Url(testId), Pages(1));
        Assert.Equal(HttpStatusCode.BadRequest, eleventh.StatusCode);
        Assert.Equal("class_test_scan_limit", await CodeAsync(eleventh));
        Assert.Equal(10, FilesOf(childId).Length);
        Assert.Equal(10, WithDb(db => db.KlassenarbeitScans.Count(s => s.KlassenarbeitId == testId)));
    }

    /// <summary>
    /// After 90 days the file is gone and the read answers 410, while the row stays; a deleted page frees its slot. Red when
    /// the retention period is wrong, the purge forgets the row mark, or the count ignores deleted pages.
    /// </summary>
    [Fact]
    public async Task Nach_Neunzig_Tagen_Ist_Die_Datei_Weg_Die_Zeile_Bleibt()
    {
        var (father, childId, testId) = await FreshTestAsync();
        var added = await JsonAsync(await father.PostAsync(Url(testId), Pages(2)));
        var old = added[0].GetProperty("id").GetInt32();
        var young = added[1].GetProperty("id").GetInt32();
        WithDb(db => db.KlassenarbeitScans.Where(s => s.Id == old)
            .ExecuteUpdate(s => s.SetProperty(x => x.UploadedAt, DateTime.UtcNow.AddDays(-91))));
        // 89 days is still inside the period.
        WithDb(db => db.KlassenarbeitScans.Where(s => s.Id == young)
            .ExecuteUpdate(s => s.SetProperty(x => x.UploadedAt, DateTime.UtcNow.AddDays(-89))));

        var gone = await father.GetAsync($"{Url(testId)}/{old}");
        Assert.Equal(HttpStatusCode.Gone, gone.StatusCode);
        Assert.Equal("class_test_scan_deleted", await CodeAsync(gone));
        Assert.Equal(HttpStatusCode.OK, (await father.GetAsync($"{Url(testId)}/{young}")).StatusCode);
        Assert.Single(FilesOf(childId));

        var list = await JsonAsync(await father.GetAsync(Url(testId)));
        Assert.Equal(2, list.GetArrayLength());
        Assert.NotEqual(JsonValueKind.Null, list[0].GetProperty("deletedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, list[1].GetProperty("deletedAt").ValueKind);

        // The slot of the deleted page is free again: 1 stored + 5 + 4 fit, one more does not.
        Assert.Equal(HttpStatusCode.Created, (await father.PostAsync(Url(testId), Pages(5))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await father.PostAsync(Url(testId), Pages(4))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsync(Url(testId), Pages(1))).StatusCode);
    }

    /// <summary>
    /// Deleting a page removes its file; deleting the test removes the files of all its pages, and the folder of a deleted child
    /// goes with the child. Red when the delete leaves the file behind.
    /// </summary>
    [Fact]
    public async Task Loeschen_Nimmt_Die_Dateien_Mit()
    {
        var (father, childId, testId) = await FreshTestAsync();
        var added = await JsonAsync(await father.PostAsync(Url(testId), Pages(3)));
        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"{Url(testId)}/{added[0].GetProperty("id").GetInt32()}")).StatusCode);
        Assert.Equal(2, FilesOf(childId).Length);
        Assert.Equal(HttpStatusCode.NotFound, (await father.DeleteAsync($"{Url(testId)}/{added[0].GetProperty("id").GetInt32()}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"/api/v1/supervisor/class-tests/{testId}")).StatusCode);
        Assert.Empty(FilesOf(childId));
        Assert.Equal(0, WithDb(db => db.KlassenarbeitScans.Count(s => s.KlassenarbeitId == testId)));
    }
}
