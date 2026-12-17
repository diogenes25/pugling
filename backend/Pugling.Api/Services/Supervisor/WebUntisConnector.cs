using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Pugling.Api.Services.Supervisor;

/// <summary>Settings of the WebUntis connector (B-654), section <c>WebUntis</c>.</summary>
public sealed class WebUntisOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "WebUntis";

    /// <summary>
    /// The only hosts the server talks to: the stored server must be this domain or a sub-domain of it. The server
    /// sends the child's password there, so a typo or a hostile value must not reach an arbitrary host.
    /// </summary>
    public string AllowedHostSuffix { get; set; } = "webuntis.com";

    /// <summary>How long one call to WebUntis may take before the fetch counts as unreachable.</summary>
    public int TimeoutSeconds { get; set; } = 20;

    /// <summary>
    /// Whether the daily import timer runs (B-1260); the test hosts switch it off like <c>Planner:BackgroundEnabled</c>, so
    /// no tick fetches behind a test's back.
    /// </summary>
    public bool DailyImportEnabled { get; set; } = true;

    /// <summary>
    /// From what time of a school day (German time, Monday to Friday) the timer takes the day's homework over - after school,
    /// when the teachers have entered it.
    /// </summary>
    public TimeOnly DailyImportAt { get; set; } = new(14, 0);
}

/// <summary>The login the connector uses - decrypted only for the duration of one fetch.</summary>
public sealed record WebUntisLogin(string Server, string School, string UserName, string Password)
{
    /// <summary>Without the password: the generated record text would print it into any log or test message that shows a login.</summary>
    public override string ToString() => $"WebUntisLogin {{ Server = {Server}, School = {School}, UserName = {UserName} }}";
}

/// <summary>One homework as WebUntis lists it, before it is narrowed to a child.</summary>
/// <param name="Id">The WebUntis id of the homework.</param>
/// <param name="Subject">The subject as WebUntis names it, empty when its lesson is not listed.</param>
/// <param name="Teacher">The teacher's name, if listed.</param>
/// <param name="AssignedOn">The day it was set.</param>
/// <param name="DueOn">The due day.</param>
/// <param name="Text">What is to be done.</param>
/// <param name="Remark">The teacher's remark, if any.</param>
/// <param name="Completed">Whether it is ticked off in WebUntis.</param>
/// <param name="ElementIds">The students the homework is recorded for; a parents' login sees those of all its children.</param>
public sealed record WebUntisHomework(long Id, string Subject, string? Teacher, DateOnly AssignedOn, DateOnly DueOn, string Text,
    string? Remark, bool Completed, IReadOnlyList<long> ElementIds)
{
    /// <summary>
    /// The long names the school's subject list (<c>getSubjects</c>) gives <see cref="Subject"/> as short name (B-1444) - one
    /// for "L" ("Latein"), several where a school reuses a short name, none when the list was not to be had.
    /// </summary>
    public IReadOnlyList<string> LongNames { get; init; } = [];
}

/// <summary>One lesson of the timetable as WebUntis lists it (B-1445).</summary>
/// <param name="Day">The school day of the lesson.</param>
/// <param name="Subject">The subject's short name, e.g. <c>Franz.</c>.</param>
/// <param name="SubjectLong">The subject's long name, e.g. <c>Französisch</c>, if listed.</param>
/// <param name="Text">The lesson text WebUntis keeps for the lesson (<c>lstext</c>), if any - the only topic it offers.</param>
public sealed record WebUntisLesson(DateOnly Day, string Subject, string? SubjectLong, string? Text);

/// <summary>Why a fetch from WebUntis failed - each maps to its own API error code.</summary>
public enum SchoolConnectorFailure
{
    /// <summary>The school rejected the credentials.</summary>
    LoginFailed,
    /// <summary>No answer, a timeout, or an answer the connector cannot read.</summary>
    Unreachable,
    /// <summary>The login worked but the school does not know the student id of the access (RPC error -8509, B-3501).</summary>
    StudentIdRejected,
}

/// <summary>A failed fetch from WebUntis; never carries the password.</summary>
public sealed class SchoolConnectorException(SchoolConnectorFailure failure, string message, Exception? inner = null)
    : Exception(message, inner)
{
    /// <summary>Why the fetch failed.</summary>
    public SchoolConnectorFailure Failure { get; } = failure;
}

/// <summary>
/// The seam to the school's WebUntis (B-654): log in, read the homework of a period, log out. Behind an interface because
/// the interface of WebUntis is unofficial and may change, and because tests replace it with a recorded answer.
/// </summary>
public interface IWebUntisConnector
{
    /// <summary>All homework the login sees between <paramref name="from"/> and <paramref name="to"/> (both inclusive).</summary>
    /// <exception cref="SchoolConnectorException">Login rejected, school unreachable or an unreadable answer.</exception>
    Task<IReadOnlyList<WebUntisHomework>> FetchHomeworkAsync(WebUntisLogin login, DateOnly from, DateOnly to, CancellationToken ct);

