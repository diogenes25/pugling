using System.Net;

namespace Pugling.Api.Tests;

/// <summary>
/// The tower game's APK is served anonymously from <c>/download/pugling-tower.apk</c> when the heimnetz script has
/// dropped it next to the API, and is a plain 404 otherwise (the frontend hides its install button on that).
/// </summary>
public class AppDownloadTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly string ApkPath = Path.Combine(AppContext.BaseDirectory, "downloads", "pugling-tower.apk");

    [Fact]
    public async Task Apk_Ohne_Datei_Ist_404_Mit_Datei_Anonym_Als_Apk_Ausgeliefert()
    {
        var client = factory.CreateClient(); // deliberately not signed in
        Assert.False(File.Exists(ApkPath), "test precondition: no APK next to the test host");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/download/pugling-tower.apk")).StatusCode);

        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath)!);
        await File.WriteAllBytesAsync(ApkPath, [1, 2, 3, 4]);
        try
        {
            var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/download/pugling-tower.apk"));
            Assert.Equal(HttpStatusCode.OK, head.StatusCode);
            Assert.Equal("application/vnd.android.package-archive", head.Content.Headers.ContentType?.MediaType);

            var get = await client.GetAsync("/download/pugling-tower.apk");
            Assert.Equal([1, 2, 3, 4], await get.Content.ReadAsByteArrayAsync());
        }
        finally
        {
            File.Delete(ApkPath);
        }
    }
}

/// <summary>
/// The tower game's web build is served at <c>/turm/</c> (a PWA for phones whose Family Link forbids an APK).
/// The route only exists when the folder is there at host start, so it is created before the first client.
/// </summary>
public class TowerWebGameTests : IClassFixture<PuglingWebAppFactory>, IDisposable
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "turm");
    private readonly HttpClient _client;

    public TowerWebGameTests(PuglingWebAppFactory factory)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, "index.html"), "<html>tower</html>");
        File.WriteAllBytes(Path.Combine(Folder, "index.pck"), [1, 2, 3]);
        _client = factory.CreateClient(new() { AllowAutoRedirect = false });
    }

    public void Dispose() => Directory.Delete(Folder, recursive: true);

    [Fact]
    public async Task Ordner_Liefert_Die_Startseite_Und_Ohne_Schraegstrich_Eine_Weiterleitung()
    {
        var folder = await _client.GetAsync("/turm/");
        Assert.Equal(HttpStatusCode.OK, folder.StatusCode);
        Assert.Equal("<html>tower</html>", await folder.Content.ReadAsStringAsync());

        var bare = await _client.GetAsync("/turm");
        Assert.Equal(HttpStatusCode.Redirect, bare.StatusCode);
        Assert.Equal("/turm/", bare.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Spieldaten_Mit_Unbekannter_Endung_Werden_Ausgeliefert()
    {
        var pck = await _client.GetAsync("/turm/index.pck");
        Assert.Equal(HttpStatusCode.OK, pck.StatusCode);
        Assert.Equal([1, 2, 3], await pck.Content.ReadAsByteArrayAsync());
    }
}
