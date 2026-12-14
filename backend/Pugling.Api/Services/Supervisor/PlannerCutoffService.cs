using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>Why a cutoff day was refused, or <see cref="None"/> when it ran.</summary>
public enum PlannerCutoffRefusal
{
    /// <summary>The cutoff ran.</summary>
    None,
    /// <summary>The confirmation does not name the child.</summary>
    ConfirmationMismatch,
    /// <summary>A planner limit is missing; the enforced planner plans within all four.</summary>
    LimitsMissing,
    /// <summary>The planner is already enforced; the reset runs once.</summary>
    AlreadyLive,
}

/// <summary>The outcome of <see cref="PlannerCutoffService.RunAsync"/>: either a refusal or the deleted row counts.</summary>
public sealed record PlannerCutoffOutcome(PlannerCutoffRefusal Refusal, PlannerCutoffResponse? Result);

/// <summary>
/// The cutoff day (B-737): resets a child's learning state and study plans and switches its day planner to enforced, all in one
/// transaction - a reset without the switch (or the switch without the reset) would let the enforced duty run beside the old
/// plans. What the child earned stays: coins, gems, skins, shop purchases and the point ledger hold no reference to a plan or
/// position, and the reward history (daily box, missions, achievements, ladder rungs, paid tower trophy rewards, finished mixed reviews) stays readable. Tower runs
/// go with their positions (database cascade): today's tower minutes start from zero, but the trophy total survives as a carried-over
/// sum (B-1201), and paid trophy steps are not paid again. Evaluation marks (<see cref="EvaluatedDay"/>) stay, so a closed day is not evaluated again from the emptied data. The learn level survives: its total is carried over before the delete (B-1880). The streak starts anew
/// because it is walked over the child's plans, which are gone.
/// </summary>
public class PlannerCutoffService(PuglingDbContext db, LearningDay learningDay, DailyPlanner planner, PositionProgressService progress,
    LearnLevelService learnLevel, ObjectiveRewardService objectiveRewards, GamificationService gamification, ILogger<PlannerCutoffService> logger)
{
    /// <summary>
    /// Runs the cutoff for the child, or refuses without changing anything. The caller has checked ownership. Deletes run as set
    /// statements; what hangs off a plan or position (per-position progress, goal rewards and penalties, review rows, tower runs,
    /// mixed-review cards) goes by the database cascade, and feedback and remarks lose their position reference (set null).
    /// </summary>
    public async Task<PlannerCutoffOutcome> RunAsync(int childId, string? confirmation, CancellationToken ct)
    {
        var child = await db.Children.AsNoTracking().FirstAsync(c => c.Id == childId, ct);
        if (!string.Equals(confirmation?.Trim(), child.Name.Trim(), StringComparison.OrdinalIgnoreCase))
            return Refused(PlannerCutoffRefusal.ConfirmationMismatch);
        if (child.DailyTasksMin is null || child.DailyTasksMax is null || child.DailyNewWordsMin is null || child.DailyNewWordsMax is null)
            return Refused(PlannerCutoffRefusal.LimitsMissing);

        var today = learningDay.Today;
        // What the old plans still owe is booked first: a missed duty whose penalty no login has settled yet, and a key result
        // reached but not yet paid, would otherwise vanish with the positions and the learning state they are judged from.
        await progress.SettleClosedPeriodsAsync(childId, today, ct);
        await objectiveRewards.SettleAsync(childId, today, ct);
        // Ladder rungs are booked lazily at the next write seam and shown as reached meanwhile; the reset below empties
        // the data their metrics are computed from, so every reached rung is booked now (B-221).
        await gamification.AwardWholeLadderAsync(childId, today, ct);

        PlannerCutoffResponse result;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            // The switch is the first write and the only "already enforced" check: it takes the database's write lock, so a second
            // cutoff - also one racing this one - finds no row to switch and leaves without deleting anything.
            var switched = await db.Children
                .Where(c => c.Id == childId && c.PlannerMode != PlannerMode.Enforced)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.PlannerMode, PlannerMode.Enforced)
                    .SetProperty(c => c.PlannerSince, today), ct);
            if (switched == 0) return Refused(PlannerCutoffRefusal.AlreadyLive);

            // The learn level is counted from the rows deleted below (B-1880): its total so far becomes the floor first, in the
            // same transaction, so the level neither falls nor counts the old history twice.
            var level = await learnLevel.ForChildAsync(childId, today, ct);
            await db.Children.Where(c => c.Id == childId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.LearnXpCarried, level.Xp), ct);
            // The tower trophies are earned recognition, not learning state (B-1201): the runs go with the positions, their sum stays.
            var runTrophies = await db.TowerGameRuns.Where(r => r.ChildId == childId).SumAsync(r => r.Trophies, ct);
            await db.Children.Where(c => c.Id == childId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.TowerTrophiesCarried, c => c.TowerTrophiesCarried + runTrophies), ct);

            var plans = db.StudyPlans.Where(p => p.ChildId == childId);
            var positions = await db.PlanPositions.CountAsync(p => p.StudyPlan!.ChildId == childId, ct);
            var dailyPlans = await db.DailyPlans.Where(p => p.ChildId == childId).ExecuteDeleteAsync(ct);
            var evaluations = await db.DailyEvaluations.Where(e => e.ChildId == childId).ExecuteDeleteAsync(ct);
            var events = await db.ItemReviewEvents.Where(e => e.ChildId == childId).ExecuteDeleteAsync(ct);
            var items = await db.ItemProgress.Where(i => i.ChildId == childId).ExecuteDeleteAsync(ct);
            // A finished mixed review paid coins and stays as history; an open one loses its cards with the positions.
            await db.MixedReviewRuns.Where(r => r.ChildId == childId && r.CompletedAt == null).ExecuteDeleteAsync(ct);
            var tests = await db.TestAttempts.Where(t => t.StudyPlan!.ChildId == childId).ExecuteDeleteAsync(ct);
            var sessions = await db.PracticeSessions.Where(s => s.StudyPlan!.ChildId == childId).ExecuteDeleteAsync(ct);
            var studyPlans = await plans.ExecuteDeleteAsync(ct);
            await tx.CommitAsync(ct);
            result = new PlannerCutoffResponse(PlannerMode.Enforced, today, studyPlans, positions, sessions, tests, items, events,
                dailyPlans, evaluations);
        }

        // B-1039: enforced counts from the switch, so today's plan is made now - from no positions it is empty and owes nothing.
        // A step after the commit: a client abort must not decide it, and a failure leaves it to the next access.
        try
        {
            await planner.SwitchedToEnforcedAsync(childId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tagesplan für Kind {ChildId} ließ sich nach dem Stichtag nicht anlegen; der nächste Zugriff versucht es erneut.", childId);
        }
        return new PlannerCutoffOutcome(PlannerCutoffRefusal.None, result);
    }

    private static PlannerCutoffOutcome Refused(PlannerCutoffRefusal refusal) => new(refusal, null);
}
