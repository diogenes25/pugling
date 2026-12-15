using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's day across all of its active plans (B-606): every duty of the day in one list, whichever plan it comes
/// from, with the streak and the daily chest. The arcade's start page reads it; a position still leads into the path of
/// its own plan (<c>PositionStatus.PlanId</c>). The supervisor may read it for his child, like the other student views.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/children/{childId:int}/today")]
[Tags("Student – Today")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(ChildOwnershipFilter))]
public class ChildTodayController(PositionProgressService progress, DailyBoxService dailyBox, LearningDay learningDay,
    DailyPlanner planner, DailyEvaluationService evaluation, WalletService wallet) : ControllerBase
{
    /// <summary>
    /// Today's duties of all active, running plans of the child: goals met and open, whether the day's rewards are
    /// unlocked (the chest is earned once the daily goals of all plans are met, or every goal when no plan has a daily
    /// one) with their count and kind, the child's streak and today's chest.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodayResponse>> Get(int childId, CancellationToken ct)
    {
        var today = learningDay.Today;
        // B-734: the first access from 6 a.m. makes today's plan; in shadow mode the response does not carry it.
        await planner.TryEnsureTodayAsync(childId, ct);
        var day = await progress.ComputeChildDayAsync(childId, today, ct);
        await progress.ConsumeStreakShieldAsync(childId, today, ct); // before the count: a covered day keeps the streak
        var streak = await progress.ChildStreakAsync(childId, today, int.MaxValue, ct);
        var box = await dailyBox.StatusAsync(childId, today, ct);
        // B-1206: the reason stands at a task in force only; every other position keeps TaskReason = null.
        var reasons = await planner.TaskReasonsAsync(childId, today, ct);
        var (learnedSeconds, learnedCorrect) = await evaluation.LearnTimeAsync(childId, today, ct);
        // B-1032: one definition of "earned" with the father's overview (B-954), read from the ledger.
        var coinsToday = (await wallet.EarnedCoinsByDayAsync(childId, today, today, ct)).GetValueOrDefault(today);
        // B-594: the day after a penalty, a met duty gives half of it back - derived from state, idempotent through the rows' mark.
        var madeGood = await progress.MakeGoodAsync(childId, today, day.DutyDone && day.GoalsTotal > 0, ct);
        var positions = day.Positions
            .Select(p => reasons.TryGetValue(p.PositionId, out var reason) ? p with { TaskReason = reason } : p).ToList();
        return new TodayResponse(childId, today, day.DutyDone, day.GoalsTotal, day.GoalsMet, day.Outstanding,
            day.RewardsUnlocked, streak, positions, box, day.RewardGoalsTotal, day.RewardGoalsMet, day.RewardCadence,
            day.RewardGoalsNeeded, day.DailyGoalsTotal, day.DailyGoalsMet, day.WeeklyGoalsTotal, day.WeeklyGoalsMet, learnedSeconds, learnedCorrect, coinsToday, madeGood);
    }
}
