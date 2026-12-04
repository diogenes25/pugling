using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// B-654: a child's WebUntis access and the homework read through it. The connector is replaced by
/// <see cref="FakeWebUntisConnector"/>; what goes over the wire to WebUntis is <see cref="WebUntisConnectorTests"/>' part.
/// The test zone is UTC, so "today" is the UTC calendar day.
/// </summary>
public class SchoolHomeworkTests(SchoolWebAppFactory host) : IClassFixture<SchoolWebAppFactory>
{
    private const string Secret = "Geheim-Pw-7c41";
    private const int StudentId = 4711;
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly FakeWebUntisConnector _fake = host.Fake.Reset();
    private readonly SchoolWebAppFactory _host = host;

    private static string Account(int childId) => $"/api/v1/supervisor/children/{childId}/school-account";
    private static string Homework(int childId) => $"/api/v1/supervisor/children/{childId}/school-homework";

    private static object Access(string? password = Secret, int studentId = StudentId, string server = "nessa.webuntis.com") =>
        new { server, school = "test-gymnasium", userName = "eltern.test", password, studentId };

    private async Task<(HttpClient Father, int ChildId)> FreshChildAsync()
    {
        var father = await TestApi.AdultAsync(_host);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Schulkind"), pin = "1357" }));
        return (father, childId);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == status, $"{(int)res.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }

    private static WebUntisHomework Hw(long id, string subject, DateOnly due, bool completed = false, long elementId = StudentId) =>
        new(id, subject, "Frau Muster", due.AddDays(-3), due, $"Aufgabe {id}", null, completed, [elementId]);

    [Fact]
    public async Task Zugang_Wird_Gesetzt_Geaendert_Und_Geloescht()
    {
        var (father, childId) = await FreshChildAsync();
        Assert.False((await JsonAsync(await father.GetAsync(Account(childId)))).GetProperty("configured").GetBoolean());

        // Setting up without a password would store an access that can never log in.
        await AssertProblemAsync(await father.PutAsJsonAsync(Account(childId), Access(password: null)),
            HttpStatusCode.BadRequest, "validation_error");

        var set = await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        Assert.True(set.GetProperty("configured").GetBoolean());
        Assert.Equal("eltern.test", set.GetProperty("userName").GetString());
        Assert.Equal(StudentId, set.GetProperty("studentId").GetInt32());

        // A change without a password keeps the stored one: the next fetch still logs in with it.
        var changed = await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access(password: null, studentId: 815)));
        Assert.Equal(815, changed.GetProperty("studentId").GetInt32());
        _fake.Next = (_, _, _) => [];
        await JsonAsync(await father.GetAsync(Homework(childId)));
        Assert.Equal(Secret, _fake.LastLogin!.Password);
        Assert.Equal("nessa.webuntis.com", _fake.LastLogin.Server);

        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync(Account(childId))).StatusCode);
        Assert.False((await JsonAsync(await father.GetAsync(Account(childId)))).GetProperty("configured").GetBoolean());
        await AssertProblemAsync(await father.DeleteAsync(Account(childId)), HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Fremder_Supervisor_Und_Das_Kind_Erreichen_Den_Zugang_Nicht()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));

        var stranger = await TestApi.AdultAsync(_host, await TestApi.IdAsync(await _host.CreateClient().PostAsJsonAsync(
            "/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Fremd"), pin = "2468" })), "2468");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(Account(childId))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PutAsJsonAsync(Account(childId), Access(password: "x1234"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(Homework(childId))).StatusCode);

        // The child itself carries no supervisor role: its school password is none of its business either.
        var child = await TestApi.ChildAsync(_host, childId, "1357");
        Assert.Equal(HttpStatusCode.Forbidden, (await child.GetAsync(Account(childId))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.GetAsync(Homework(childId))).StatusCode);
    }

    [Fact]
    public async Task Das_Passwort_Steht_In_Keiner_Antwort()
    {
        var (father, childId) = await FreshChildAsync();
        var bodies = new List<string>();
        async Task Collect(Task<HttpResponseMessage> call) => bodies.Add(await (await call).Content.ReadAsStringAsync());

        await Collect(father.PutAsJsonAsync(Account(childId), Access()));
        await Collect(father.GetAsync(Account(childId)));
        _fake.Next = (_, _, _) => [Hw(1, "Englisch", Today)];
        await Collect(father.GetAsync(Homework(childId)));
        _fake.Next = (_, _, _) => throw new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "rejected");
        await Collect(father.GetAsync(Homework(childId)));
        await Collect(father.GetAsync(Account(childId)));
        await Collect(father.GetAsync($"/api/v1/supervisor/children/{childId}"));

        Assert.Equal(6, bodies.Count);
        Assert.All(bodies, b => Assert.DoesNotContain(Secret, b, StringComparison.Ordinal));
        // The check above would pass on empty bodies too; the success answers must actually have arrived.
        Assert.Contains("eltern.test", bodies[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task In_Der_Datenbank_Liegt_Das_Passwort_Nicht_Im_Klartext()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));

        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        await using var connection = new SqliteConnection(db.Database.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM SchoolAccounts WHERE ChildId = $id";
        command.Parameters.AddWithValue("$id", childId);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var raw = string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i))));
        Assert.Contains("eltern.test", raw, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Abruf_Filtert_Auf_Das_Kind_Ordnet_Das_Fach_Zu_Und_Erkennt_Verpasst()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        var englisch = await TestApi.DefaultSubjectIdAsync(father);
        _fake.Next = (_, _, _) =>
        [
            Hw(10, "ENGLISCH", Today.AddDays(2)),
            Hw(11, "Franz.", Today.AddDays(1)),
            Hw(12, "Englisch", Today.AddDays(-1)),
            Hw(13, "Englisch", Today.AddDays(-2), completed: true),
            Hw(14, "Englisch", Today),
            Hw(15, "Englisch", Today, elementId: 999), // a sibling's homework seen through the parents' login
        ];

        var list = (await JsonAsync(await father.GetAsync(Homework(childId)))).EnumerateArray().ToList();

        Assert.Equal([13L, 12L, 14L, 11L, 10L], list.Select(h => h.GetProperty("id").GetInt64()));
        JsonElement One(long id) => list.Single(h => h.GetProperty("id").GetInt64() == id);
        Assert.Equal(englisch, One(10).GetProperty("subjectId").GetInt32());
        Assert.Equal("ENGLISCH", One(10).GetProperty("subject").GetString());
        Assert.Equal(JsonValueKind.Null, One(11).GetProperty("subjectId").ValueKind);
        Assert.True(One(12).GetProperty("missed").GetBoolean());
        Assert.False(One(13).GetProperty("missed").GetBoolean());
        Assert.True(One(13).GetProperty("completed").GetBoolean());
        Assert.False(One(14).GetProperty("missed").GetBoolean()); // due today: there is still time
        Assert.Equal("Frau Muster", One(10).GetProperty("teacher").GetString());

        // Default period: a week back, a month ahead.
        Assert.Equal((Today.AddDays(-7), Today.AddDays(30)), (_fake.LastFrom, _fake.LastTo));

        var account = await JsonAsync(await father.GetAsync(Account(childId)));
        Assert.NotEqual(JsonValueKind.Null, account.GetProperty("lastFetchAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, account.GetProperty("lastFetchError").ValueKind);
    }

    /// <summary>
    /// B-1444: a short name finds its subject over the school's long name, and the live list shows the long name (AK 5).
    /// Per case the change that turns it red: 20 without the long-name branch; 21 if ambiguity took the first subject (AK 6);
    /// 22 if the long name came before the raw name (decision 1, raw first); 23 if a long name without a Pugling subject
    /// voided the one that has one; 24 if several long names were joined or the first one shown. Case 25 is a statement of intent, not a probe: a blank name
    /// stays without subject and name, and no change of this story turns it red.
    /// </summary>
    [Fact]
    public async Task Kuerzel_Trifft_Das_Fach_Ueber_Den_Langnamen()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        var latein = TestApi.UniqueName("Latein");
        var lateinId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = latein }));
        var other = TestApi.UniqueName("Darstellendes Spiel");
        var otherId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = other }));
        _fake.Next = (_, _, _) =>
        [
            Hw(20, "L", Today.AddDays(1)) with { LongNames = [latein.ToUpperInvariant()] },
            Hw(21, "d8", Today.AddDays(1)) with { LongNames = [latein, other] },
            Hw(22, latein, Today.AddDays(1)) with { LongNames = [other] },
            Hw(23, "Ku", Today.AddDays(1)) with { LongNames = ["Kunst ohne Fach", other] },
            Hw(24, "X", Today.AddDays(1)) with { LongNames = ["Erstes", "Zweites"] },
            Hw(25, "", Today.AddDays(1)),
        ];

        var list = (await JsonAsync(await father.GetAsync(Homework(childId)))).EnumerateArray().ToList();

        JsonElement One(long id) => list.Single(h => h.GetProperty("id").GetInt64() == id);
        int? SubjectId(long id) => One(id).GetProperty("subjectId") is { ValueKind: JsonValueKind.Number } v ? v.GetInt32() : null;
        Assert.Equal((lateinId, latein.ToUpperInvariant()), (SubjectId(20), One(20).GetProperty("subject").GetString()));
        Assert.Equal(((int?)null, "d8"), (SubjectId(21), One(21).GetProperty("subject").GetString()));
        Assert.Equal((lateinId, other), (SubjectId(22), One(22).GetProperty("subject").GetString()));
        Assert.Equal((otherId, "Ku"), (SubjectId(23), One(23).GetProperty("subject").GetString()));
        Assert.Equal(((int?)null, "X"), (SubjectId(24), One(24).GetProperty("subject").GetString()));
        Assert.Equal(((int?)null, ""), (SubjectId(25), One(25).GetProperty("subject").GetString()));
    }

    [Fact]
    public async Task Abruf_Reicht_Den_Zeitraum_Durch_Und_Prueft_Ihn()
    {
        var (father, childId) = await FreshChildAsync();
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.Conflict, "school_account_missing");

        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        _fake.Next = (_, _, _) => [];
        await JsonAsync(await father.GetAsync($"{Homework(childId)}?from=2026-11-02&to=2026-11-20"));
        Assert.Equal((new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 20)), (_fake.LastFrom, _fake.LastTo));

        await AssertProblemAsync(await father.GetAsync($"{Homework(childId)}?from=2026-11-20&to=2026-11-19"),
            HttpStatusCode.BadRequest, "validation_error");
        // 367 days counted inclusively are one too many; 366 (a leap year's worth) still go through.
        await AssertProblemAsync(await father.GetAsync($"{Homework(childId)}?from=2026-01-01&to=2027-01-02"),
            HttpStatusCode.BadRequest, "validation_error");
        await JsonAsync(await father.GetAsync($"{Homework(childId)}?from=2026-01-01&to=2027-01-01"));
    }

    [Fact]
    public async Task Login_Abgelehnt_Und_Schule_Weg_Werden_Eigene_Codes_Und_Am_Zugang_Vermerkt()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));

        _fake.Next = (_, _, _) => throw new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "rejected");
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.Conflict, "school_login_failed");
        Assert.Equal("school_login_failed", (await JsonAsync(await father.GetAsync(Account(childId)))).GetProperty("lastFetchError").GetString());

        // Correcting the access clears the stale verdict before any fetch.
        var corrected = await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access(password: "neu-5678")));
        Assert.Equal(JsonValueKind.Null, corrected.GetProperty("lastFetchError").ValueKind);
        Assert.Equal(JsonValueKind.Null, corrected.GetProperty("lastFetchAt").ValueKind);

        _fake.Next = (_, _, _) => throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "timeout");
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.BadGateway, "school_unreachable");
        Assert.Equal("school_unreachable", (await JsonAsync(await father.GetAsync(Account(childId)))).GetProperty("lastFetchError").GetString());
        // An unreachable school is no verdict on the login: the next fetch tries again.
        _fake.Next = (_, _, _) => [];
        await JsonAsync(await father.GetAsync(Homework(childId)));
    }

    [Fact]
    public async Task Ein_Abgelehnter_Login_Wird_Erst_Nach_Dem_Speichern_Wieder_Versucht()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        _fake.Next = (_, _, _) => throw new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "rejected");
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.Conflict, "school_login_failed");
        Assert.Equal(1, _fake.Calls);

        // Every retry with the known-wrong password would count toward the school's lockout of the parents' login.
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.Conflict, "school_login_failed");
        Assert.Equal(1, _fake.Calls);

        // The way out the message names: save the access again - here without retyping the password.
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access(password: null)));
        _fake.Next = (_, _, _) => [];
        await JsonAsync(await father.GetAsync(Homework(childId)));
        Assert.Equal(2, _fake.Calls);
    }

    [Fact]
    public async Task Ein_Waehrend_Des_Abrufs_Gespeicherter_Zugang_Erbt_Das_Alte_Urteil_Nicht()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        _fake.Next = (_, _, _) =>
        {
            // The father saves a corrected password while the fetch with the old one is still at the school.
            using var scope = _host.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<PuglingDbContext>().SchoolAccounts.Where(a => a.ChildId == childId)
                .ExecuteUpdate(a => a.SetProperty(x => x.UpdatedAt, DateTime.UtcNow.AddMinutes(1)));
            throw new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "rejected");
        };
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.Conflict, "school_login_failed");

        var account = await JsonAsync(await father.GetAsync(Account(childId)));
        Assert.Equal(JsonValueKind.Null, account.GetProperty("lastFetchError").ValueKind);
        _fake.Next = (_, _, _) => [];
        await JsonAsync(await father.GetAsync(Homework(childId)));
    }

    [Fact]
    public async Task Nur_Von_Ohne_Bis_Laeuft_Einen_Monat_Ab_Von()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        var from = Today.AddDays(40);
        await JsonAsync(await father.GetAsync($"{Homework(childId)}?from={from:yyyy-MM-dd}"));
        Assert.Equal((from, from.AddDays(30)), (_fake.LastFrom, _fake.LastTo));
    }

    [Fact]
    public async Task Ein_Gespeicherter_Server_Ausserhalb_Der_Regel_Bekommt_Das_Passwort_Nicht()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        using (var scope = _host.Services.CreateScope())
        {
            // As if the allowed suffix had been tightened after this access was saved.
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().SchoolAccounts.Where(a => a.ChildId == childId)
                .ExecuteUpdateAsync(a => a.SetProperty(x => x.Server, "evil.example.com"));
        }
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.BadRequest, "validation_error");
        Assert.Equal(0, _fake.Calls);
    }

    [Fact]
    public async Task Der_Schluesselbund_Liegt_Im_Konfigurierten_Ordner()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        var keys = _host.Services.GetRequiredService<IConfiguration>()["DataProtection:KeysPath"];
        Assert.False(string.IsNullOrEmpty(keys));
        // Red when the registration falls back to a bare AddDataProtection(): the ring would then sit in the user profile.
        Assert.NotEmpty(Directory.GetFiles(keys!, "key-*.xml"));
    }

    [Fact]
    public async Task Ein_Unlesbares_Passwort_Nennt_Den_Ausweg()
    {
        var (father, childId) = await FreshChildAsync();
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access()));
        using (var scope = _host.Services.CreateScope())
        {
            // A payload of a lost key ring: Data Protection cannot unprotect it.
            await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().SchoolAccounts.Where(a => a.ChildId == childId)
                .ExecuteUpdateAsync(a => a.SetProperty(x => x.ProtectedPassword, "CfDJ8-verloren"));
        }
        _fake.Next = (_, _, _) => [];
        await AssertProblemAsync(await father.GetAsync(Homework(childId)), HttpStatusCode.Conflict, "school_secret_lost");
        Assert.Null(_fake.LastLogin);

        // The way out the message names: set the password again - the fetch works afterwards.
        await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access(password: "wieder-9999")));
        await JsonAsync(await father.GetAsync(Homework(childId)));
        Assert.Equal("wieder-9999", _fake.LastLogin!.Password);
    }

    [Theory]
    [InlineData("evil.example.com")]
    [InlineData("webuntis.com.evil.example")]
    [InlineData("https://nessa.webuntis.com")]
    [InlineData("nessa.webuntis.com/WebUntis")]
    [InlineData("evilwebuntis.com")]
    [InlineData("")]
    public async Task Server_Ausserhalb_Von_WebUntis_Wird_Abgelehnt(string server)
    {
        var (father, childId) = await FreshChildAsync();
        await AssertProblemAsync(await father.PutAsJsonAsync(Account(childId), Access(server: server)),
            HttpStatusCode.BadRequest, "validation_error");
        Assert.False((await JsonAsync(await father.GetAsync(Account(childId)))).GetProperty("configured").GetBoolean());
    }

    [Fact]
    public async Task Server_Unter_WebUntis_Wird_Angenommen_Und_Klein_Geschrieben()
    {
        var (father, childId) = await FreshChildAsync();
        var set = await JsonAsync(await father.PutAsJsonAsync(Account(childId), Access(server: " Nessa.WebUntis.com ")));
        Assert.Equal("nessa.webuntis.com", set.GetProperty("server").GetString());
    }

    [Fact]
    public async Task Schueler_Id_Muss_Positiv_Sein()
    {
        var (father, childId) = await FreshChildAsync();
        await AssertProblemAsync(await father.PutAsJsonAsync(Account(childId), Access(studentId: 0)),
            HttpStatusCode.BadRequest, "validation_error");
    }
}

