using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The summary of an evaluated day (B-739): a few sentences the AI creator writes on the supervisor's account and the
/// supervisor reads beside the day's figures. It only stores and attaches text; nothing the child sees, owes or is charged
/// for depends on it, and the planner never reads it.
/// </summary>
public class DailySummaryService(PuglingDbContext db, DailyEvaluationService evaluations, LearningDay learningDay,
    TimeProvider time)
{
    /// <summary>Upper bound of a summary after trimming: a few sentences, not a report.</summary>
    public const int MaxTextLength = 1000;

    /// <summary>
    /// Stores the summary of <paramref name="day"/>, replacing an earlier one. <c>null</c> when the day has no stored figures -
    /// today, a future day, a day outside the evaluated window or a gap day: the text belongs beside figures.
    /// </summary>
    public async Task<DailySummary?> SetAsync(int childId, DateOnly day, string text, CancellationToken ct)
    {
        if (day >= learningDay.Today) return null;
        // Stored rows outlive the window, but the evaluation shows only the window: a text behind it would stand nowhere (B-1430).
        if (day < learningDay.Today.AddDays(-DailyEvaluationService.WindowDays)) return null;
        // The closed days are evaluated lazily; without this a day nobody has read yet would count as a gap.
        await evaluations.EnsureClosedDaysAsync(childId, ct);
        if (!await db.DailyEvaluations.AnyAsync(d => d.ChildId == childId && d.Day == day, ct)) return null;

        try
        {
            return await UpsertAsync(childId, day, text, ct);
        }
        catch (DbUpdateException)
        {
            // Two writes for the same new day raced and this one lost on the unique index: the row exists now, and
            // "the last write wins" is the rule for a replaceable text - so write again as an update.
            db.ChangeTracker.Clear();
            return await UpsertAsync(childId, day, text, ct);
        }
    }

    private async Task<DailySummary> UpsertAsync(int childId, DateOnly day, string text, CancellationToken ct)
    {
        var summary = await db.DailySummaries.FirstOrDefaultAsync(s => s.ChildId == childId && s.Day == day, ct);
        if (summary is null)
        {
            summary = new DailySummary { ChildId = childId, Day = day };
            db.DailySummaries.Add(summary);
        }
        summary.Text = text.Trim();
        summary.WrittenAt = time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return summary;
    }

    /// <summary>
    /// The rows with the summary of their day attached; live rows (today) never carry one, because no summary is stored for
    /// a running day.
    /// </summary>
    public async Task<List<DailyEvaluationResponse>> AttachAsync(int childId, List<DailyEvaluationResponse> rows,
        CancellationToken ct)
    {
        if (rows.Count == 0) return rows;
        var from = rows.Min(r => r.Day);
        var to = rows.Max(r => r.Day);
        var summaries = await db.DailySummaries.AsNoTracking()
            .Where(s => s.ChildId == childId && s.Day >= from && s.Day <= to)
            .ToDictionaryAsync(s => s.Day, ct);
        if (summaries.Count == 0) return rows;
        // A catch-up reevaluates its day and stamps the mark anew (B-1028); a summary older than the mark speaks of the old
        // figures (B-1432). It stays readable and is flagged, the next summary run replaces it.
        var evaluatedAt = await db.EvaluatedDays.AsNoTracking()
            .Where(d => d.ChildId == childId && d.Day >= from && d.Day <= to)
            .ToDictionaryAsync(d => d.Day, d => d.CreatedAt, ct);
        return [.. rows.Select(r => r.Live || !summaries.TryGetValue(r.Day, out var summary)
            ? r
            : r with
            {
                Summary = summary.Text,
                SummaryStale = evaluatedAt.TryGetValue(r.Day, out var at) && summary.WrittenAt < at,
            })];
    }
}
