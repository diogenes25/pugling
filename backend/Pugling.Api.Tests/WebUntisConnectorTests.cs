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
        Assert.Equal(3, handler.Requests.Count);
        var (auth, fetch, logout) = (handler.Requests[0], handler.Requests[1], handler.Requests[2]);
        Assert.Equal("https://nessa.webuntis.com/WebUntis/jsonrpc.do?school=test-gym", auth.Uri);
        Assert.Contains("\"user\":\"eltern.test\"", auth.Body, StringComparison.Ordinal);
        Assert.Contains("\"password\":\"pw-123\"", auth.Body, StringComparison.Ordinal);
        Assert.Equal("https://nessa.webuntis.com/WebUntis/api/homeworks/lessons?startDate=20261102&endDate=20261201", fetch.Uri);
        Assert.Contains("JSESSIONID=S3SS10N", fetch.Cookie, StringComparison.Ordinal);
        Assert.Contains("JSESSIONID=S3SS10N", logout.Cookie, StringComparison.Ordinal);
        Assert.Contains("\"method\":\"logout\"", logout.Body, StringComparison.Ordinal);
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
