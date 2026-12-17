using System.Globalization;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// Reads the lessons out of an iCalendar file (B-1446): every <c>VEVENT</c> gives its <c>SUMMARY</c> (the subject) and the
/// weekday and clock time of its <c>DTSTART</c>. A recurrence rule is not expanded - the weekly pattern is read from the
/// events the file lists, as WebUntis exports them; only a weekly rule's <c>BYDAY</c> adds its weekdays. A time with a
/// <c>TZID</c> is read as the wall-clock time of the family's zone (no conversion), a <c>…Z</c> time is converted. A file that cannot be read is refused whole, naming the line, so a
/// half-read timetable never replaces a good one.
/// </summary>
public static class IcsTimetableParser
{
    /// <summary>One lesson of the file: the subject text, its weekday and the start time of the day (<c>null</c> for an all-day event).</summary>
    public record Lesson(string Subject, DayOfWeek Day, TimeOnly? Start);

    /// <summary>The lessons, or the line number (1-based, as in the file) and the reason the file is unreadable.</summary>
    public record Result(IReadOnlyList<Lesson>? Lessons, int Line = 0, string? Error = null);

    /// <summary>Parses <paramref name="ics"/>; <paramref name="toLocal"/> turns a UTC time (<c>…Z</c>) into the learning-day zone.</summary>
    public static Result Parse(string ics, Func<DateTime, DateTime> toLocal)
    {
        var lines = Unfold(ics);
        if (!lines.Any(l => l.Text.Equals("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase)))
            return new(null, 1, "The file is not an iCalendar file (no BEGIN:VCALENDAR).");
        var lessons = new List<Lesson>();
        string? summary = null;
        (DateTime Value, bool AllDay, int Line)? start = null;
        string? rule = null;
        var inEvent = false;
        var eventLine = 0;
        foreach (var (text, number) in lines)
        {
            if (text.Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                (inEvent, summary, start, rule, eventLine) = (true, null, null, null, number);
                continue;
            }
            if (text.Equals("END:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                if (!inEvent) return new(null, number, "END:VEVENT without BEGIN:VEVENT.");
                if (start is not { } s) return new(null, eventLine, "The event has no DTSTART.");
                if (!string.IsNullOrWhiteSpace(summary))
                {
                    TimeOnly? time = s.AllDay ? null : TimeOnly.FromTimeSpan(s.Value.TimeOfDay);
                    foreach (var day in WeekdaysOf(rule, s.Value.DayOfWeek))
                        lessons.Add(new(summary.Trim(), day, time));
                }
                inEvent = false;
                continue;
            }
            if (!inEvent) continue;
            var colon = text.IndexOf(':');
            if (colon < 0) continue;
            var name = text[..colon];
            var semicolon = name.IndexOf(';');
            var property = (semicolon < 0 ? name : name[..semicolon]).ToUpperInvariant();
            var value = text[(colon + 1)..];
            if (property == "SUMMARY") summary = Unescape(value);
            else if (property == "RRULE") rule = value;
            else if (property == "DTSTART")
            {
                if (!TryDate(value, toLocal, out var parsed, out var allDay))
                    return new(null, number, $"DTSTART \"{value}\" is not a date.");
                start = (parsed, allDay, number);
            }
        }
        if (inEvent) return new(null, eventLine, "The event has no END:VEVENT.");
        return lessons.Count == 0 ? new(null, 1, "The file holds no lesson (no VEVENT with a SUMMARY).") : new(lessons);
    }

    // A weekly rule with BYDAY (e.g. FREQ=WEEKLY;BYDAY=MO,WE) is a lesson on each listed weekday; anything else is the start's day.
    private static IEnumerable<DayOfWeek> WeekdaysOf(string? rule, DayOfWeek startDay)
    {
        var parts = (rule ?? "").ToUpperInvariant().Split(';').Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
            .ToDictionary(p => p[0], p => p[1]);
        if (parts.GetValueOrDefault("FREQ") != "WEEKLY" || !parts.TryGetValue("BYDAY", out var byDay)) return [startDay];
        var days = byDay.Split(',').Select(d => d.Trim() switch
        {
            "MO" => DayOfWeek.Monday,
            "TU" => DayOfWeek.Tuesday,
            "WE" => DayOfWeek.Wednesday,
            "TH" => DayOfWeek.Thursday,
            "FR" => DayOfWeek.Friday,
            "SA" => DayOfWeek.Saturday,
            "SU" => DayOfWeek.Sunday,
            _ => (DayOfWeek?)null,
        }).OfType<DayOfWeek>().Distinct().ToList();
        return days.Count == 0 ? [startDay] : days;
    }

    private static bool TryDate(string value, Func<DateTime, DateTime> toLocal, out DateTime result, out bool allDay)
    {
        value = value.Trim();
        allDay = false;
        if (DateTime.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
        {
            allDay = true;
            return true;
        }
        var utc = value.EndsWith('Z');
        var stem = utc ? value[..^1] : value;
        if (!DateTime.TryParseExact(stem, "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
            return false;
        if (utc) result = toLocal(DateTime.SpecifyKind(result, DateTimeKind.Utc));
        return true;
    }

    // RFC 5545 line unfolding: a line starting with a space or tab continues the one before. Keeps the first physical line's number.
    private static List<(string Text, int Number)> Unfold(string ics)
    {
        var result = new List<(string, int)>();
        var number = 0;
        foreach (var raw in ics.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            number++;
            if (raw.Length > 0 && (raw[0] == ' ' || raw[0] == '\t') && result.Count > 0)
                result[^1] = (result[^1].Item1 + raw[1..], result[^1].Item2);
            else if (raw.Length > 0) result.Add((raw, number));
        }
        return result;
    }

    private static string Unescape(string value) =>
        value.Replace("\\n", " ").Replace("\\N", " ").Replace("\\,", ",").Replace("\\;", ";").Replace("\\\\", "\\");
}
