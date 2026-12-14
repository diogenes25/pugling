using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;

namespace Pugling.Api.Controllers.Creator;

/// <summary>
/// The creator's inbox of open feedback (B-1546): which of <b>their</b> exercises carry open reports, newest first. The
/// per-exercise counts already existed (<c>exercises/{id}/feedback</c>) but only for an exercise opened on purpose; a
/// creator without supervision - a teacher account - could not tell which exercise to open. Same privacy line as there: counts
/// per reason, never a child, never a text.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Creator + "/feedback/open-exercises")]
[Tags("Creator – Exercise Feedback")]
[Produces("application/json")]
[Authorize(Roles = Roles.Creator)]
public class OpenFeedbackController(PuglingDbContext db) : ControllerBase
{
    /// <summary>
    /// The exercises the caller may change (owner or write grant; an admin: all) with at least one open report, the one with the
    /// latest report first.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OpenFeedbackExercise>>> List([FromQuery] int take = 100, CancellationToken ct = default)
    {
        var fid = User.AdultId();
        var admin = User.IsAdmin();
        // Same write rule as ExercisePermissionService.CanWrite (owner or write grant; admin bypass), spelled as an
        // expression because it has to run inside the query - keep the two in step.
        var open = db.ExerciseFeedbacks.AsNoTracking()
            .Where(f => f.Status == FeedbackStatus.Open && f.Reason != null)
            .Where(f => admin || db.ExerciseGrants.Any(g => g.ExerciseId == f.ExerciseId && g.CreatorId == fid
                && (g.Permission == GrantPermission.Owner || g.Permission == GrantPermission.Write)));

        // Group, order and cut in SQL, so the inbox never loads more than the page it returns.
        var page = await open
            .GroupBy(f => f.ExerciseId)
            .Select(g => new { ExerciseId = g.Key, Count = g.Sum(f => f.Count), NewestAt = g.Max(f => f.LastReportedAt) })
            .OrderByDescending(e => e.NewestAt).ThenBy(e => e.ExerciseId)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);
        if (page.Count == 0) return Ok(Array.Empty<OpenFeedbackExercise>());

        var ids = page.Select(e => e.ExerciseId).ToList();
        var reasons = await open.Where(f => ids.Contains(f.ExerciseId))
            .GroupBy(f => new { f.ExerciseId, Reason = f.Reason!.Value })
            .Select(g => new { g.Key.ExerciseId, g.Key.Reason, Count = g.Sum(f => f.Count) })
            .ToListAsync(ct);
        var titles = await db.Exercises.AsNoTracking().Where(e => ids.Contains(e.Id))
            .Select(e => new { e.Id, e.Title, e.SeriesUnitId, SeriesId = e.SeriesUnit!.SeriesId })
            .ToDictionaryAsync(e => e.Id, ct);

        return page.Select(e => new OpenFeedbackExercise(e.ExerciseId, titles[e.ExerciseId].Title,
                titles[e.ExerciseId].SeriesId, titles[e.ExerciseId].SeriesUnitId, e.Count, e.NewestAt,
                [.. reasons.Where(r => r.ExerciseId == e.ExerciseId)
                    .Select(r => new FeedbackReasonCount(r.Reason, FeedbackReasons.ReachOf(r.Reason), r.Count))
                    .OrderByDescending(c => c.Count).ThenBy(c => c.Reason)]))
            .ToList();
    }
}
