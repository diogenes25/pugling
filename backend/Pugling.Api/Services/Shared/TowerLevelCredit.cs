using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Passed tower-game levels as a stand-in for a passed test (B-852). Kept out of <see cref="PositionProgressService"/> so the
/// duty engine carries one call, not the rule: which runs count is the game's business, whether they meet the goal is the engine's.
/// </summary>
public static class TowerLevelCredit
{
    /// <summary>
    /// Does the position's period hold <see cref="PlanPosition.TowerLevelsPerTest"/> passed levels? See
    /// <see cref="ProgressAsync"/> for what counts; off (0 required) never meets a goal.
    /// </summary>
    public static async Task<bool> MetAsync(PuglingDbContext db, PlanPosition pos, DateOnly day, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        var (required, passed) = await ProgressAsync(db, pos, day, from, to, ct);
        return required > 0 && passed >= required;
    }

    /// <summary>
    /// How many passed levels the position asks for in the period and how many it holds (B-4701). A level passes when the
    /// server saw it won and its hit rate reaches the position's test threshold - the very bar a test must clear
    /// (<see cref="PositionProgressService.TestPassPercent"/>). Required is 0 (and passed 0) when the credit is off, with
    /// <see cref="PlanPosition.RequireTypedTest"/>, and while the position plays a build prerequisite on <paramref name="day"/>:
    /// the game always plays the target exercise, so a level there would meet a duty the child has not reached. Runs without
    /// graded assignments (from before the counters) never count.
    /// </summary>
    public static async Task<(int Required, int Passed)> ProgressAsync(PuglingDbContext db, PlanPosition pos, DateOnly day,
        DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (pos.TowerLevelsPerTest <= 0 || pos.RequireTypedTest) return (0, 0);
        if (PositionPlayService.PlayedBuildLevel(pos, day) is { } level && level < Exercise.BuildLevelTarget) return (0, 0);
        var percent = PositionProgressService.TestPassPercent(pos);
        var passed = await db.TowerGameRuns.AsNoTracking()
            .CountAsync(r => r.PlanPositionId == pos.Id && r.Day >= from && r.Day <= to
                && r.EndedAt != null && r.Won && r.Assignments > 0 && r.Hits * 100 >= percent * r.Assignments, ct);
        return (pos.TowerLevelsPerTest, passed);
    }

    /// <summary>
    /// <see cref="ProgressAsync"/> for the period the position's duty runs in on <paramref name="day"/> - what the game shows the
    /// child (B-4701). A free position and a "daily, until done" remediation judge no period by levels, so they show nothing.
    /// </summary>
    public static Task<(int Required, int Passed)> ProgressOnAsync(PuglingDbContext db, PlanPosition pos, DateOnly day,
        CancellationToken ct) =>
        PositionProgressService.DutyCadenceOn(pos, day) is var cadence && cadence is GoalCadence.Daily or GoalCadence.Weekly
            ? ProgressAsync(db, pos, day, cadence == GoalCadence.Weekly ? PositionProgressService.WeekMonday(day) : day,
                cadence == GoalCadence.Weekly ? PositionProgressService.WeekMonday(day).AddDays(6) : day, ct)
            : Task.FromResult((0, 0));
}
