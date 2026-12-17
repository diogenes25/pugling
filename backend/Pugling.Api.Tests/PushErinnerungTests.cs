using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;
using Pugling.Api.Services.Shared.Push;

namespace Pugling.Api.Tests;

/// <summary>The push sender of the test hosts: records what would go out and answers with a settable outcome.</summary>
public sealed class RecordingPushSender : IPushSender
{
    private readonly object gate = new();
    private readonly List<(string Endpoint, string Payload)> sent = [];

    /// <summary>What the push service "answers"; default accepted.</summary>
    public Func<PushSubscription, PushOutcome> Answer { get; set; } = _ => PushOutcome.Sent;

    /// <summary>Everything handed to the sender so far.</summary>
    public IReadOnlyList<(string Endpoint, string Payload)> Sent
    {
        get { lock (gate) return [.. sent]; }
    }

    /// <inheritdoc />
    public Task<PushOutcome> SendAsync(PushSubscription subscription, string payload, CancellationToken ct)
    {
        lock (gate) sent.Add((subscription.Endpoint, payload));
        return Task.FromResult(Answer(subscription));
    }
}

/// <summary>A host with the Sunday rule on and the recording sender in place of the real one (B-3204).</summary>
public sealed class PushWebAppFactory : PuglingWebAppFactoryBase
{
    /// <summary>The recorder every test of the class reads.</summary>
    public RecordingPushSender Sender { get; } = new();

    /// <inheritdoc />
    protected override string EnvironmentName => "Development";

    /// <inheritdoc />
    protected override void ConfigureFactory(IWebHostBuilder builder)
    {
        builder.UseSetting("RateLimiting:LoginEnabled", "false");
        builder.UseSetting("Scoring:TimeSlotsEnabled", "false");
        builder.UseSetting("LearningDay:SundayFree", "true");
        builder.ConfigureServices(s => s.AddSingleton<IPushSender>(Sender));
    }
}

/// <summary>
/// B-3204 / B-1841: the Web Push reminder. Every case runs on its own Monday (the sent-record is per account and day), so a
/// case never reads another's record. The clock is the UTC calendar of the suite; each case names the change that turns it red.
/// </summary>
public class PushErinnerungTests(PushWebAppFactory factory) : IClassFixture<PushWebAppFactory>
{
    private static int dayCounter;

    private static DateOnly NextMonday() => new DateOnly(2027, 3, 1).AddDays(7 * Interlocked.Increment(ref dayCounter));

    private static string Key(int bytes)
    {
        var raw = RandomNumberGenerator.GetBytes(bytes);
        if (bytes == 65) raw[0] = 0x04; // an uncompressed P-256 point starts with 0x04
        return WebEncoders.Base64UrlEncode(raw);
    }

