using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Pugling.Api.Tests;

/// <summary>
/// B-654: what the connector sends to WebUntis and how it reads the answer. The fixture is a made-up answer in the shape
/// probed on 2026-11-18 - no real names of teachers or children go into the repository.
/// </summary>
public class WebUntisConnectorTests
{
    /// <summary>Shape of <c>api/homeworks/lessons</c>: four lists joined by id, days as <c>yyyyMMdd</c> numbers.</summary>
    private const string Fixture = """
        {
          "data": {
            "records": [
              { "homeworkId": 501, "teacherId": 31, "elementIds": [4711] },
              { "homeworkId": 502, "teacherId": 32, "elementIds": [4711, 4712] },
              { "homeworkId": 503, "teacherId": 99, "elementIds": [4712] }
            ],
            "homeworks": [
              { "id": 501, "lessonId": 7, "date": 20261116, "dueDate": 20261118, "text": "  Workbook p. 12 no. 3 ", "remark": "",
                "completed": false, "attachments": [] },
              { "id": 502, "lessonId": 8, "date": "20261117", "dueDate": 20261124, "text": "Vokabeln Unité 5", "remark": "Test!",
                "completed": true, "attachments": [] },
              { "id": 503, "lessonId": 9, "date": 20261117, "dueDate": 20261119, "text": "Rechnen S. 80", "completed": false }
            ],
            "teachers": [ { "id": 31, "name": "Lehrkraft A" }, { "id": 32, "name": "Lehrkraft B" } ],
            "lessons": [ { "id": 7, "subject": "Englisch", "lessonType": "Unterricht" }, { "id": 8, "subject": "Franz." } ],
            "unknownList": [ 1, 2 ]
          }
        }
        """;

    [Fact]
    public void Parser_Verbindet_Die_Vier_Listen()
    {
        var list = WebUntisHomeworkParser.Parse(Fixture);

        Assert.Equal([501L, 502L, 503L], list.Select(h => h.Id));
        var english = list[0];
        Assert.Equal(("Englisch", "Lehrkraft A"), (english.Subject, english.Teacher));
        Assert.Equal((new DateOnly(2026, 11, 16), new DateOnly(2026, 11, 18)), (english.AssignedOn, english.DueOn));
        Assert.Equal("Workbook p. 12 no. 3", english.Text);
        Assert.Null(english.Remark);
        Assert.False(english.Completed);
        Assert.Equal([4711L], english.ElementIds);

        var french = list[1];
        Assert.Equal(("Franz.", "Lehrkraft B", "Test!", true), (french.Subject, french.Teacher, french.Remark, french.Completed));
        Assert.Equal(new DateOnly(2026, 11, 17), french.AssignedOn); // a day as a string is read too
        Assert.Equal([4711L, 4712L], french.ElementIds);

        // A lesson or teacher the answer does not list leaves the field empty instead of failing the whole fetch.
        Assert.Equal(("", (string?)null), (list[2].Subject, list[2].Teacher));
    }

    [Fact]
    public void Parser_Liest_Die_Listen_Auch_An_Der_Wurzel_Und_Ohne_Listen_Leer()
    {
        var atRoot = WebUntisHomeworkParser.Parse("""
            { "homeworks": [ { "id": 1, "lessonId": 2, "date": 20261101, "dueDate": 20261102, "text": "x", "completed": false } ],
              "lessons": [ { "id": 2, "subject": "Mathe" } ] }
            """);
        Assert.Equal("Mathe", Assert.Single(atRoot).Subject);
        Assert.Empty(Assert.Single(atRoot).ElementIds);

        Assert.Empty(WebUntisHomeworkParser.Parse("""{ "data": {} }"""));
    }

