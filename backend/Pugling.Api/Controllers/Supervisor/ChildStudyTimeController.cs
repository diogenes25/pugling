using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// The minimum practice time of one child, for its supervisor (B-5212): read today's standing and set what the child owes
/// a day and what a day under it costs. The penalty itself is booked lazily at the child's next login and only while the
/// child's planner is enforced.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/children/{childId:int}/study-time")]
[Tags("Supervisor – Planner")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildStudyTimeController(PuglingDbContext db, StudyTimeService studyTime, LearningDay learningDay) : ControllerBase
{
    /// <summary>Largest minimum a supervisor may set: ten hours is more than a day of school leaves.</summary>
    private const int MaxMinutes = 600;

    /// <summary>Largest penalty a supervisor may set per day.</summary>
    private const int MaxPenaltyCoins = 1000;

    /// <summary>Today's standing against the minimum; 404 for a child you do not supervise.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudyTimeResponse>> Get(int childId, CancellationToken ct) =>
        await ReadAsync(childId, ct);

    /// <summary>
    /// Replaces the child's minimum time and its penalty; <c>null</c> falls back to the server default, 0 minutes switches
    /// the minimum off. Answers with today's standing under the new values.
    /// </summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudyTimeResponse>> Set(int childId, SetStudyTimeDto dto, CancellationToken ct)
    {
        if (dto.DailyMinutes is < 0 or > MaxMinutes)
            return this.ProblemWithCode(ApiErrors.ValidationError, $"DailyMinutes must be between 0 and {MaxMinutes}.");
        if (dto.PenaltyCoins is < 0 or > MaxPenaltyCoins)
            return this.ProblemWithCode(ApiErrors.ValidationError, $"PenaltyCoins must be between 0 and {MaxPenaltyCoins}.");

        var child = await db.Children.FirstAsync(c => c.Id == childId, ct);
        child.DailyStudyMinutes = dto.DailyMinutes;
        child.StudyTimePenaltyCoins = dto.PenaltyCoins;
        await db.SaveChangesAsync(ct);
        return await ReadAsync(childId, ct);
    }

    private async Task<StudyTimeResponse> ReadAsync(int childId, CancellationToken ct)
    {
        var day = learningDay.Today;
        var status = await studyTime.StatusAsync(childId, day, ct);
        var (minutes, penalty) = await studyTime.AmountsAsync(childId, ct);
        return new StudyTimeResponse(day, minutes, penalty, status.DoneSeconds, status.RemainingSeconds, status.Met);
    }
}