    /// <summary>
    /// The lessons of the student <paramref name="studentId"/> between <paramref name="from"/> and <paramref name="to"/> (both
    /// inclusive), cancelled ones left out (B-1445).
    /// </summary>
    /// <exception cref="SchoolConnectorException">Login rejected, school unreachable or an unreadable answer.</exception>
    Task<IReadOnlyList<WebUntisLesson>> FetchTimetableAsync(WebUntisLogin login, int studentId, DateOnly from, DateOnly to,
        CancellationToken ct);
}

/// <summary>
/// WebUntis over its JSON-RPC login and the homework endpoint of its web app, as probed against the school on 2026-11-18:
/// <c>authenticate</c> yields a session, <c>api/homeworks/lessons</c> lists the homework with that session's cookie,
/// <c>getSubjects</c> adds the long names of its subjects (B-1444), and <c>logout</c> ends it. Cookies are carried by hand
/// per fetch - a shared cookie container would mix two children's sessions.
/// </summary>
public sealed partial class WebUntisConnector(HttpClient http, IOptions<WebUntisOptions> options, ILogger<WebUntisConnector> logger)
    : IWebUntisConnector
{
    private const string Client = "pugling";

    /// <summary>The JSON-RPC error codes of WebUntis for a wrong user name or password and for an unknown school name.</summary>
    private const int BadCredentialsCode = -8504, InvalidSchoolCode = -8500;

    /// <summary>The element type WebUntis gives a student in <c>getTimetable</c>.</summary>
    private const int StudentElementType = 5;

    /// <inheritdoc />
    public Task<IReadOnlyList<WebUntisHomework>> FetchHomeworkAsync(WebUntisLogin login, DateOnly from, DateOnly to,
        CancellationToken ct) =>
        WithSessionAsync(login, "homework", async (baseUri, rpc, cookies, token) =>
        {
            var url = new Uri(baseUri,
                $"api/homeworks/lessons?startDate={from.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}" +
                $"&endDate={to.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}");
            IReadOnlyList<WebUntisHomework> homework;
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Add("Cookie", cookies);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                using var response = await http.SendAsync(request, token);
                if (!response.IsSuccessStatusCode)
                    throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable,
                        $"WebUntis answered the homework request with {(int)response.StatusCode}.");
                homework = WebUntisHomeworkParser.Parse(await response.Content.ReadAsStringAsync(token));
            }
            if (homework.Count == 0) return homework;

            var longNames = await FetchSubjectLongNamesAsync(rpc, cookies, token, ct);
            return [.. homework.Select(h => h with { LongNames = longNames.GetValueOrDefault(h.Subject.Trim()) ?? [] })];
        }, ct);

    /// <summary>
    /// The school's subject list (<c>getSubjects</c>) as short name to long names (B-1444). Asked after the homework, so the
    /// homework is in hand whatever this call does: an error status, an RPC error, an unknown form or our own timeout yield an
    /// empty map and the fetch goes on with the raw names - the import must never fail on this extra. Only the caller cancelling
    /// stays a cancellation.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> FetchSubjectLongNamesAsync(Uri rpc, string cookies,
        CancellationToken token, CancellationToken callerToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, rpc)
            {
                Content = new StringContent($$"""{"id":"{{Client}}","method":"getSubjects","params":{},"jsonrpc":"2.0"}""",
                    Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("Cookie", cookies);
            using var response = await http.SendAsync(request, token);
            if (response.IsSuccessStatusCode)
                return WebUntisHomeworkParser.ParseSubjects(await response.Content.ReadAsStringAsync(token));
            logger.LogInformation("WebUntis answered getSubjects with {Status}; subjects stay as listed.", (int)response.StatusCode);
        }
        catch (Exception ex) when (IsTransport(ex, callerToken))
        {
            logger.LogInformation("WebUntis getSubjects failed: {Message}; subjects stay as listed.", ex.Message);
        }
        return new Dictionary<string, IReadOnlyList<string>>();
    }

    /// <inheritdoc />
    /// <remarks>
    /// Over the documented JSON-RPC method <c>getTimetable</c> with the student as element (type 5) - the same path and session
    /// as <c>authenticate</c>. Not yet probed against the school; the parents' login is known to see the timetable (B-651).
    /// </remarks>
    public Task<IReadOnlyList<WebUntisLesson>> FetchTimetableAsync(WebUntisLogin login, int studentId, DateOnly from, DateOnly to,
        CancellationToken ct) =>
        WithSessionAsync(login, "timetable", async (_, rpc, cookies, token) =>
        {
            var payload = new JsonObject
            {
                ["id"] = Client,
                ["method"] = "getTimetable",
                ["jsonrpc"] = "2.0",
                ["params"] = new JsonObject
                {
                    ["options"] = new JsonObject
                    {
                        ["element"] = new JsonObject { ["id"] = studentId, ["type"] = StudentElementType },
                        ["startDate"] = int.Parse(from.ToString("yyyyMMdd", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                        ["endDate"] = int.Parse(to.ToString("yyyyMMdd", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                        ["showLsText"] = true,
                        ["subjectFields"] = new JsonArray("name", "longname"),
                    },
                },
            };
            using var request = new HttpRequestMessage(HttpMethod.Post, rpc)
            {
                Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("Cookie", cookies);
            using var response = await http.SendAsync(request, token);
            if (!response.IsSuccessStatusCode)
                throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable,
                    $"WebUntis answered the timetable request with {(int)response.StatusCode}.");
            return WebUntisTimetableParser.Parse(await response.Content.ReadAsStringAsync(token));
        }, ct);

    /// <summary>
    /// Logs in, runs <paramref name="fetch"/> with the session's cookies and logs out again - whatever the fetch did. A transport
    /// failure or our own timeout becomes <see cref="SchoolConnectorFailure.Unreachable"/>.
    /// </summary>
    private async Task<T> WithSessionAsync<T>(WebUntisLogin login, string what,
        Func<Uri, Uri, string, CancellationToken, Task<T>> fetch, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, options.Value.TimeoutSeconds)));
        var baseUri = new Uri($"https://{login.Server}/WebUntis/");
        var rpc = new Uri(baseUri, $"jsonrpc.do?school={Uri.EscapeDataString(login.School)}");

        string cookies;
        try
        {
            cookies = await AuthenticateAsync(rpc, login, timeout.Token);
        }
        catch (Exception ex) when (IsTransport(ex, ct))
        {
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "WebUntis did not answer the login.", ex);
        }

        try
        {
            return await fetch(baseUri, rpc, cookies, timeout.Token);
        }
        catch (Exception ex) when (IsTransport(ex, ct))
        {
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, $"WebUntis did not answer the {what} request.", ex);
        }
        finally
        {
            // A compensating step: the session is ended even if the caller has gone, so it does not linger at the school.
            await LogoutAsync(rpc, cookies);
        }
    }

    private async Task<string> AuthenticateAsync(Uri rpc, WebUntisLogin login, CancellationToken ct)
    {
        var payload = new JsonObject
        {
            ["id"] = Client,
            ["method"] = "authenticate",
            ["jsonrpc"] = "2.0",
            ["params"] = new JsonObject { ["user"] = login.UserName, ["password"] = login.Password, ["client"] = Client },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, rpc)
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, $"WebUntis answered the login with {(int)response.StatusCode}.");

        var body = await response.Content.ReadAsStringAsync(ct);
        string? sessionId;
        try
        {
            using var doc = JsonDocument.Parse(body);
            // JSON-RPC reports wrong credentials as an "error" member, not as an HTTP status. Only the codes that name the
            // login itself count as a rejected login: that verdict stops every further fetch until the access is saved anew,
            // and a passing error of the school (maintenance, too many requests) must not lock a correct password out.
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("error", out var rpcError))
            {
                var code = rpcError.ValueKind == JsonValueKind.Object && rpcError.TryGetProperty("code", out var c)
                    && c.ValueKind == JsonValueKind.Number && c.TryGetInt32(out var n) ? n : (int?)null;
                throw code is BadCredentialsCode or InvalidSchoolCode
                    ? new SchoolConnectorException(SchoolConnectorFailure.LoginFailed, "WebUntis rejected the login.")
                    : new SchoolConnectorException(SchoolConnectorFailure.Unreachable, $"WebUntis answered the login with error {code?.ToString(CultureInfo.InvariantCulture) ?? "without a code"}.");
            }
            // The interface is unofficial: any other shape than an object with a string session counts as unreadable, never as a 500.
            sessionId = doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
                && result.TryGetProperty("sessionId", out var sid) && sid.ValueKind == JsonValueKind.String
                    ? sid.GetString()
                    : null;
        }
        catch (JsonException ex)
        {
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "WebUntis answered the login in an unknown form.", ex);
        }
        // The session goes into a Cookie header: a value with other characters would make the header itself throw.
        if (string.IsNullOrEmpty(sessionId) || !SessionIdPattern().IsMatch(sessionId))
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "WebUntis answered the login without a usable session.");

        // The web app also wants the school as a cookie ("_" + base64 of its name), as the browser sends it.
        var schoolCookie = "_" + Convert.ToBase64String(Encoding.UTF8.GetBytes(login.School));
        return $"JSESSIONID={sessionId}; schoolname=\"{schoolCookie}\"";
    }

    private async Task LogoutAsync(Uri rpc, string cookies)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var request = new HttpRequestMessage(HttpMethod.Post, rpc)
            {
                Content = new StringContent($$"""{"id":"{{Client}}","method":"logout","params":{},"jsonrpc":"2.0"}""",
                    Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("Cookie", cookies);
            using var _ = await http.SendAsync(request, cts.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            // The session times out at the school by itself; a failed logout must not turn a good fetch into an error.
            logger.LogInformation("WebUntis logout failed: {Message}", ex.Message);
        }
    }

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex SessionIdPattern();

    /// <summary>A network failure or our own timeout - but not the caller cancelling, which must stay a cancellation.</summary>
    private static bool IsTransport(Exception ex, CancellationToken callerToken) =>
        ex is HttpRequestException || (ex is OperationCanceledException && !callerToken.IsCancellationRequested);
}