    [Theory]
    [InlineData("<html>Wartungsarbeiten</html>")]
    [InlineData("[1,2,3]")]
    [InlineData("""{ "homeworks": [ { "lessonId": 2, "date": 20261101, "dueDate": 20261102, "text": "x" } ] }""")]
    [InlineData("""{ "homeworks": [ { "id": 1, "date": 20261101, "dueDate": 2026, "text": "x" } ] }""")]
    [InlineData("""{ "homeworks": [ { "id": 1, "date": 20261101, "dueDate": 20261102 } ] }""")]
    public void Unlesbare_Antwort_Gilt_Als_Nicht_Erreichbar(string body)
    {
        var ex = Assert.Throws<SchoolConnectorException>(() => WebUntisHomeworkParser.Parse(body));
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
    }

    private static readonly WebUntisLogin Login = new("nessa.webuntis.com", "test-gym", "eltern.test", "pw-123");

    private static (WebUntisConnector Connector, StubHandler Handler) Connector(Func<HttpRequestMessage, string, HttpResponseMessage> answer)
    {
        var handler = new StubHandler(answer);
        return (new WebUntisConnector(new HttpClient(handler), Options.Create(new WebUntisOptions()),
            NullLogger<WebUntisConnector>.Instance), handler);
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static bool IsRpc(HttpRequestMessage r, string body, string method) =>
        r.RequestUri!.AbsolutePath.EndsWith("/jsonrpc.do", StringComparison.Ordinal) && body.Contains($"\"method\":\"{method}\"");

    [Fact]
    public async Task Abruf_Meldet_An_Ruft_Mit_Der_Sitzung_Ab_Und_Meldet_Ab()
    {
        var (connector, handler) = Connector((r, b) =>
            IsRpc(r, b, "authenticate") ? Json("""{"jsonrpc":"2.0","id":"pugling","result":{"sessionId":"S3SS10N","personType":12}}""")
            : IsRpc(r, b, "logout") ? Json("""{"jsonrpc":"2.0","id":"pugling","result":null}""")
            : Json(Fixture));

        var list = await connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 12, 1), CancellationToken.None);

