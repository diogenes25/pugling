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
    /// Does the position's period hold <see cref="PlanPosition.TowerLevelsPerTest"/> passed levels? A level passes when the
    /// server saw it won and its hit rate reaches the position's test threshold - the very bar a test must clear
    /// (<see cref="PositionProgressService.TestPassPercent"/>). Off at 0, never with <see cref="PlanPosition.RequireTypedTest"/>,
    /// and never while the position plays a build prerequisite on <paramref name="day"/>: the game always plays the target
    /// exercise, so a level there would meet a duty the child has not reached. Runs without graded assignments (from before the
    /// counters) never count.
    /// </summary>
    public static async Task<bool> MetAsync(PuglingDbContext db, PlanPosition pos, DateOnly day, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        if (pos.TowerLevelsPerTest <= 0 || pos.RequireTypedTest) return false;
        if (PositionPlayService.PlayedBuildLevel(pos, day) is { } level && level < Exercise.BuildLevelTarget) return false;
        var percent = PositionProgressService.TestPassPercent(pos);
        var passed = await db.TowerGameRuns.AsNoTracking()
            .CountAsync(r => r.PlanPositionId == pos.Id && r.Day >= from && r.Day <= to
                && r.EndedAt != null && r.Won && r.Assignments > 0 && r.Hits * 100 >= percent * r.Assignments, ct);
        return passed >= pos.TowerLevelsPerTest;
    }
}
