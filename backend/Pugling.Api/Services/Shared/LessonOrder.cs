using System.Globalization;
using System.Text.RegularExpressions;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Orders the free-text <c>TimeOfDay</c> of a timetable entry the way a school day runs: by the lesson number or the clock
/// time it starts with, not alphabetically (where "10. Stunde" would precede "3. Stunde", B-3500).
/// </summary>
public static partial class LessonOrder
{
    // "08:00" / "8.30 Uhr": a clock time.
    [GeneratedRegex(@"^\s*(\d{1,2})[:.](\d{2})(?!\d)")]
    private static partial Regex ClockTime();

    // "3. Stunde", "1./2. Stunde", "10": the leading number is the lesson.
    [GeneratedRegex(@"^\s*(\d{1,3})")]
    private static partial Regex LeadingNumber();

    /// <summary>
    /// Sort key of an entry's time text: numbered lessons first (by number), then clock times (by minute of day), then
    /// text without a leading number (alphabetical), then entries without any time.
    /// </summary>
    public static (int Kind, int Value, string Text) Key(string? timeOfDay)
    {
        if (string.IsNullOrWhiteSpace(timeOfDay)) return (3, 0, "");
        var clock = ClockTime().Match(timeOfDay);
        if (clock.Success)
            return (1, int.Parse(clock.Groups[1].Value, CultureInfo.InvariantCulture) * 60
                + int.Parse(clock.Groups[2].Value, CultureInfo.InvariantCulture), "");
        var number = LeadingNumber().Match(timeOfDay);
        return number.Success
            ? (0, int.Parse(number.Groups[1].Value, CultureInfo.InvariantCulture), "")
            : (2, 0, timeOfDay.Trim());
    }
}