        Assert.Equal(3, list.Count);
        Assert.Equal(4, handler.Requests.Count);
        var (auth, fetch, subjects, logout) = (handler.Requests[0], handler.Requests[1], handler.Requests[2], handler.Requests[3]);
        Assert.Contains("\"method\":\"getSubjects\"", subjects.Body, StringComparison.Ordinal);
        Assert.Contains("JSESSIONID=S3SS10N", subjects.Cookie, StringComparison.Ordinal);
        Assert.Equal("https://nessa.webuntis.com/WebUntis/jsonrpc.do?school=test-gym", auth.Uri);
        Assert.Contains("\"user\":\"eltern.test\"", auth.Body, StringComparison.Ordinal);
        Assert.Contains("\"password\":\"pw-123\"", auth.Body, StringComparison.Ordinal);
        Assert.Equal("https://nessa.webuntis.com/WebUntis/api/homeworks/lessons?startDate=20261102&endDate=20261201", fetch.Uri);
        Assert.Contains("JSESSIONID=S3SS10N", fetch.Cookie, StringComparison.Ordinal);
        Assert.Contains("JSESSIONID=S3SS10N", logout.Cookie, StringComparison.Ordinal);
        Assert.Contains("\"method\":\"logout\"", logout.Body, StringComparison.Ordinal);
    }

    /// <summary>Shape of the JSON-RPC <c>getSubjects</c> answer, as seen at both schools on 2026-11-29 (names made up).</summary>
    private const string SubjectsFixture = """
        {"jsonrpc":"2.0","id":"pugling","result":[
          { "id": 1, "name": "Franz.", "longName": "Französisch", "alternateName": "", "active": true },
          { "id": 2, "name": "d8", "longName": "Deutsch", "active": true },
          { "id": 3, "name": "D8", "longName": "Darstellendes Spiel", "active": false },
          { "id": 4, "name": "d8", "longName": "deutsch" },
          { "id": 5, "name": "Ku", "longName": "  " },
          { "id": 6, "name": 7, "longName": "Zahl" },
          null
        ]}
        """;

    private static (WebUntisConnector Connector, StubHandler Handler) WithSubjects(
        Func<HttpRequestMessage, string, HttpResponseMessage> subjects, string homework = Fixture) =>
        Connector((r, b) =>
            IsRpc(r, b, "authenticate") ? Json("""{"result":{"sessionId":"S1"}}""")
            : IsRpc(r, b, "logout") ? Json("""{"result":null}""")
            : IsRpc(r, b, "getSubjects") ? subjects(r, b)
            : Json(homework));

    /// <summary>
    /// B-1444 decision 1: the long names of the school's subject list reach the homework by its short name, case ignored, a
    /// short name listed twice with all its distinct long names. Red if the connector does not ask getSubjects or the map
    /// is keyed case-sensitively.
    /// </summary>
    [Fact]
    public async Task Abruf_Haengt_Die_Langnamen_Des_Kuerzels_An_Die_Hausaufgabe()
    {
        var (connector, _) = WithSubjects((_, _) => Json(SubjectsFixture), Fixture.Replace("\"Englisch\"", "\"D8\"", StringComparison.Ordinal));

        var list = await connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 12, 1), CancellationToken.None);

        Assert.Equal(["Deutsch", "Darstellendes Spiel"], list[0].LongNames);
        Assert.Equal(["Französisch"], list[1].LongNames);
        Assert.Empty(list[2].LongNames); // its lesson is not listed: no short name, no long name
    }

    /// <summary>
    /// B-1444 AK 4: the subject list is an extra - whatever goes wrong with it, the homework comes back with its raw names
    /// and the session is ended. Red if a failure of getSubjects is passed on (the import would stop at a passing error).
    /// </summary>
    [Theory]
    [InlineData("status")]
    [InlineData("rpc-error")]
    [InlineData("html")]
    [InlineData("result-object")]
    [InlineData("network")]
    [InlineData("timeout")]
    public async Task Ein_Gescheitertes_GetSubjects_Laesst_Den_Abruf_Laufen(string failure)
    {
        var (connector, handler) = WithSubjects((_, _) => failure switch
        {
            "status" => new HttpResponseMessage(HttpStatusCode.InternalServerError),
            "rpc-error" => Json("""{"jsonrpc":"2.0","id":"pugling","error":{"message":"no right","code":-8509}}"""),
            "html" => Json("<html>Wartungsarbeiten</html>"),
            "result-object" => Json("""{"result":{"name":"L","longName":"Latein"}}"""),
            "network" => throw new HttpRequestException("connection reset"),
            _ => throw new TaskCanceledException("timeout"),
        });

        var list = await connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 12, 1), CancellationToken.None);

        Assert.Equal(3, list.Count);
        Assert.All(list, h => Assert.Empty(h.LongNames));
        Assert.Equal("Englisch", list[0].Subject);
        Assert.Contains(handler.Requests, r => r.Body.Contains("\"method\":\"logout\"", StringComparison.Ordinal));
    }

    /// <summary>The caller going away during getSubjects stays a cancellation - red if the extra swallowed it.</summary>
    [Fact]
    public async Task Abbruch_Des_Aufrufers_Waehrend_GetSubjects_Bleibt_Ein_Abbruch()
    {
        using var cts = new CancellationTokenSource();
        var (connector, _) = WithSubjects((_, _) =>
        {
            cts.Cancel();
            throw new TaskCanceledException();
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), cts.Token));
    }

    /// <summary>Without homework the subject list has nothing to name - no extra call. Red if getSubjects is always asked.</summary>
    [Fact]
    public async Task Ohne_Hausaufgaben_Kein_GetSubjects()
    {
        var (connector, handler) = WithSubjects((_, _) => Json(SubjectsFixture), """{"data":{}}""");

        Assert.Empty(await connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.DoesNotContain(handler.Requests, r => r.Body.Contains("getSubjects", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Abgelehnter_Login_Ist_LoginFailed_Ohne_Abruf()
    {
        var (connector, handler) = Connector((_, _) =>
            Json("""{"jsonrpc":"2.0","id":"pugling","error":{"message":"bad credentials","code":-8504}}"""));

        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));

        Assert.Equal(SchoolConnectorFailure.LoginFailed, ex.Failure);
        Assert.DoesNotContain(handler.Requests, r => r.Uri.Contains("homeworks", StringComparison.Ordinal));
        Assert.DoesNotContain("pw-123", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A rejected login stops every further fetch until the access is saved anew, so only the codes that name the login
    /// may count as one. Red if any "error" member were a rejected login again: a passing error of the school would lock a
    /// correct password out.
    /// </summary>
    [Theory]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":\"pugling\",\"error\":{\"message\":\"too many requests\",\"code\":-8998}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":\"pugling\",\"error\":{\"message\":\"maintenance\"}}")]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":\"pugling\",\"error\":\"down\"}")]
    public async Task Anderer_Rpc_Fehler_Ist_Unreachable_Nicht_LoginFailed(string body)
    {
        var (connector, _) = Connector((_, _) => Json(body));

        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));

        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
    }

    /// <summary>An unknown school name is the father's to correct, like a wrong password: red if it counted as unreachable.</summary>
    [Fact]
    public async Task Unbekannte_Schule_Ist_LoginFailed()
    {
        var (connector, _) = Connector((_, _) =>
            Json("{\"jsonrpc\":\"2.0\",\"id\":\"pugling\",\"error\":{\"message\":\"invalid schoolname\",\"code\":-8500}}"));

        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));

        Assert.Equal(SchoolConnectorFailure.LoginFailed, ex.Failure);
    }

    [Fact]
    public async Task Fehlerstatus_Und_Netzfehler_Sind_Unreachable()
    {
        var (status, _) = Connector((r, b) => IsRpc(r, b, "authenticate")
            ? Json("""{"result":{"sessionId":"S"}}""")
            : r.RequestUri!.AbsolutePath.Contains("homeworks", StringComparison.Ordinal)
                ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
                : Json("{}"));
        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            status.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);

        var (down, _) = Connector((_, _) => throw new HttpRequestException("no route to host"));
        ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            down.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);

        var (noSession, _) = Connector((_, _) => Json("""{"result":{}}"""));
        ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            noSession.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
    }

    [Fact]
    public async Task Abbruch_Des_Aufrufers_Bleibt_Ein_Abbruch()
    {
        using var cts = new CancellationTokenSource();
        var (connector, _) = Connector((_, _) =>
        {
            cts.Cancel();
            throw new TaskCanceledException();
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), cts.Token));
    }

    [Fact]
    public async Task Eigene_Zeitueberschreitung_Ist_Unreachable()
    {
        // A timeout cancels the request although the caller did not: that is the school not answering, not an abort.
        var (connector, _) = Connector((_, _) => throw new TaskCanceledException("timeout"));
        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
    }

    [Fact]
    public async Task Abmeldung_Laeuft_Auch_Nach_Einem_Gescheiterten_Abruf()
    {
        var (connector, handler) = Connector((r, b) =>
            IsRpc(r, b, "authenticate") ? Json("""{"result":{"sessionId":"S1"}}""")
            : IsRpc(r, b, "logout") ? Json("""{"result":null}""")
            : new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.Contains(handler.Requests, r => r.Body.Contains("\"method\":\"logout\"", StringComparison.Ordinal)
            && r.Cookie.Contains("JSESSIONID=S1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Zwei_Abrufe_Tragen_Je_Ihre_Eigene_Sitzung()
    {
        var session = 0;
        var (connector, handler) = Connector((r, b) =>
            IsRpc(r, b, "authenticate") ? Json("{\"result\":{\"sessionId\":\"S" + ++session + "\"}}")
            : IsRpc(r, b, "logout") ? Json("""{"result":null}""")
            : Json("""{"data":{}}"""));
        await connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None);
        await connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None);

        var fetches = handler.Requests.Where(r => r.Uri.Contains("homeworks", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, fetches.Count);
        Assert.Contains("JSESSIONID=S1", fetches[0].Cookie, StringComparison.Ordinal);
        Assert.Contains("JSESSIONID=S2", fetches[1].Cookie, StringComparison.Ordinal);
        Assert.DoesNotContain("S1", fetches[1].Cookie, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"result":null}""")]
    [InlineData("""{"result":{"sessionId":123}}""")]
    [InlineData("{\"result\":{\"sessionId\":\"S1\\r\\nX-Evil: 1\"}}")]
    [InlineData("""[1,2]""")]
    public async Task Ein_Login_In_Fremder_Form_Ist_Unreachable_Statt_500(string answer)
    {
        var (connector, handler) = Connector((_, _) => Json(answer));
        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() =>
            connector.FetchHomeworkAsync(Login, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 3), CancellationToken.None));
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
        Assert.DoesNotContain(handler.Requests, r => r.Uri.Contains("homeworks", StringComparison.Ordinal));
    }

    [Fact]
    public void Parser_Ueberspringt_Fremde_Werte_In_Den_Listen()
    {
        var list = WebUntisHomeworkParser.Parse("""
            { "records": [ null, 7, { "homeworkId": 1, "teacherId": null, "elementIds": [ "4711", null, true ] } ],
              "lessons": [ 42, { "id": 2, "subject": "Mathe" } ], "teachers": [ "x" ],
              "homeworks": [ null, { "id": 1, "lessonId": 2, "date": 20261101, "dueDate": 20261102, "text": "x" } ] }
            """);
        var only = Assert.Single(list);
        Assert.Equal(("Mathe", 1L), (only.Subject, only.Id));
        Assert.Equal([4711L], only.ElementIds);
    }

    [Fact]
    public void Ein_Login_Zeigt_Sein_Passwort_Nicht_Als_Text()
    {
        Assert.DoesNotContain("pw-123", Login.ToString(), StringComparison.Ordinal);
        Assert.Contains("eltern.test", Login.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "error": { "code": -8509, "message": "no right for element" } }""", SchoolConnectorFailure.StudentIdRejected)]
    [InlineData("""{ "error": { "code": -8509.5 } }""", SchoolConnectorFailure.Unreachable)]
    [InlineData("""{ "error": { "code": -32601, "message": "x" } }""", SchoolConnectorFailure.Unreachable)]
    [InlineData("""{ "error": "-8509" }""", SchoolConnectorFailure.Unreachable)]
    public void Stundenplan_Fehler_8509_Ist_Die_Schueler_Id_Sonst_Nicht_Erreichbar(string body, SchoolConnectorFailure expected)
    {
        // B-3501: only the element error names the student id; any other RPC error stays "try later".
        var ex = Assert.Throws<SchoolConnectorException>(() => WebUntisTimetableParser.Parse(body));
        Assert.Equal(expected, ex.Failure);
    }

    /// <summary>Shape of the JSON-RPC <c>getTimetable</c> answer (B-1445), made up after the documented interface.</summary>
    private const string TimetableFixture = """
        {
          "jsonrpc": "2.0", "id": "pugling",
          "result": [
            { "id": 1, "date": 20261207, "startTime": 800, "endTime": 845, "su": [ { "id": 11, "name": "E", "longname": "Englisch" } ],
              "lstext": "  Unit 3 Grammar ", "kl": [], "te": [] },
            { "id": 2, "date": "20261207", "startTime": 855, "endTime": 940, "su": [ { "id": 12, "name": "Franz." } ] },
            { "id": 3, "date": 20261208, "startTime": 800, "endTime": 845, "su": [ { "id": 13, "name": "M", "longname": "Mathe" } ],
              "lstext": "Bruchrechnung", "code": "cancelled" },
            { "id": 4, "date": 20261208, "startTime": 1000, "endTime": 1045, "su": [], "lstext": "Wandertag" },
            null
          ]
        }
        """;

    [Fact]
    public void Stundenplan_Parser_Liest_Datum_Fach_Und_Text_Ohne_Ausfall()
    {
        var lessons = WebUntisTimetableParser.Parse(TimetableFixture);

        // Rot: a period without subject (an event) read as a lesson, or a cancelled lesson dropped from the weekly pattern.
        Assert.Equal(3, lessons.Count);
        Assert.Equal(new WebUntisLesson(new DateOnly(2026, 12, 7), "E", "Englisch", "Unit 3 Grammar"), lessons[0]);
        Assert.Equal(new WebUntisLesson(new DateOnly(2026, 12, 7), "Franz.", null, null), lessons[1]);
        // Rot: the text of a cancelled lesson kept as a topic.
        Assert.Equal(new WebUntisLesson(new DateOnly(2026, 12, 8), "M", "Mathe", null), lessons[2]);
    }

    [Theory]
    [InlineData("""{"jsonrpc":"2.0","id":"pugling","result":{"x":1}}""")]
    [InlineData("""{"jsonrpc":"2.0","id":"pugling","result":[{"su":[{"name":"E"}]}]}""")]
    [InlineData("[]")]
    public void Stundenplan_In_Fremder_Form_Ist_Unreachable(string body)
    {
        var ex = Assert.Throws<SchoolConnectorException>(() => WebUntisTimetableParser.Parse(body));
        // An RPC error after a good login must not lock the stored login out (LoginFailed would).
        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
    }

    [Fact]
    public async Task Stundenplan_Abruf_Fragt_GetTimetable_Fuer_Den_Schueler_Mit_Der_Sitzung()
    {
        var (connector, handler) = Connector((r, b) =>
            IsRpc(r, b, "authenticate") ? Json("""{"jsonrpc":"2.0","id":"pugling","result":{"sessionId":"S3SS10N","personType":12}}""")
            : IsRpc(r, b, "logout") ? Json("""{"jsonrpc":"2.0","id":"pugling","result":null}""")
            : IsRpc(r, b, "getTimetable") ? Json(TimetableFixture)
            : new HttpResponseMessage(HttpStatusCode.NotFound));

        var lessons = await connector.FetchTimetableAsync(Login, 4711, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13),
            CancellationToken.None);

        Assert.Equal(3, lessons.Count);
        Assert.Equal(3, handler.Requests.Count);
        var fetch = handler.Requests[1];
        Assert.Equal("https://nessa.webuntis.com/WebUntis/jsonrpc.do?school=test-gym", fetch.Uri);
        Assert.Contains("\"element\":{\"id\":4711,\"type\":5}", fetch.Body, StringComparison.Ordinal);
        Assert.Contains("\"startDate\":20261207", fetch.Body, StringComparison.Ordinal);
        Assert.Contains("\"endDate\":20261213", fetch.Body, StringComparison.Ordinal);
        Assert.Contains("JSESSIONID=S3SS10N", fetch.Cookie, StringComparison.Ordinal);
        Assert.Contains("\"method\":\"logout\"", handler.Requests[2].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stundenplan_Abruf_Meldet_Auch_Nach_Fehler_Ab()
    {
        var (connector, handler) = Connector((r, b) =>
            IsRpc(r, b, "authenticate") ? Json("""{"jsonrpc":"2.0","id":"pugling","result":{"sessionId":"S3SS10N"}}""")
            : IsRpc(r, b, "logout") ? Json("""{"jsonrpc":"2.0","id":"pugling","result":null}""")
            : new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var ex = await Assert.ThrowsAsync<SchoolConnectorException>(() => connector.FetchTimetableAsync(Login, 4711,
            new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), CancellationToken.None));

        Assert.Equal(SchoolConnectorFailure.Unreachable, ex.Failure);
        Assert.Contains("\"method\":\"logout\"", handler.Requests[^1].Body, StringComparison.Ordinal);
    }

    /// <summary>One recorded request: its URI, body and Cookie header, read before the message is disposed.</summary>
    private sealed record Recorded(string Uri, string Body, string Cookie);

    /// <summary>Answers each request with the stub's function and records it.</summary>
    private sealed class StubHandler(Func<HttpRequestMessage, string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<Recorded> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            Requests.Add(new Recorded(request.RequestUri!.ToString(), body,
                request.Headers.TryGetValues("Cookie", out var c) ? string.Join("; ", c) : ""));
            return answer(request, body);
        }
    }
}
