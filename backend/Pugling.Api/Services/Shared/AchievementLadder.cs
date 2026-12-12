namespace Pugling.Api.Services.Shared;

/// <summary>
/// The system-wide award ladder (B-221): the same rungs for every metric and every child. It lives in code on
/// purpose - a seeded table would only reach empty databases and could be deleted by a supervisor, while the user
/// decided that the ladder applies to every child, new and existing. The supervisor's own awards stay beside it.
/// </summary>
public static class AchievementLadder
{
    /// <summary>The rungs of every metric, ascending (decided 2026-11-05).</summary>
    public static readonly IReadOnlyList<int> Thresholds = [5, 10, 25, 50, 100];

    /// <summary>Every metric carries a ladder ("per metric", G-6) - the tower-game metrics included.</summary>
    public static readonly IReadOnlyList<ProgressMetric> Metrics = Enum.GetValues<ProgressMetric>();

    /// <summary>
    /// The two metrics that rest on the complete days of every plan (a scan over each day since a plan's start). They
    /// change only when a day completes, so their rungs are booked when the day's reward chest is earned, not at every
    /// answer (<c>GamificationService.AwardDayLadderAsync</c>).
    /// </summary>
    public static readonly IReadOnlyList<ProgressMetric> DayMetrics = [ProgressMetric.DaysComplete, ProgressMetric.StreakDays];

    /// <summary>The metrics a single count query answers - cheap enough to book at every write seam.</summary>
    public static readonly IReadOnlyList<ProgressMetric> CountMetrics = Metrics.Except(DayMetrics).ToList();
}