    private static DateTimeOffset At(DateOnly day, int hour, int minute = 0) =>
        new(day.ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Utc));

    private sealed record Kid(int ChildId, int AccountId, string Name, int PositionId);

    private async Task<Kid> KidAsync(DateOnly day, bool enforced = true, int penalty = 20, bool openTask = true)
    {
        var father = await TestApi.AdultAsync(factory);
        var name = TestApi.UniqueName("Push");
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name, pin = "7" + Random.Shared.Next(100, 999) }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            cadence: GoalCadence.Daily);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var child = db.Children.Single(c => c.Id == childId);
        child.PlannerMode = enforced ? PlannerMode.Enforced : PlannerMode.Shadow;
        child.PlannerSince = day.AddDays(-7);
        child.PenaltyCoinsPerMissedTask = penalty;
        if (openTask)
            db.DailyPlans.Add(new DailyPlan
            {
                ChildId = childId,
                Day = day,
                Mode = child.PlannerMode,
                NewWordsBudget = 2,
                CreatedAt = At(day, 6).UtcDateTime,
                Tasks = [new DailyTask { PlanPositionId = positionId, ExerciseId = exerciseId, ExerciseTitle = "Aufgabe", Order = 1, Reason = "Test" }],
            });
        db.SaveChanges();
        var account = db.AccountProfiles.Where(p => p.ChildId == childId).Select(p => p.AccountId).Single();
        return new Kid(childId, account, name, positionId);
    }

    private void Subscribe(int accountId, string endpoint)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.PushSubscriptions.Add(new PushSubscription { AccountId = accountId, Endpoint = endpoint, P256dh = Key(65), Auth = Key(16) });
        db.SaveChanges();
    }

    private async Task<int> PassAsync(DateTimeOffset at)
    {
        factory.Clock.FreezeAt(at);
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PushReminderService>().RunOnceAsync(CancellationToken.None);
    }

    private static string Endpoint() => $"https://push.example.net/send/{Guid.NewGuid():N}";

    private int SentTo(string endpoint) => factory.Sender.Sent.Count(s => s.Endpoint == endpoint);

    [Fact]
    public async Task Kind_Mit_Offener_Pflicht_Bekommt_Um_18_Uhr_Genau_Eine_Zeile_Am_Tag()
    {
        var day = NextMonday();
        var kid = await KidAsync(day);
        var endpoint = Endpoint();
        Subscribe(kid.AccountId, endpoint);

        // 17:59: the hour check (red if the window opens early)
        await PassAsync(At(day, 17, 59));
        Assert.Equal(0, SentTo(endpoint));

        // 18:00: sent, naming the penalty (red if the amount is dropped from the text)
        await PassAsync(At(day, 18));
        Assert.Equal(1, SentTo(endpoint));
        Assert.Contains("20 Münzen", System.Text.Json.JsonDocument.Parse(factory.Sender.Sent.Single(s => s.Endpoint == endpoint).Payload)
            .RootElement.GetProperty("body").GetString());

        // a later tick of the same day (red if "once a day" lives in memory or is missing - the record is read from the database)
        await PassAsync(At(day, 18, 15));
        await PassAsync(At(day, 20, 45));
        Assert.Equal(1, SentTo(endpoint));
    }

    [Fact]
    public async Task Ruhezeit_Ab_21_Uhr_Sendet_Nichts_Und_Holt_Nichts_Nach()
    {
        var day = NextMonday();
        var kid = await KidAsync(day);
        var endpoint = Endpoint();
        Subscribe(kid.AccountId, endpoint);

        await PassAsync(At(day, 21));
        await PassAsync(At(day, 23, 59));
        Assert.Equal(0, SentTo(endpoint));
        // the next morning does not catch yesterday up (red if the window had no upper end)
        await PassAsync(At(day.AddDays(1), 7));
        Assert.Equal(0, SentTo(endpoint));
    }

    [Fact]
    public async Task Erledigte_Oder_Gestrichene_Aufgabe_Und_Schattenplan_Loesen_Nichts_Aus()
    {
        var day = NextMonday();
        var done = await KidAsync(day);
        var struck = await KidAsync(day);
        var shadow = await KidAsync(day, enforced: false);
        var (eDone, eStruck, eShadow) = (Endpoint(), Endpoint(), Endpoint());
        Subscribe(done.AccountId, eDone);
        Subscribe(struck.AccountId, eStruck);
        Subscribe(shadow.AccountId, eShadow);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            // The planner mode of the plan row is a snapshot; the child's own mode is Shadow for the third kid.
            db.DailyTasks.Single(t => t.DailyPlan!.ChildId == done.ChildId).DoneAt = At(day, 10).UtcDateTime;
            db.DailyTasks.Single(t => t.DailyPlan!.ChildId == struck.ChildId).StruckAt = At(day, 10).UtcDateTime;
            db.SaveChanges();
        }

        await PassAsync(At(day, 18));
        Assert.Equal(0, SentTo(eDone));
        Assert.Equal(0, SentTo(eStruck));
        Assert.Equal(0, SentTo(eShadow));
    }

    [Fact]
    public async Task Pause_Und_Sonntag_Schweigen()
    {
        var monday = NextMonday();
        var sunday = monday.AddDays(-1);
        var paused = await KidAsync(monday);
        var onSunday = await KidAsync(sunday);
        var (ePaused, eSunday) = (Endpoint(), Endpoint());
        Subscribe(paused.AccountId, ePaused);
        Subscribe(onSunday.AccountId, eSunday);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.ChildPauses.Add(new ChildPause { ChildId = paused.ChildId, From = monday, Until = monday });
            db.SaveChanges();
        }

        await PassAsync(At(monday, 18)); // red if the pause is not read
        await PassAsync(At(sunday, 18)); // red if Sunday is not free
        Assert.Equal(0, SentTo(ePaused));
        Assert.Equal(0, SentTo(eSunday));
    }

    [Fact]
    public async Task Vater_Sammelzeile_Nur_Mit_Schalter_Und_Nur_Fuer_Offene_Kinder()
    {
        var day = NextMonday();
        var open = await KidAsync(day);
        var finished = await KidAsync(day);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            db.DailyTasks.Single(t => t.DailyPlan!.ChildId == finished.ChildId).DoneAt = At(day, 10).UtcDateTime;
            db.SaveChanges();
        }
        int fatherAccount;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            fatherAccount = db.AccountProfiles.Where(p => p.AdultId == 1 && p.Role == ProfileRole.Supervisor).Select(p => p.AccountId).First();
        }
        var endpoint = Endpoint();
        Subscribe(fatherAccount, endpoint);
        var father = await TestApi.AdultAsync(factory);

        // default off (red if the digest is sent without the opt-in)
        await PassAsync(At(day, 18));
        Assert.Equal(0, SentTo(endpoint));

        Assert.Equal(HttpStatusCode.NoContent, (await father.PutAsJsonAsync("/api/v1/push/digest", new { enabled = true })).StatusCode);
        await PassAsync(At(day, 18, 15));
        var payload = factory.Sender.Sent.Single(s => s.Endpoint == endpoint).Payload;
        Assert.Contains(open.Name, payload);
        Assert.DoesNotContain(finished.Name, payload); // red if every child is listed
        await PassAsync(At(day, 19));
        Assert.Equal(1, SentTo(endpoint));
    }

    [Fact]
    public async Task Totes_Abo_Wird_Geloescht_Ein_Fehler_Bleibt_Stehen()
    {
        var day = NextMonday();
        var kid = await KidAsync(day);
        var (gone, failing) = (Endpoint(), Endpoint());
        Subscribe(kid.AccountId, gone);
        Subscribe(kid.AccountId, failing);
        factory.Sender.Answer = s => s.Endpoint == gone ? PushOutcome.Gone : s.Endpoint == failing ? PushOutcome.Failed : PushOutcome.Sent;
        try
        {
            await PassAsync(At(day, 18));
        }
        finally
        {
            factory.Sender.Answer = _ => PushOutcome.Sent;
        }
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        Assert.False(db.PushSubscriptions.Any(s => s.Endpoint == gone)); // red if 410 is kept
        Assert.True(db.PushSubscriptions.Any(s => s.Endpoint == failing)); // red if any failure deletes
        // The failed send is not retried at the next tick (the record was written first).
        var before = SentTo(failing);
        await PassAsync(At(day, 18, 15));
        Assert.Equal(before, SentTo(failing));
    }

    [Fact]
    public async Task Abo_Endpunkte_Pruefen_Upserten_Und_Gehoeren_Dem_Konto()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await TestApi.ChildAsync(factory);
        var settings = await father.GetFromJsonAsync<Pugling.Contracts.Shared.PushSettingsResponse>("/api/v1/push/settings");
        Assert.Equal(65, WebEncoders.Base64UrlDecode(settings!.PublicKey).Length);
        Assert.True(settings.DigestAvailable);
        var baseline = settings.Devices; // other cases of the class subscribed the same father account

        object Body(string endpoint, string? p = null) => new { endpoint, p256dh = p ?? Key(65), auth = Key(16) };
        // Not https, a loopback literal, a private literal and a bad key all answer 400 (red if the server may call any URL).
        foreach (var bad in new[] { "http://push.example.net/x", "https://127.0.0.1:5200/x", "https://10.0.0.5/x", "https://localhost/x" })
            Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync("/api/v1/push/subscriptions", Body(bad))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await father.PostAsJsonAsync("/api/v1/push/subscriptions", Body(Endpoint(), "AAAA"))).StatusCode);
        // Right length but not an uncompressed point (red if only the length is checked).
        Assert.Equal(HttpStatusCode.BadRequest, (await father.PostAsJsonAsync("/api/v1/push/subscriptions",
            Body(Endpoint(), WebEncoders.Base64UrlEncode(new byte[65])))).StatusCode);

        var endpoint = Endpoint();
        Assert.Equal(HttpStatusCode.NoContent, (await father.PostAsJsonAsync("/api/v1/push/subscriptions", Body(endpoint))).StatusCode);
        var newKey = Key(65);
        Assert.Equal(HttpStatusCode.NoContent, (await father.PostAsJsonAsync("/api/v1/push/subscriptions", Body(endpoint, newKey))).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var rows = scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PushSubscriptions.Where(s => s.Endpoint == endpoint).ToList();
            Assert.Single(rows); // red if a second post doubles the device
            Assert.Equal(newKey, rows[0].P256dh); // red if the keys are not refreshed
        }

        // The child cannot remove the father's device, and cannot set the digest.
        Assert.Equal(HttpStatusCode.NoContent, (await child.DeleteAsync($"/api/v1/push/subscriptions?endpoint={Uri.EscapeDataString(endpoint)}")).StatusCode);
        Assert.Equal(baseline + 1, (await father.GetFromJsonAsync<Pugling.Contracts.Shared.PushSettingsResponse>("/api/v1/push/settings"))!.Devices);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PutAsJsonAsync("/api/v1/push/digest", new { enabled = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await father.DeleteAsync($"/api/v1/push/subscriptions?endpoint={Uri.EscapeDataString(endpoint)}")).StatusCode);
        Assert.Equal(baseline, (await father.GetFromJsonAsync<Pugling.Contracts.Shared.PushSettingsResponse>("/api/v1/push/settings"))!.Devices);
    }
}

