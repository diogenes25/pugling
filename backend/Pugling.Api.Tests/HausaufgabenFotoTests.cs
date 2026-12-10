using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-761: the photos of a homework hand-in - stored next to the database, never public, readable only by the child and its
/// supervisors, re-encoded, at most five per hand-in, deleted 30 days after acceptance while the hand-in keeps counting, and a
/// hand-in without a photo is no hand-in.
/// </summary>
public class HausaufgabenFotoTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string Url(int childId) => $"/api/v1/supervisor/children/{childId}/homework";

    private async Task<(HttpClient Father, int ChildId, HttpClient Child)> FreshChildAsync(string pin)
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Foto-Kind"), pin }));
        return (father, childId, await TestApi.ChildAsync(factory, childId, pin));
    }

    private static async Task<int> HomeworkAsync(HttpClient father, int childId, DateOnly? dueOn = null) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync(Url(childId), new { text = "S. 12 Nr. 3", dueOn = dueOn ?? Today.AddDays(1) }));

    private T WithDb<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private string[] FilesOf(int childId)
    {
        var folder = Path.Combine(factory.HomeworkPhotosPath, childId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return Directory.Exists(folder) ? Directory.GetFiles(folder) : [];
    }

    private static int PhotoId(JsonElement homework, int submission = 0, int photo = 0) =>
        homework.GetProperty("submissions")[submission].GetProperty("photos")[photo].GetProperty("id").GetInt32();

    private static async Task<string> CodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    /// <summary>Accepted <paramref name="daysAgo"/> days ago: the acceptance time moved back, nothing else.</summary>
    private void AcceptedDaysAgo(int homeworkId, int daysAgo)
    {
        var at = DateTime.UtcNow.AddDays(-daysAgo);
        WithDb(db => db.Homeworks.Where(h => h.Id == homeworkId).ExecuteUpdate(h => h.SetProperty(x => x.ReviewedAt, at)));
    }

    /// <summary>
    /// AK 1: the photo lands as a re-encoded WebP in the child's folder, the supervisor and the child read it with their token
    /// (no-store), and neither a foreign supervisor nor a sibling nor the public media path reaches it. Red when the photo is
    /// served under the media URL, when the supervisor route loses its ownership check, or when the child route reads another
    /// child's photo.
    /// </summary>
    [Fact]
    public async Task Foto_Lesen_Nur_Kind_Und_Eigener_Supervisor()
    {
        var (father, childId, child) = await FreshChildAsync("7611");
        var homeworkId = await HomeworkAsync(father, childId);
        var handedIn = await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId));
        Assert.Equal("Submitted", handedIn.GetProperty("status").GetString());
        var photo = handedIn.GetProperty("submissions")[0].GetProperty("photos")[0];
        Assert.Equal(40, photo.GetProperty("width").GetInt32());
        Assert.Equal(JsonValueKind.Null, photo.GetProperty("deletedAt").ValueKind);
        var photoId = photo.GetProperty("id").GetInt32();

        var file = Assert.Single(FilesOf(childId));
        Assert.EndsWith(".webp", file, StringComparison.Ordinal);

        var byFather = await father.GetAsync($"{Url(childId)}/{homeworkId}/photos/{photoId}");
        Assert.Equal(HttpStatusCode.OK, byFather.StatusCode);
        Assert.Equal("image/webp", byFather.Content.Headers.ContentType?.MediaType);
        Assert.True(byFather.Headers.CacheControl?.NoStore, "a child's photo must not be cached");
        var bytes = await byFather.Content.ReadAsByteArrayAsync();
        // Re-encoded: the PNG that went up comes back as WebP ("RIFF....WEBP"), so no metadata block of the source survives.
        Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal("WEBP", Encoding.ASCII.GetString(bytes, 8, 4));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(file));

        Assert.Equal(HttpStatusCode.OK, (await child.GetAsync($"/api/v1/student/homework/{homeworkId}/photos/{photoId}")).StatusCode);

        // A foreign supervisor: the child is not his.
        var otherAdult = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremder"), pin = "7699" }));
        var stranger = await TestApi.AdultAsync(factory, otherAdult, "7699");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Url(childId)}/{homeworkId}/photos/{photoId}")).StatusCode);

        // A sibling: same supervisor, other child - the child route reads only the own homework.
        var siblingId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Foto-Geschwister"), pin = "7612" }));
        var sibling = await TestApi.ChildAsync(factory, siblingId, "7612");
        Assert.Equal(HttpStatusCode.NotFound,
            (await sibling.GetAsync($"/api/v1/student/homework/{homeworkId}/photos/{photoId}")).StatusCode);

        // Not public: neither under the media path nor without a token. The two media probes are a declaration of intent -
        // they turn red only if somebody moves the photo folder under the served media root.
        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/media/{childId}/{Path.GetFileName(file)}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/media/{Path.GetFileName(file)}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/v1/student/homework/{homeworkId}/photos/{photoId}")).StatusCode);
    }

    /// <summary>
    /// AK 2: a child cannot hand photos in for another child's homework - nothing is written, neither row nor file. Red when
    /// the ownership check on the upload is missing.
    /// </summary>
    [Fact]
    public async Task Fremde_Hausaufgabe_Bekommt_Kein_Foto()
    {
        var (father, childId, _) = await FreshChildAsync("7613");
        var siblingId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Foto-Dieb"), pin = "7614" }));
        var thief = await TestApi.ChildAsync(factory, siblingId, "7614");
        var homeworkId = await HomeworkAsync(father, childId);

        var steal = await TestApi.SubmitHomeworkAsync(thief, homeworkId);
        Assert.Equal(HttpStatusCode.NotFound, steal.StatusCode);
        Assert.Empty(FilesOf(siblingId));
        Assert.Empty(FilesOf(childId));
        Assert.Equal(0, WithDb(db => db.HomeworkSubmissions.Count(s => s.HomeworkId == homeworkId)));
    }

    /// <summary>
    /// AK 3: a file over the limit and a file that is no image are refused with 400 and leave nothing behind. Red when the
    /// size check or the decode is missing from the hand-in.
    /// </summary>
    [Fact]
    public async Task Zu_Gross_Oder_Kein_Bild_Wird_Abgelehnt()
    {
        var (father, childId, child) = await FreshChildAsync("7615");
        var homeworkId = await HomeworkAsync(father, childId);
        var url = $"/api/v1/student/homework/{homeworkId}/submissions";

        var tooLarge = await child.PostAsync(url, TestApi.HomeworkPhotos(1, new byte[10 * 1024 * 1024 + 1]));
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        Assert.Equal("media_upload_too_large", await CodeAsync(tooLarge));

        var notAnImage = await child.PostAsync(url, TestApi.HomeworkPhotos(1, Encoding.UTF8.GetBytes("kein Bild, nur Text")));
        Assert.Equal(HttpStatusCode.BadRequest, notAnImage.StatusCode);
        Assert.Equal("media_not_an_image", await CodeAsync(notAnImage));

        Assert.Empty(FilesOf(childId));
        Assert.Equal(0, WithDb(db => db.HomeworkSubmissions.Count(s => s.HomeworkId == homeworkId)));
    }

    /// <summary>
    /// Review finding: a small file can describe a huge image. A PNG whose header claims 8000 × 8000 pixels (64 MP) is
    /// refused before decoding. Red when the pixel bound is missing (the decode then runs and fails differently).
    /// </summary>
    [Fact]
    public async Task Riesenbild_Wird_Vor_Dem_Dekodieren_Abgelehnt()
    {
        var (father, childId, child) = await FreshChildAsync("7625");
        var homeworkId = await HomeworkAsync(father, childId);

        var res = await child.PostAsync($"/api/v1/student/homework/{homeworkId}/submissions",
            TestApi.HomeworkPhotos(1, PngHeaderOnly(8000, 8000)));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var problem = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("media_not_an_image", problem.GetProperty("code").GetString());
        Assert.Contains("megapixels", problem.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Empty(FilesOf(childId));
    }

    /// <summary>
    /// Review finding: a phone stores an upright photo sideways plus an EXIF orientation tag. The stored photo is upright:
    /// a 40 × 30 JPEG tagged "rotate 90°" comes back 30 × 40. Red when the orientation is dropped with the metadata.
    /// </summary>
    [Fact]
    public async Task Hochkant_Foto_Bleibt_Hochkant()
    {
        var (father, childId, child) = await FreshChildAsync("7626");
        var homeworkId = await HomeworkAsync(father, childId);

        var handedIn = await JsonAsync(await child.PostAsync($"/api/v1/student/homework/{homeworkId}/submissions",
            TestApi.HomeworkPhotos(1, JpegWithOrientation(40, 30, orientation: 6))));
        var photo = handedIn.GetProperty("submissions")[0].GetProperty("photos")[0];
        Assert.Equal(30, photo.GetProperty("width").GetInt32());
        Assert.Equal(40, photo.GetProperty("height").GetInt32());
    }

    /// <summary>A JPEG with an EXIF APP1 segment carrying only the orientation tag (0x0112), inserted after the SOI marker.</summary>
    private static byte[] JpegWithOrientation(int width, int height, ushort orientation)
    {
        using var bitmap = new SkiaSharp.SKBitmap(width, height);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap)) canvas.Clear(SkiaSharp.SKColors.Orange);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        var jpeg = image.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90).ToArray();
        byte[] app1 =
        [
            0xFF, 0xE1, 0x00, 0x22, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'I', (byte)'I', 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, // TIFF header, little endian, IFD at 8
            0x01, 0x00, // one entry
            0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientation, 0x00, 0x00, 0x00, // Orientation, SHORT, 1
            0x00, 0x00, 0x00, 0x00, // no next IFD
        ];
        return [.. jpeg[..2], .. app1, .. jpeg[2..]];
    }

    /// <summary>A PNG with a real header for <paramref name="width"/> × <paramref name="height"/> and an empty image stream.</summary>
    private static byte[] PngHeaderOnly(int width, int height)
    {
        var png = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        byte[] ihdr = [.. BigEndian(width), .. BigEndian(height), 8, 6, 0, 0, 0];
        Chunk(png, "IHDR", ihdr);
        Chunk(png, "IDAT", [0x78, 0x9C, 0x03, 0x00, 0x00, 0x00, 0x00, 0x01]);
        Chunk(png, "IEND", []);
        return [.. png];

        static byte[] BigEndian(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        static void Chunk(List<byte> png, string type, byte[] data)
        {
            byte[] typed = [.. Encoding.ASCII.GetBytes(type), .. data];
            png.AddRange(BigEndian(data.Length));
            png.AddRange(typed);
            png.AddRange(BigEndian((int)Crc32(typed)));
        }
        static uint Crc32(byte[] bytes)
        {
            var crc = 0xFFFFFFFFu;
            foreach (var b in bytes)
            {
                crc ^= b;
                for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
            return ~crc;
        }
    }

    /// <summary>
    /// Decision 7: at most five photos per hand-in - six at once are refused, and so is a sixth spread over two calls; after a
    /// rework the next hand-in has five again. Red when the bound is missing, when it counts only the call (3 + 3 passes), or
    /// when it counts the whole homework (the hand-in after the rework fails).
    /// </summary>
    [Fact]
    public async Task Hoechstens_Fuenf_Fotos_Je_Abgabe()
    {
        var (father, childId, child) = await FreshChildAsync("7616");
        var homeworkId = await HomeworkAsync(father, childId);

        var six = await TestApi.SubmitHomeworkAsync(child, homeworkId, photos: 6);
        Assert.Equal(HttpStatusCode.BadRequest, six.StatusCode);
        Assert.Equal("homework_photo_limit", await CodeAsync(six));

        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId, photos: 3));
        var threeMore = await TestApi.SubmitHomeworkAsync(child, homeworkId, photos: 3);
        Assert.Equal(HttpStatusCode.BadRequest, threeMore.StatusCode);
        Assert.Equal("homework_photo_limit", await CodeAsync(threeMore));
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId, photos: 2));
        Assert.Equal(5, FilesOf(childId).Length);

        await JsonAsync(await father.PostAsJsonAsync($"{Url(childId)}/{homeworkId}/rework", new { note = "Seite 13 fehlt" }));
        var afterRework = await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId, photos: 5));
        Assert.Equal("Submitted", afterRework.GetProperty("status").GetString());
        Assert.Equal(10, FilesOf(childId).Length);
    }

    /// <summary>
    /// AK 4: 30 days after acceptance the file is gone and the photo says so, the read answers 410, and the hand-in still
    /// counts - accepted, in time, no penalty. One day earlier nothing is deleted. Red when the deletion removes the hand-in
    /// row, leaves the file, or fires before the period is over.
    /// </summary>
    [Fact]
    public async Task Nach_Dreissig_Tagen_Ist_Das_Foto_Weg_Die_Abgabe_Zaehlt()
    {
        var (father, childId, child) = await FreshChildAsync("7617");
        var homeworkId = await HomeworkAsync(father, childId);
        var photoId = PhotoId(await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId)));
        await JsonAsync(await father.PostAsync($"{Url(childId)}/{homeworkId}/accept", null));

        AcceptedDaysAgo(homeworkId, 29);
        var stillThere = Assert.Single((await JsonAsync(await father.GetAsync($"{Url(childId)}?take=5"))).EnumerateArray());
        Assert.Equal(JsonValueKind.Null, stillThere.GetProperty("submissions")[0].GetProperty("photos")[0].GetProperty("deletedAt").ValueKind);
        Assert.Single(FilesOf(childId));

        AcceptedDaysAgo(homeworkId, 30);
        var gone = Assert.Single((await JsonAsync(await father.GetAsync($"{Url(childId)}?take=5"))).EnumerateArray());
        Assert.Equal(JsonValueKind.String, gone.GetProperty("submissions")[0].GetProperty("photos")[0].GetProperty("deletedAt").ValueKind);
        Assert.Empty(FilesOf(childId));
        Assert.Equal("Accepted", gone.GetProperty("status").GetString());
        Assert.True(gone.GetProperty("submissions")[0].GetProperty("inTime").GetBoolean());
        Assert.False(gone.GetProperty("penaltyCharged").GetBoolean());

        var read = await father.GetAsync($"{Url(childId)}/{homeworkId}/photos/{photoId}");
        Assert.Equal(HttpStatusCode.Gone, read.StatusCode);
        Assert.Equal("homework_photo_deleted", await CodeAsync(read));
        Assert.Equal(1, WithDb(db => db.HomeworkSubmissions.Count(s => s.HomeworkId == homeworkId)));
    }

    /// <summary>
    /// AK 4, the period counts from the ACCEPTANCE: a hand-in given back for rework long ago keeps its photos - the child may
    /// still hand in again and the supervisor compare. Red when the deletion keys on any review instead of the acceptance.
    /// </summary>
    [Fact]
    public async Task Zurueckgegebene_Abgabe_Behaelt_Ihre_Fotos()
    {
        var (father, childId, child) = await FreshChildAsync("7623");
        var homeworkId = await HomeworkAsync(father, childId);
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId));
        await JsonAsync(await father.PostAsJsonAsync($"{Url(childId)}/{homeworkId}/rework", new { note = "Nr. 4 fehlt" }));
        AcceptedDaysAgo(homeworkId, 40);

        var row = Assert.Single((await JsonAsync(await father.GetAsync($"{Url(childId)}?take=5"))).EnumerateArray());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("submissions")[0].GetProperty("photos")[0].GetProperty("deletedAt").ValueKind);
        Assert.Single(FilesOf(childId));
    }

    /// <summary>
    /// AK 4, the mark wins over a file left behind (a failed delete): a photo marked deleted is never handed out. Red when the
    /// read serves whatever file is still on the disk.
    /// </summary>
    [Fact]
    public async Task Als_Geloescht_Markiertes_Foto_Geht_Nie_Hinaus()
    {
        var (father, childId, child) = await FreshChildAsync("7624");
        var homeworkId = await HomeworkAsync(father, childId);
        var photoId = PhotoId(await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId)));
        var at = DateTime.UtcNow;
        WithDb(db => db.HomeworkPhotos.Where(p => p.Id == photoId).ExecuteUpdate(p => p.SetProperty(x => x.DeletedAt, at)));
        Assert.Single(FilesOf(childId));

        Assert.Equal(HttpStatusCode.Gone, (await father.GetAsync($"{Url(childId)}/{homeworkId}/photos/{photoId}")).StatusCode);
    }

    /// <summary>
    /// AK 4, lazy at the read: a supervisor opening the photo directly (a remembered link) gets 410 the moment the period is
    /// over, without anyone reading the list first. Red when the read does not purge.
    /// </summary>
    [Fact]
    public async Task Abruf_Nach_Ablauf_Loescht_Auch_Ohne_Liste()
    {
        var (father, childId, child) = await FreshChildAsync("7627");
        var homeworkId = await HomeworkAsync(father, childId);
        var photoId = PhotoId(await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId)));
        await JsonAsync(await father.PostAsync($"{Url(childId)}/{homeworkId}/accept", null));
        AcceptedDaysAgo(homeworkId, 31);

        var read = await father.GetAsync($"{Url(childId)}/{homeworkId}/photos/{photoId}");
        Assert.Equal(HttpStatusCode.Gone, read.StatusCode);
        Assert.Empty(FilesOf(childId));
    }

    /// <summary>
    /// Review finding: a photo the server cannot delete (held open, write-protected - here a directory in its place) is not
    /// marked deleted, the child's login still works, and a later run deletes and marks it. Red when the mark is set although
    /// the file stayed, or when the failed delete breaks the login.
    /// </summary>
    [Fact]
    public async Task Gescheitertes_Loeschen_Bleibt_Offen_Und_Sperrt_Den_Login_Nicht()
    {
        var (father, childId, child) = await FreshChildAsync("7628");
        var homeworkId = await HomeworkAsync(father, childId);
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId));
        await JsonAsync(await father.PostAsync($"{Url(childId)}/{homeworkId}/accept", null));
        AcceptedDaysAgo(homeworkId, 31);
        var file = Assert.Single(FilesOf(childId));
        File.Delete(file);
        Directory.CreateDirectory(file);
        await File.WriteAllTextAsync(Path.Combine(file, "blockiert.txt"), "x");

        await TestApi.ChildAsync(factory, childId, "7628");
        Assert.Null(WithDb(db => db.HomeworkPhotos.Single(p => p.Submission!.HomeworkId == homeworkId).DeletedAt));

        Directory.Delete(file, recursive: true);
        await TestApi.ChildAsync(factory, childId, "7628");
        Assert.NotNull(WithDb(db => db.HomeworkPhotos.Single(p => p.Submission!.HomeworkId == homeworkId).DeletedAt));
    }

    /// <summary>
    /// AK 4, lazy at the login: the child's login deletes an expired photo without anyone opening the list. Red when the
    /// login seam does not purge.
    /// </summary>
    [Fact]
    public async Task Login_Des_Kindes_Loescht_Abgelaufene_Fotos()
    {
        var (father, childId, child) = await FreshChildAsync("7618");
        var homeworkId = await HomeworkAsync(father, childId);
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, homeworkId));
        await JsonAsync(await father.PostAsync($"{Url(childId)}/{homeworkId}/accept", null));
        AcceptedDaysAgo(homeworkId, 31);
        Assert.Single(FilesOf(childId));

        await TestApi.ChildAsync(factory, childId, "7618");
        Assert.Empty(FilesOf(childId));
        Assert.NotNull(WithDb(db => db.HomeworkPhotos.Single(p => p.Submission!.HomeworkId == homeworkId).DeletedAt));
    }

    /// <summary>
    /// AK 5: a hand-in without a photo is refused and does not avert the penalty - neither an empty form nor a call without a
    /// body. Red when an empty hand-in creates a submission.
    /// </summary>
    [Fact]
    public async Task Abgabe_Ohne_Foto_Wendet_Den_Malus_Nicht_Ab()
    {
        var (father, childId, child) = await FreshChildAsync("7619");
        var homeworkId = await HomeworkAsync(father, childId, Today);
        var url = $"/api/v1/student/homework/{homeworkId}/submissions";

        var empty = await child.PostAsync(url, TestApi.HomeworkPhotos(0));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("validation_error", await CodeAsync(empty));
        Assert.False((await child.PostAsync(url, null)).IsSuccessStatusCode);
        Assert.Equal(0, WithDb(db => db.HomeworkSubmissions.Count(s => s.HomeworkId == homeworkId)));

        // The due day passes without a hand-in: tomorrow's settlement books the penalty.
        using var scope = factory.Services.CreateScope();
        var homework = scope.ServiceProvider.GetRequiredService<HomeworkService>();
        Assert.Equal(2, await homework.SettleAsync(childId, Today.AddDays(1), CancellationToken.None));
    }

    /// <summary>
    /// The files follow the rows: deleting the homework and deleting the child both take the photos along. Red when a deleted
    /// homework or child leaves a photo on the disk.
    /// </summary>
    [Fact]
    public async Task Loeschen_Nimmt_Die_Dateien_Mit()
    {
        var (father, childId, child) = await FreshChildAsync("7620");
        var first = await HomeworkAsync(father, childId);
        var second = await HomeworkAsync(father, childId);
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, first, photos: 2));
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, second));
        Assert.Equal(3, FilesOf(childId).Length);

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"{Url(childId)}/{first}")).StatusCode);
        Assert.Single(FilesOf(childId));

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"/api/v1/supervisor/children/{childId}")).StatusCode);
        Assert.Empty(FilesOf(childId));
    }

    /// <summary>
    /// The second way a child disappears: its only supervisor deletes his own account, and the orphaned child goes with it -
    /// its photos too. Red when the adult deletion leaves the orphaned child's photo folder behind.
    /// </summary>
    [Fact]
    public async Task Verwaistes_Kind_Nimmt_Seine_Fotos_Mit()
    {
        var adultId = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Einzel-Papa"), pin = "7621" }));
        var papa = await TestApi.AdultAsync(factory, adultId, "7621");
        var childId = await TestApi.IdAsync(await papa.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Einzel-Kind"), pin = "7622" }));
        var child = await TestApi.ChildAsync(factory, childId, "7622");
        await JsonAsync(await TestApi.SubmitHomeworkAsync(child, await HomeworkAsync(papa, childId)));
        Assert.Single(FilesOf(childId));

        Assert.Equal(HttpStatusCode.NoContent, (await papa.DeleteAsync($"/api/v1/supervisor/adults/{adultId}")).StatusCode);
        Assert.Empty(FilesOf(childId));
    }

    /// <summary>
    /// B-1321 AK 2: a second hand-in that commits right after this one counted the photos of the round makes this one lose -
    /// <c>409 concurrency_conflict</c>, no row, and the files it had already written are gone. Red when the hand-in does not
    /// bump the child's stamp (both write, up to ten photos per round), when it reads the child only after counting (the
    /// winner's stamp would look like its own), or when the loser leaves its files behind.
    /// </summary>
    [Fact]
    public async Task Parallele_Abgabe_Verliert_Und_Raeumt_Auf()
    {
        var (father, childId, child) = await FreshChildAsync("7632");
        var homeworkId = await HomeworkAsync(father, childId);
        string connectionString;
        using (var scope = factory.Services.CreateScope())
            connectionString = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Database.GetConnectionString()!;
        var winner = new ParallelHandIn(connectionString, childId);
        using var host = factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(winner))));
        var loser = host.CreateClient();
        loser.DefaultRequestHeaders.Authorization = child.DefaultRequestHeaders.Authorization;
        winner.Armed = true;

        var res = await loser.PostAsync($"/api/v1/student/homework/{homeworkId}/submissions", TestApi.HomeworkPhotos(3));

        Assert.True(winner.Fired, "the parallel hand-in must have committed inside the loser's request");
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("concurrency_conflict", await CodeAsync(res));
        Assert.Empty(FilesOf(childId));
        Assert.Equal(0, WithDb(db => db.HomeworkSubmissions.Count(s => s.HomeworkId == homeworkId)));
    }

    // Plays the parallel hand-in: on the first command after the loser read the homework with its photos (so after it
    // counted the round), another connection commits and bumps the child's stamp - all a winner leaves behind that the loser
    // can see. Armed only for the loser's request, so the login and setup traffic of the host pass untouched.
    private sealed class ParallelHandIn(string connectionString, int childId) : DbCommandInterceptor
    {
        private bool _sawHomework;

        public bool Armed { get; set; }

        public bool Fired { get; private set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (Armed && !Fired)
            {
                if (_sawHomework) await BumpAsync(cancellationToken);
                else if (command.CommandText.Contains("FROM \"Homeworks\"", StringComparison.Ordinal)) _sawHomework = true;
            }
            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        private async Task BumpAsync(CancellationToken ct)
        {
            Fired = true;
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE Children SET ConcurrencyStamp = $stamp WHERE Id = $child";
            command.Parameters.AddWithValue("$stamp", Guid.NewGuid().ToString().ToUpperInvariant());
            command.Parameters.AddWithValue("$child", childId);
            await command.ExecuteNonQueryAsync(ct);
        }
    }
}
