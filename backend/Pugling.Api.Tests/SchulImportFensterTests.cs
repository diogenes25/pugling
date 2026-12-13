using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1780: the school-homework import fetches from WebUntis, then stores one homework per subject. A subject deleted in that
/// time must neither swallow the import (it reported "0 taken over" and stored nothing) nor break it.
/// </summary>
public class SchulImportFensterTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private const int StudentId = 4712;
    private static readonly DateTimeOffset Wednesday = new(2026, 12, 2, 14, 30, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Wednesday.UtcDateTime);

    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();

    private static bool Reads(DbCommand c, string table) =>
        c.CommandText.Contains($"FROM \"{table}\"", StringComparison.Ordinal);

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = host.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    /// <summary>A child with school access, a subject of its own matching the WebUntis entry, and the entry itself.</summary>
    private async Task<(HttpClient Father, int ChildId, int SubjectId, string SubjectName)> SetupAsync()
    {
        host.Clock.FreezeAt(Wednesday);
        var father = await TestApi.AdultAsync(host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Importkind"), pin = "1357" }));
        await new SupervisorApi(father).SetSchoolAccountAsync(childId,
            new SetSchoolAccountDto("nessa.webuntis.com", "test-gymnasium", "eltern.test", "Pw-1234", StudentId));
        var name = TestApi.UniqueName("Importfach");
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name }));
        var entryId = Random.Shared.Next(100_000, 999_999);
        _fake.Next = (_, _, _) => [new WebUntisHomework(entryId, name, "Frau Muster", Today, Today.AddDays(2), "Aufgabe", null, false, [StudentId])];
        return (father, childId, subjectId, name);
    }

    private async Task<JsonElement> RunAsync(HttpClient father, int childId, DeleteInWriteWindow window)
    {
        using var windowed = host.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureDbContext<PuglingDbContext>(o => o.AddInterceptors(window))));
        var client = windowed.CreateClient();
        client.DefaultRequestHeaders.Authorization = father.DefaultRequestHeaders.Authorization;
        window.Armed = true;
        var res = await client.PostAsync($"/api/v1/supervisor/children/{childId}/school-homework/import", null);
        Assert.True(res.IsSuccessStatusCode, $"import {(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        Assert.True(window.Deleting is not null, "the subject delete must have started inside the import");
        var deleted = await window.Deleting!;
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, $"delete {(int)deleted.StatusCode}: {await deleted.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>
    /// B-1780 AK 1: the subject goes between the fetch and the store. The import still takes the entry over - without a
    /// subject, its name leading the text. Red without the check of the subject under the lock: the insert meets the foreign
    /// key and the catch reports 0.
    /// </summary>
    [Fact]
    public async Task Fach_Geloescht_Zwischen_Abruf_Und_Speichern_Uebernimmt_Ohne_Fach()
    {
        var (father, childId, subjectId, name) = await SetupAsync();
        var window = new DeleteInWriteWindow(c => Reads(c, "Subjects"), () => father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}"));

        var imported = await RunAsync(father, childId, window);

        Assert.Equal(1, imported.GetProperty("taken").GetInt32());
        var homework = Read(db => db.Homeworks.AsNoTracking().Single(h => h.ChildId == childId));
        Assert.Null(homework.SubjectId);
        Assert.StartsWith(name + ":", homework.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// B-1780 AK 2: the subject delete comes once the import holds the lock. It waits; the homework is stored with its
    /// subject, which the delete then clears. The window opens at the second read of the import table: the fetch reads it
    /// once before the lock (<c>SchoolHomeworkService.FetchAsync</c>), the "already taken over" check under it. Red without
    /// the lock: the delete slips in before the insert - foreign key, the catch reports 0.
    /// </summary>
    [Fact]
    public async Task Fach_Loeschen_Waehrend_Des_Speicherns_Wartet_Auf_Den_Import()
    {
        var (father, childId, subjectId, _) = await SetupAsync();
        var reads = 0;
        var window = new DeleteInWriteWindow(c => Reads(c, "SchoolHomeworkImports") && ++reads == 2,
            () => father.DeleteAsync($"/api/v1/creator/subjects/{subjectId}"));

        var imported = await RunAsync(father, childId, window);

        Assert.Equal(1, imported.GetProperty("taken").GetInt32());
        Assert.Null(Read(db => db.Homeworks.AsNoTracking().Single(h => h.ChildId == childId)).SubjectId);
    }
}
