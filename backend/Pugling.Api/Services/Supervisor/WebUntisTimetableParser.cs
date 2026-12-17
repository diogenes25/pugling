using System.Globalization;
using System.Text.Json;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// Reads the answer of the JSON-RPC method <c>getTimetable</c> (B-1445): a <c>result</c> list of periods, each with
/// <c>date</c> (<c>yyyyMMdd</c>), the subjects in <c>su</c> (<c>name</c>, <c>longname</c>), the lesson text <c>lstext</c> and a
/// <c>code</c> that is <c>cancelled</c> for a lesson that does not take place this week. A cancelled lesson is still read: it
/// belongs to the weekly pattern, only its text is dropped. The interface is unofficial, so unknown members are ignored and a
/// period without a subject (an event, a break) is skipped; only a period without a date - or no JSON object at all - counts as
/// an unreadable answer.
/// </summary>
public static class WebUntisTimetableParser
{
    /// <summary>The JSON-RPC error code of <c>getTimetable</c> for an unknown element (student id).</summary>
    private const int InvalidElementCode = -8509;

    /// <summary>Parses the body into the lessons of the timetable, cancelled ones without their text.</summary>
    /// <exception cref="SchoolConnectorException">An RPC error or a body in an unknown form (reported as unreachable).</exception>
    public static IReadOnlyList<WebUntisLesson> Parse(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw Unreadable("the answer is no object");
            // An RPC error here (no right to the element, too many requests) is not a rejected login: the login before it
            // succeeded, so the stored access must not be locked out over it.
            if (root.TryGetProperty("error", out var rpcError))
            {
                // -8509 names the element (the student id of the access) - a wrong id does not heal by waiting (B-3501).
                if (rpcError.ValueKind == JsonValueKind.Object && rpcError.TryGetProperty("code", out var code)
                    && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var n) && n == InvalidElementCode)
                    throw new SchoolConnectorException(SchoolConnectorFailure.StudentIdRejected, "WebUntis does not know the student id.");
                throw Unreadable("an error instead of the timetable");
            }
            if (!root.TryGetProperty("result", out var result) || result.ValueKind != JsonValueKind.Array)
                throw Unreadable("no result list");

            var lessons = new List<WebUntisLesson>();
            foreach (var period in result.EnumerateArray().Where(p => p.ValueKind == JsonValueKind.Object))
            {
                var date = Day(period, "date") ?? throw Unreadable("a period without a date");
                var subject = period.TryGetProperty("su", out var su) && su.ValueKind == JsonValueKind.Array
                    ? su.EnumerateArray().FirstOrDefault(e => e.ValueKind == JsonValueKind.Object)
                    : default;
                if (subject.ValueKind != JsonValueKind.Object) continue;
                var name = NullIfBlank(Str(subject, "name"));
                var longName = NullIfBlank(Str(subject, "longname"));
                if (name is null && longName is null) continue;
                // A cancelled lesson's text tells what was planned, not what will be taught: no topic from it.
                var cancelled = string.Equals(Str(period, "code"), "cancelled", StringComparison.OrdinalIgnoreCase);
                lessons.Add(new WebUntisLesson(date, name ?? longName!, longName, cancelled ? null : NullIfBlank(Str(period, "lstext"))));
            }
            return lessons;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "WebUntis answered the timetable in an unknown form.", ex);
        }
    }

    private static SchoolConnectorException Unreadable(string what) =>
        new(SchoolConnectorFailure.Unreachable, $"WebUntis answered the timetable in an unknown form: {what}.");

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>WebUntis writes days as the number <c>yyyyMMdd</c>; a string of that form is read too.</summary>
    private static DateOnly? Day(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return null;
        var text = v.ValueKind switch
        {
            JsonValueKind.Number when v.TryGetInt64(out var n) => n.ToString(CultureInfo.InvariantCulture),
            JsonValueKind.String => v.GetString(),
            _ => null,
        };
        return DateOnly.TryParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
    }
}
