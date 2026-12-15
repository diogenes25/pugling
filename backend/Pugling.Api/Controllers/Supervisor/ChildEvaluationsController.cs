using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The supervisor's evaluation of a child (B-733): what was learnt per day and subject, the profile over 7 and 28 days and
/// the problem words with the kind of error. Supervisor-only - a creator-only account gets 403, a foreign supervisor 404, and
/// no student route returns these types (the child neither sees its own error statistics nor a brother's).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/evaluations")]
[Tags("Supervisor – Evaluations")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildEvaluationsController(DailyEvaluationService evaluations, DailySummaryService summaries, LearningDay learningDay,
    TargetStatusService targets)
    : ControllerBase
{
    /// <summary>
    /// The days of the child per subject, newest first, from <paramref name="from"/> to <paramref name="to"/> (default: the
    /// last 28 days up to today). Closed days come from the stored evaluation and never change; today's rows are computed live
    /// (<c>live: true</c>). A day without a row is a gap - no practice and no duty owed (Sunday, pause), not a zero day.
    /// Closed days further back than 28 days are not evaluated and stay gaps. A closed day's rows carry its summary
    /// (<c>summary</c>, B-739) when one was written.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<DailyEvaluationResponse>>> List(int childId, [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null, [FromQuery] int? subjectId = null, [FromQuery] int skip = 0,
        [FromQuery] int take = PagingExtensions.DefaultTake, CancellationToken ct = default)
    {
        var (start, end, problem) = Range(from, to);
        if (problem is not null) return problem;
        var rows = await summaries.AttachAsync(childId, await evaluations.ListAsync(childId, start, end, subjectId, ct), ct);
        return rows.ToPagedList(Response, skip, take);
    }

    /// <summary>
    /// The child's profile per subject over the last 7 and 28 closed days: mastery, tempo (consolidated words per learning
    /// day), the most frequent error kinds and resilience (share of duty days met). Computed from the stored days only.
    /// </summary>
    [HttpGet("profile")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EvaluationProfileResponse>> Profile(int childId, CancellationToken ct = default) =>
        await evaluations.ProfileAsync(childId, ct);

    /// <summary>
    /// The child's standing against the stuff taught so far, per vocabulary subject (B-3101): "x of y words secure" over the words
    /// the supervisor confirmed as taught (B-3100). Subjects without a confirmed assignment are left out - they have no target.
    /// </summary>
    [HttpGet("target-status")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SubjectTargetResponse>>> TargetStatus(int childId, CancellationToken ct) =>
        Ok(await targets.ForChildAsync(childId, ct));

    /// <summary>
    /// The words the child got wrong from <paramref name="from"/> to <paramref name="to"/> (default: the last 28 days), most
    /// wrong answers first, with the kinds of the wrong answers, the last wrong answer and the word's current box.
    /// </summary>
    [HttpGet("problem-words")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ProblemWordResponse>>> ProblemWords(int childId,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] int? subjectId = null,
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake, CancellationToken ct = default)
    {
        var (start, end, problem) = Range(from, to);
        if (problem is not null) return problem;
        var words = await evaluations.ProblemWordsAsync(childId, start, end, subjectId, ct);
        return words.ToPagedList(Response, skip, take);
    }

    /// <summary>
    /// Writes a few sentences about one closed day (B-739) - the AI creator does this on the supervisor's account; a second
    /// write replaces the text. Only a day with stored figures takes a summary, because it is read beside them:
    /// today, a future day, a day outside the 28-day window and a gap day are <c>409 day_not_evaluated</c>. The child never
    /// reads it.
    /// </summary>
    [HttpPut("{day}/summary")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DailySummaryResponse>> SetSummary(int childId, DateOnly day, SetDailySummaryDto dto,
        CancellationToken ct)
    {
        var text = dto.Text?.Trim() ?? "";
        if (text.Length == 0) return this.ProblemWithCode(ApiErrors.ValidationError, "'text' must not be empty.");
        if (text.Length > DailySummaryService.MaxTextLength)
            return this.ProblemWithCode(ApiErrors.ValidationError,
                $"'text' must not exceed {DailySummaryService.MaxTextLength} characters.");

        var summary = await summaries.SetAsync(childId, day, text, ct);
        return summary is null
            ? this.ProblemWithCode(ApiErrors.DayNotEvaluated,
                $"{day:O} has no stored evaluation - today, a future day, a day further back than "
                + $"{DailyEvaluationService.WindowDays} days and a day without practice or duty take no summary.")
            : new DailySummaryResponse(summary.Day, summary.Text, summary.WrittenAt);
    }

    private (DateOnly From, DateOnly To, ActionResult? Problem) Range(DateOnly? from, DateOnly? to)
    {
        var end = to ?? learningDay.Today;
        var start = from ?? end.AddDays(-(DailyEvaluationService.WindowDays - 1));
        return start > end
            ? (start, end, this.ProblemWithCode(ApiErrors.ValidationError, "'from' must not be after 'to'."))
            : (start, end, null);
    }
}
