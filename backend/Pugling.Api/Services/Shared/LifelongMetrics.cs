namespace Pugling.Api.Services.Shared;

/// <summary>
/// Lifelong metric values of a child (B-221): <see cref="Current"/> as missions and awards read them, plus the longest
/// streak the child ever had when <see cref="ProgressMetric.StreakDays"/> was asked for.
/// </summary>
public sealed record LifelongMetrics(IReadOnlyDictionary<ProgressMetric, int> Current, int? LongestStreak)
{
    /// <summary>
    /// The highest value the metric ever reached - what a ladder rung asks. Every metric but the streak only grows, so
    /// its current value is its peak; the streak falls when a day is missed, and a rung it once reached stays reached.
    /// </summary>
    public int Peak(ProgressMetric metric) =>
        metric == ProgressMetric.StreakDays && LongestStreak is { } longest ? Math.Max(longest, Current[metric]) : Current[metric];
}
