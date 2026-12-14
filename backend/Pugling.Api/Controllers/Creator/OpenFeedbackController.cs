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
        var rows = await db.ExerciseFeedbacks.AsNoTracking()
            .Where(f => f.Status == FeedbackStatus.Open && f.Reason != null)
            .Where(f => admin || db.ExerciseGrants.Any(g => g.ExerciseId == f.ExerciseId && g.CreatorId == fid
                && (g.Permission == GrantPermission.Owner || g.Permission == GrantPermission.Write)))
            .Select(f => new
            {
                f.ExerciseId,
                f.Exercise!.Title,
                f.Exercise.SeriesUnitId,
                SeriesId = f.Exercise.SeriesUnit!.SeriesId,
                Reason = f.Reason!.Value,
                f.Count,
                f.LastReportedAt,
            })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.ExerciseId)
            .Select(g => new OpenFeedbackExercise(g.Key, g.First().Title, g.First().SeriesId, g.First().SeriesUnitId,
                g.Sum(r => r.Count), g.Max(r => r.LastReportedAt),
                [.. g.GroupBy(r => r.Reason)
                    .Select(x => new FeedbackReasonCount(x.Key, FeedbackReasons.ReachOf(x.Key), x.Sum(r => r.Count)))
                    .OrderByDescending(c => c.Count).ThenBy(c => c.Reason)]))
            .OrderByDescending(e => e.NewestAt).ThenBy(e => e.ExerciseId)
            .Take(Math.Clamp(take, 1, 200))
            .ToList();
    }
}