/// <summary>A development host whose WebUntis connector is <see cref="FakeWebUntisConnector"/> (B-654).</summary>
public sealed class SchoolWebAppFactory : PuglingWebAppFactoryBase
{
    /// <summary>The connector every request of this host uses.</summary>
    public FakeWebUntisConnector Fake { get; } = new();

    /// <inheritdoc />
    protected override string EnvironmentName => "Development";

    /// <inheritdoc />
    protected override void ConfigureFactory(IWebHostBuilder builder)
    {
        builder.UseSetting("RateLimiting:LoginEnabled", "false");
        builder.ConfigureTestServices(s => s.AddSingleton<IWebUntisConnector>(Fake));
    }
}

/// <summary>Stands in for WebUntis: answers with <see cref="Next"/> and remembers the last call.</summary>
public sealed class FakeWebUntisConnector : IWebUntisConnector
{
    /// <summary>The answer of the next fetch; it may throw a <see cref="SchoolConnectorException"/>.</summary>
    public Func<WebUntisLogin, DateOnly, DateOnly, IReadOnlyList<WebUntisHomework>> Next { get; set; } = (_, _, _) => [];

    /// <summary>The login of the last fetch, <c>null</c> before the first.</summary>
    public WebUntisLogin? LastLogin { get; private set; }

