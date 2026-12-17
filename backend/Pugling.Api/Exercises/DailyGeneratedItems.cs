namespace Pugling.Api.Exercises;

/// <summary>
/// An exercise type whose atoms are task <b>patterns</b> and whose concrete numbers are generated per learning day
/// (B-5101, B-5102). The Leitner atom is the pattern - "x² = e", a multiplication - so the box a child has earned stays on
/// the pattern while every day brings fresh numbers. The numbers are a pure function of the config and the day, never of a
/// clock or of random state: whatever card the child was shown, grading re-derives the very same problem, also when the
/// round runs past midnight (a practice session and a test attempt carry their own <c>Day</c>).
/// </summary>
public interface IDailyItemsExerciseType : IExerciseType
{
    /// <summary>The pattern atoms with the problems of <paramref name="day"/>; the index of an atom is its position in the list.</summary>
    IReadOnlyList<ContentItem> ItemsOn(string configJson, DateOnly day);

    /// <summary>
    /// Does this config hand out generated atoms at all? A drill always does; an equation exercise only once it names
    /// patterns - its fixed equations alone are as stable as any other type's. Paths without a learning day (bonus training,
    /// mock exam, warm-up) must not pay on a generated exercise: they would show one fixed instance for ever.
    /// </summary>
    bool IsGenerated(string configJson);
}

/// <summary>The deterministic seed of a generated problem.</summary>
public static class DailySeed
{
    /// <summary>
    /// The day a caller without a learning day (preview, evaluation, probes) reads: one fixed instance, so such callers
    /// agree with each other, and a catalog preview never shows numbers that differ from what it then grades.
    /// </summary>
    public static readonly DateOnly ReferenceDay = new(2000, 1, 1);

    /// <summary>
    /// Seed of the problem of one pattern on one day. FNV-1a over the <paramref name="rules"/> that shape the numbers (not the whole config: adding a pattern must not redraw the others), day and pattern - identical on every run and
    /// machine, unlike <c>string.GetHashCode</c>. A <paramref name="pinned"/> seed of the config wins over the day: the
    /// author asked for reproducible numbers.
    /// </summary>
    public static int Of(string rules, DateOnly day, string pattern, int? pinned = null)
    {
        var text = pinned is { } p ? $"{p}|{pattern}" : $"{rules}|{day.DayNumber}|{pattern}";
        var hash = 2166136261u;
        foreach (var c in text) hash = unchecked((hash ^ c) * 16777619u);
        return (int)(hash & 0x7fffffff);
    }
}
