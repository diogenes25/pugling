using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The day planner's plans of a child (B-734), read by the supervisor: what the planner set for each learning day and why,
/// and the days the server never ran. Supervisor-only - a creator-only account gets 403, a foreign supervisor 404, and no
/// student route returns these types: in shadow mode the child must not see a plan that has no effect.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/daily-plans")]
[Tags("Supervisor – Daily plans")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildDailyPlansController(DailyPlanner planner, DailyTaskStrikeService strike, LearningDay learningDay) : ControllerBase
{
    /// <summary>Default length of the period: the last 14 days up to today, the shadow week and the one before.</summary>
    private const int DefaultDays = 14;

    /// <summary>
    /// The child's daily plans from <paramref name="from"/> to <paramref name="to"/> (default: the last 14 days up to today),
    /// newest first, with their tasks and reasons. Today's plan is made first if it is due (from 6 a.m., planner on, a duty
    /// day) - the supervisor's look counts as the first access like the child's. A stored plan never changes. If today's plan
    /// cannot be made, the stored plans are still listed: one failing day must not hide the history.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<DailyPlanResponse>>> List(int childId, [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null, [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var (start, end, problem) = Range(from, to);
        if (problem is not null) return problem;
        await planner.TryEnsureTodayAsync(childId, ct);
        var plans = await planner.ListAsync(childId, start, end, ct);
        var strikable = await strike.StrikableAsync(childId, [.. plans.SelectMany(p => p.Tasks).Select(t => t.Id)], ct);
        var reader = User.AdultId();
        return plans.Select(p => Map(p, strikable, reader)).ToPagedList(Response, skip, take);
    }

    /// <summary>
    /// The closed duty days from <paramref name="from"/> to <paramref name="to"/> (default: the last 14 days) on which the
    /// planner was on but no plan was made - the server did not run (B-644, decision 19). Such a day counts like a pause: no
    /// penalty, the streak stands. Newest first; today, days before the planner was switched on and days without duty (Sunday,
    /// pause) never appear.
    /// </summary>
    [HttpGet("missing")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<DateOnly>>> Missing(int childId, [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null, CancellationToken ct = default)
    {
        var (start, end, problem) = Range(from, to);
        if (problem is not null) return problem;
        return await planner.MissingDaysAsync(childId, start, end, ct);
    }

    /// <summary>
    /// The draft of the next duty day after today (B-6200), composed from what is known now and never stored: it follows the newest
    /// homework on every read, and the day's own plan is made at its first access from 6 a.m. and frozen, so a change made before
    /// the day begins is in the plan and one made after is an added task without a penalty. 204 when the planner is off or no duty
    /// day falls in the next week.
    /// </summary>
    [HttpGet("next")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<DailyPlanResponse>> Next(int childId, CancellationToken ct)
    {
        if (await planner.PreviewNextDutyDayAsync(childId, ct) is not { } draft) return NoContent();
        return Map(draft, new HashSet<int>(), User.AdultId());
    }

    private (DateOnly From, DateOnly To, ActionResult? Problem) Range(DateOnly? from, DateOnly? to)
    {
        var end = to ?? learningDay.Today;
        var start = from ?? end.AddDays(-(DefaultDays - 1));
        return start > end
            ? (start, end, this.ProblemWithCode(ApiErrors.ValidationError, "'from' must not be after 'to'."))
            : (start, end, null);
    }

    private static DailyPlanResponse Map(DailyPlan p, IReadOnlySet<int> strikable, int? reader) =>
        new(p.Day, p.CreatedAt, p.Mode, p.NewWordsBudget, p.Warnings,
            [.. p.Tasks.OrderBy(t => t.Order).Select(t => MapTask(t, t.Subject?.Name ?? "", t.AddedByAdult?.Name, strikable.Contains(t.Id), reader))],
            p.BonusPositionId is { } bonus ? new DailyPlanBonus(bonus, p.BonusExerciseTitle ?? "", p.BonusReason ?? "") : null);

    /// <summary>
    /// One task as the supervisor reads it; <paramref name="reader"/> is the reading adult, so a task they added reads "von dir"
    /// (B-1204). Shared with the add route, so a freshly added task reads like the listed one.
    /// </summary>
    internal static DailyTaskResponse MapTask(DailyTask t, string subjectName, string? addedByName, bool strikable, int? reader) =>
        new(t.PlanPositionId, t.ExerciseId, t.ExerciseTitle, t.SubjectId, subjectName, t.Order, t.DueReviews, t.NewWords, t.Stage,
            t.Reason, t.Id, t.StruckAt, strikable, t.AddedByAdultId, t.AddedByAdultId is null ? null : addedByName,
            t.AddedByAdultId is { } by && by == reader);
}
