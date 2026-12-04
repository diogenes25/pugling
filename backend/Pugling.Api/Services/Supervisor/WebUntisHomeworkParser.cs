using System.Globalization;
using System.Text.Json;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// Reads the answer of WebUntis' <c>api/homeworks/lessons</c> (B-654). It holds four lists joined by id: <c>homeworks</c>
/// (text, days, completed), <c>lessons</c> (the subject), <c>records</c> (teacher and the students it is recorded for) and
/// <c>teachers</c>. The interface is unofficial: unknown members are ignored, a missing list is empty, and only a homework
/// without id, days or text - or no JSON object at all - counts as an unreadable answer.
/// </summary>
public static class WebUntisHomeworkParser
{
    /// <summary>Parses the body; the lists may sit at the root or under <c>data</c>.</summary>
    /// <exception cref="SchoolConnectorException">The body is not the expected form (reported as unreachable).</exception>
    public static IReadOnlyList<WebUntisHomework> Parse(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw Unreadable("the answer is no object");
            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object) root = data;

            var subjects = List(root, "lessons")
                .Where(l => Long(l, "id") is not null)
                .GroupBy(l => Long(l, "id")!.Value)
                .ToDictionary(g => g.Key, g => Str(g.First(), "subject") ?? "");
            var teachers = List(root, "teachers")
                .Where(t => Long(t, "id") is not null)
                .GroupBy(t => Long(t, "id")!.Value)
                .ToDictionary(g => g.Key, g => Str(g.First(), "name"));
            var records = List(root, "records")
                .Where(r => Long(r, "homeworkId") is not null)
                .GroupBy(r => Long(r, "homeworkId")!.Value)
                .ToDictionary(g => g.Key, g => g.ToList());

            var result = new List<WebUntisHomework>();
            foreach (var h in List(root, "homeworks"))
            {
                var id = Long(h, "id") ?? throw Unreadable("a homework without id");
                var assigned = Day(h, "date") ?? throw Unreadable($"homework {id} without a date");
                var due = Day(h, "dueDate") ?? throw Unreadable($"homework {id} without a due date");
                var text = Str(h, "text") ?? throw Unreadable($"homework {id} without a text");
                var subject = Long(h, "lessonId") is { } lessonId && subjects.TryGetValue(lessonId, out var name) ? name : "";

                var own = records.TryGetValue(id, out var r) ? r : [];
                var teacher = own.Select(x => Long(x, "teacherId")).OfType<long>()
                    .Select(t => teachers.GetValueOrDefault(t)).FirstOrDefault(n => !string.IsNullOrEmpty(n));
                var elementIds = own.SelectMany(x => Values(x, "elementIds")).Select(AsLong).OfType<long>().Distinct().ToList();

                result.Add(new WebUntisHomework(id, subject, teacher, assigned, due, text.Trim(), NullIfBlank(Str(h, "remark")),
                    h.TryGetProperty("completed", out var c) && c.ValueKind == JsonValueKind.True, elementIds));
            }
            return result;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            // A value of an unexpected kind where a member is read: the answer's form changed - unreachable, never a 500.
            throw new SchoolConnectorException(SchoolConnectorFailure.Unreachable, "WebUntis answered in an unknown form.", ex);
        }
    }

    /// <summary>
    /// Reads the answer of the JSON-RPC <c>getSubjects</c> (B-1444): a <c>result</c> list of subjects with short name
    /// (<c>name</c>) and long name (<c>longName</c>). Keyed by the short name, case ignored; a short name a school lists more
    /// than once keeps every distinct long name. Never throws: an answer of another form is an empty map, because the
    /// subject list only refines the homework and must not fail its fetch.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> ParseSubjects(string body)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var subject in List(doc.RootElement, "result"))
                {
                    if (NullIfBlank(Str(subject, "name")) is not { } name || NullIfBlank(Str(subject, "longName")) is not { } longName)
                        continue;
                    if (!map.TryGetValue(name, out var names)) map[name] = names = [];
                    if (!names.Contains(longName, StringComparer.OrdinalIgnoreCase)) names.Add(longName);
                }
        }
        catch (JsonException)
        {
            map.Clear();
        }
        return map.ToDictionary(e => e.Key, e => (IReadOnlyList<string>)e.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static SchoolConnectorException Unreadable(string what) =>
        new(SchoolConnectorFailure.Unreachable, $"WebUntis answered in an unknown form: {what}.");

    /// <summary>The objects of a list; anything else in it (<c>null</c>, a number) is skipped, as an unknown member would be.</summary>
    private static IEnumerable<JsonElement> List(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object)
            : [];

    /// <summary>The raw values of a list (the student ids), whatever their kind; <see cref="AsLong"/> keeps the numbers.</summary>
    private static IEnumerable<JsonElement> Values(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : [];

    private static long? Long(JsonElement e, string name) => e.TryGetProperty(name, out var v) ? AsLong(v) : null;

    private static long? AsLong(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.Number when v.TryGetInt64(out var n) => n,
        JsonValueKind.String when long.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) => n,
        _ => null,
    };

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>WebUntis writes days as the number <c>yyyyMMdd</c> (e.g. <c>20261118</c>).</summary>
    private static DateOnly? Day(JsonElement e, string name) =>
        Long(e, name) is { } n && DateOnly.TryParseExact(n.ToString(CultureInfo.InvariantCulture), "yyyyMMdd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
}