    /// <summary>How many fetches reached the connector since the last <see cref="Reset"/>.</summary>
    public int Calls { get; private set; }

    /// <summary>The first day of the last fetch.</summary>
    public DateOnly LastFrom { get; private set; }

    /// <summary>The last day of the last fetch.</summary>
    public DateOnly LastTo { get; private set; }

    /// <summary>The answer of the next timetable fetch (B-1445); it may throw a <see cref="SchoolConnectorException"/>.</summary>
    public Func<WebUntisLogin, int, DateOnly, DateOnly, IReadOnlyList<WebUntisLesson>> NextTimetable { get; set; } = (_, _, _, _) => [];

    /// <summary>The student id of the last timetable fetch.</summary>
    public int LastStudentId { get; private set; }

    /// <summary>Forgets the last call and answers with an empty list again (tests of a class share the host).</summary>
    public FakeWebUntisConnector Reset()
    {
        (Next, LastLogin, LastFrom, LastTo, Calls) = ((_, _, _) => [], null, default, default, 0);
        (NextTimetable, LastStudentId) = ((_, _, _, _) => [], 0);
        return this;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WebUntisLesson>> FetchTimetableAsync(WebUntisLogin login, int studentId, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        (LastLogin, LastStudentId, LastFrom, LastTo) = (login, studentId, from, to);
        Calls++;
        return Task.FromResult(NextTimetable(login, studentId, from, to));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WebUntisHomework>> FetchHomeworkAsync(WebUntisLogin login, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        (LastLogin, LastFrom, LastTo) = (login, from, to);
        Calls++;
        return Task.FromResult(Next(login, from, to));
    }
}
