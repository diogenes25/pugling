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