/// <summary>B-3204: the hand-built Web Push cryptography against the RFC's own vector, and the endpoint rule.</summary>
public class WebPushCryptoTests
{
    private static byte[] B(string s) => WebEncoders.Base64UrlDecode(s);

    private static ECDiffieHellman Private(string d, string publicKey)
    {
        var pub = B(publicKey);
        return ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = B(d),
            Q = new ECPoint { X = pub[1..33], Y = pub[33..65] },
        });
    }

    private const string UaPublic = "BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4";
    private const string UaPrivate = "q1dXpw3UpT5VOmu_cf_v6ih07Aems3njxI-JWgLcM94";
    private const string AuthSecret = "BTBZMqHH6r4Tts7J_aSIgg";

    [Fact]
    public void Verschluesselung_Trifft_Den_Vektor_Aus_RFC_8291_Anhang_A_Bytegenau()
    {
        using var sender = Private("yfWPiYE-n46HLnH0KqZOF1fJJU3MYrct3AELtAQ-oRw",
            "BP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8");
        var body = WebPushCrypto.Encrypt(Encoding.ASCII.GetBytes("When I grow up, I want to be a watermelon"), B(UaPublic), B(AuthSecret),
            B("DGv6ra1nlYgDCS1FRnbzlw"), sender);
        // The body of section 5 of the RFC; red if any derivation step (info strings, order of public keys, salt use) is off.
        const string expected =
            "DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A_yl95bQpu6cVPT"
            + "pK4Mqgkf1CXztLVBSt2Ks3oZwbuwXPXLWyouBWLVWGNWQexSgSxsj_Qulcy4a-fN";
        Assert.Equal(expected, WebEncoders.Base64UrlEncode(body));
    }

    [Fact]
    public void Entschluesselung_Als_Browser_Gibt_Die_Nachricht_Zurueck()
    {
        using var ua = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var auth = RandomNumberGenerator.GetBytes(16);
        var body = WebPushCrypto.Encrypt(Encoding.UTF8.GetBytes("{\"body\":\"Münzen\"}"), WebPushCrypto.UncompressedPublic(ua), auth);
        Assert.Equal("{\"body\":\"Münzen\"}", Encoding.UTF8.GetString(WebPushCrypto.Decrypt(body, ua, auth)));
        Assert.Throws<ArgumentException>(() => WebPushCrypto.Encrypt(new byte[4000], WebPushCrypto.UncompressedPublic(ua), auth));
    }

    [Fact]
    public void Vapid_Token_Traegt_Herkunft_Ablauf_Und_Eine_Pruefbare_Signatur()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var pub = WebPushCrypto.UncompressedPublic(key);
        var now = new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var header = WebPushCrypto.VapidAuthorization(new Uri("https://fcm.googleapis.com/fcm/send/abc"), key, pub, "mailto:a@b.c", now);
        var parts = header["vapid t=".Length..header.IndexOf(", k=", StringComparison.Ordinal)].Split('.');
        var claims = Encoding.UTF8.GetString(B(parts[1]));
        Assert.Contains("\"aud\":\"https://fcm.googleapis.com\"", claims);
        Assert.Contains($"\"exp\":{now.AddHours(12).ToUnixTimeSeconds()}", claims);
        Assert.True(key.VerifyData(Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), B(parts[2]), HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        Assert.EndsWith("k=" + WebEncoders.Base64UrlEncode(pub), header);
    }

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/x", true)]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/x", true)]
    [InlineData("http://fcm.googleapis.com/x", false)]
    [InlineData("https://localhost:5200/x", false)]
    [InlineData("https://127.0.0.1/x", false)]
    [InlineData("https://[::1]/x", false)]
    [InlineData("https://192.168.1.5/x", false)]
    [InlineData("https://172.20.0.1/x", false)]
    [InlineData("https://169.254.169.254/latest", false)]
    [InlineData("https://intranet/x", false)]
    [InlineData("https://user:pw@fcm.googleapis.com/x", false)]
    [InlineData("not a url", false)]
    public void Endpunkt_Regel(string endpoint, bool ok) => Assert.Equal(ok, PushEndpoint.IsAcceptable(endpoint, out _));

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("169.254.169.254", true)]
    [InlineData("100.64.0.1", true)]
    [InlineData("198.18.0.1", true)]
    [InlineData("224.0.0.1", true)]
    [InlineData("0.0.0.0", true)]
    [InlineData("::1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("fc00::1", true)]
    [InlineData("ff02::1", true)]
    [InlineData("::ffff:10.0.0.1", true)]
    [InlineData("142.250.74.110", false)]
    [InlineData("2a00:1450:4001::200e", false)]
    public void Adressen_Regel(string address, bool isPrivate) => Assert.Equal(isPrivate, PushEndpoint.IsPrivate(System.Net.IPAddress.Parse(address)));

    [Fact]
    public async Task Verbindung_Zu_Einem_Namen_Der_Auf_Eine_Private_Adresse_Zeigt_Wird_Verweigert()
    {
        // "localhost" passes no literal check but resolves to loopback: the connect step must refuse it (red without the callback,
        // where the request would reach the port).
        using var http = new HttpClient(new SocketsHttpHandler { ConnectCallback = PushEndpoint.ConnectAsync });
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync("https://localhost:9/"));
        Assert.Contains("non-public", ex.ToString());
    }

    [Fact]
    public void Vapid_Schluessel_Wird_Aus_Der_Datei_Gelesen_Nicht_Neu_Gewuerfelt()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pugling-vapid-" + Guid.NewGuid().ToString("N"));
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataProtection:KeysPath"] = dir }).Build();
            var first = new VapidKeys(config).PublicKey;
            Assert.True(File.Exists(Path.Combine(dir, VapidKeys.FileName)));
            // A second instance (a restart) must find the same key, or every subscription is orphaned.
            Assert.Equal(first, new VapidKeys(config).PublicKey);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}
