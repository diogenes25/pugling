using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>One active plan of the child with its day rollup (<see cref="PositionProgressService.ComputeDayAsync(Models.StudyPlan, DateOnly, CancellationToken)"/>).</summary>
public sealed record ChildPlanDay(StudyPlan Plan, DayOverview Overview);

/// <summary>
/// The child's day across all of its active, running plans (B-606) - computed by
/// <see cref="PositionProgressService.ComputeChildDayAsync"/>, read by the daily box, the bonus lock, the supervisor's
/// dashboard and <c>student/children/{id}/today</c>. A service result, not a contract: the response is
/// <see cref="TodayResponse"/>.
/// </summary>
/// <param name="Day">The day.</param>
/// <param name="Plans">The active plans running on that day, each with its own rollup.</param>
/// <param name="DutyDone">Every goal of every plan is met, and there is at least one.</param>
/// <param name="GoalsTotal">Goals over all plans.</param>
/// <param name="GoalsMet">Goals met over all plans.</param>
/// <param name="Outstanding">Child-facing lines of every open goal.</param>
/// <param name="RewardOutstanding">Child-facing lines of the open reward goals (what still locks chest and bonus); empty once
/// the rewards are unlocked.</param>
/// <param name="RewardsUnlocked">Enough reward goals are met (<see cref="PositionProgressService.RewardsUnlockedBy"/>, B-1562):
/// the daily chest may be earned.</param>
/// <param name="Positions">The positions of all plans, plan by plan in the server's order - except that positions preparing a
/// planned class test come first (B-1563).</param>
/// <param name="RewardGoalsTotal">How many reward goals the day has (the list behind <paramref name="RewardsUnlocked"/>).</param>
/// <param name="RewardGoalsMet">Of those, the goals met.</param>
/// <param name="RewardCadence">Their kind (<see cref="PositionProgressService.RewardCadence"/>).</param>
/// <param name="RewardGoalsNeeded">How many of them must be met to unlock the rewards, from today's state (<see cref="PositionProgressService.RewardGoalsNeeded"/>).</param>
/// <param name="DailyGoalsTotal">Of <paramref name="GoalsTotal"/>, the goals due today (<see cref="PositionProgressService.IsDailyDuty"/>, B-1636).</param>
/// <param name="DailyGoalsMet">Of those, the goals met.</param>
/// <param name="WeeklyGoalsTotal">Of <paramref name="GoalsTotal"/>, the goals due this week; with the daily ones they make up the total.</param>
/// <param name="WeeklyGoalsMet">Of those, the goals met.</param>
public sealed record ChildDayRollup(
    DateOnly Day, IReadOnlyList<ChildPlanDay> Plans, bool DutyDone, int GoalsTotal, int GoalsMet,
    IReadOnlyList<string> Outstanding, IReadOnlyList<string> RewardOutstanding, bool RewardsUnlocked,
    IReadOnlyList<PositionStatus> Positions, int RewardGoalsTotal, int RewardGoalsMet, GoalCadence RewardCadence,
    int RewardGoalsNeeded, int DailyGoalsTotal, int DailyGoalsMet, int WeeklyGoalsTotal, int WeeklyGoalsMet);
