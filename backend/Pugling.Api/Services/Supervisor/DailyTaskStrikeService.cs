using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>Why striking a daily task was refused, or <see cref="None"/> when it was struck.</summary>
public enum TaskStrikeRefusal
{
    /// <summary>The task is struck.</summary>
    None,
    /// <summary>No such task of this child.</summary>
    NotFound,
    /// <summary>The task belongs to another day's plan.</summary>
    NotToday,
    /// <summary>The task's plan is a shadow plan: it owes nothing, and switching to enforced replaces it (B-1039).</summary>
    NotEnforced,
    /// <summary>The task is struck already.</summary>
    AlreadyStruck,
    /// <summary>The child started the task today.</summary>
    Started,
}

/// <summary>
/// The supervisor's emergency brake on the day planner (B-1203): strikes a task of today's plan the child has not started. A struck
/// task stays as the record of the intervention (<see cref="Models.DailyTask.StruckAt"/>) and owes nothing from then on - the duty
/// calendar, the dose, the goal stamp, the task penalty and the planner's "left open yesterday" all skip it. Only today: a task of a
/// past day may already have cost a penalty, and striking it would take that back. Only an enforced plan: a shadow task owes nothing,
/// and switching the planner to enforced replaces today's shadow plan, struck rows included.
/// </summary>
public class DailyTaskStrikeService(PuglingDbContext db, LearningDay learningDay, TimeProvider time)
{
    /// <summary>
    /// Strikes the task, or refuses without changing anything. The stamp is the transaction's first write, so a child's answer
    /// arriving at the same moment waits for the database lock and lands either before the "started" check (refusal) or after the
    /// strike (free practice) - never a half state.
    /// </summary>
    public async Task<TaskStrikeRefusal> StrikeAsync(int childId, int taskId, CancellationToken ct)
    {
        var task = await db.DailyTasks.AsNoTracking()
            .Where(t => t.Id == taskId && t.DailyPlan!.ChildId == childId)
            .Select(t => new { t.DailyPlan!.Day, t.DailyPlan.Mode, t.StruckAt })
            .FirstOrDefaultAsync(ct);
        if (task is null) return TaskStrikeRefusal.NotFound;
        var today = learningDay.Today;
        if (task.Day != today) return TaskStrikeRefusal.NotToday;
        if (task.Mode != PlannerMode.Enforced) return TaskStrikeRefusal.NotEnforced;
        if (task.StruckAt is not null) return TaskStrikeRefusal.AlreadyStruck;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var struck = await db.DailyTasks.Where(t => t.Id == taskId && t.StruckAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.StruckAt, time.GetUtcNow().UtcDateTime), ct);
        if (struck == 0) return TaskStrikeRefusal.AlreadyStruck;
        if ((await StartedAsync(childId, today, [taskId], ct)).Count > 0) return TaskStrikeRefusal.Started;
        await tx.CommitAsync(ct);
        return TaskStrikeRefusal.None;
    }

    /// <summary>
    /// The tasks of today's enforced plan the supervisor may strike now: not struck and not started. Tasks of other days and of shadow
    /// plans are never strikable.
    /// </summary>
    public async Task<IReadOnlySet<int>> StrikableAsync(int childId, IReadOnlyCollection<int> taskIds, CancellationToken ct)
    {
        var today = learningDay.Today;
        var open = await db.DailyTasks.AsNoTracking()
            .Where(t => taskIds.Contains(t.Id) && t.DailyPlan!.ChildId == childId && t.DailyPlan.Day == today
                && t.DailyPlan.Mode == PlannerMode.Enforced && t.StruckAt == null)
            .Select(t => t.Id).ToListAsync(ct);
        if (open.Count == 0) return new HashSet<int>();
        var started = await StartedAsync(childId, today, open, ct);
        return open.Where(id => !started.Contains(id)).ToHashSet();
    }

    // Started (B-644 decision 20): today an answer, a practice session, a test or a tower run of the child at the task's position, or
    // the task's goal already met. Answers of every source count - a word played in the tower game is played - except test answers:
    // a test is judged by its attempt, and the supervisor's own test preview (BySupervisor) is not the child's. A practice session the
    // supervisor ran at the position counts: it is a catch-up that moves the child's learning state, and sessions carry no actor.
    private async Task<HashSet<int>> StartedAsync(int childId, DateOnly today, IReadOnlyCollection<int> taskIds, CancellationToken ct)
    {
        var tasks = await db.DailyTasks.AsNoTracking()
            .Where(t => taskIds.Contains(t.Id))
            .Select(t => new { t.Id, t.PlanPositionId, t.DoneAt })
            .ToListAsync(ct);
        var positions = tasks.Where(t => t.PlanPositionId != null).Select(t => t.PlanPositionId!.Value).Distinct().ToList();
        var touched = new HashSet<int>();
        if (positions.Count > 0)
        {
            touched.UnionWith(await db.ItemReviewEvents.AsNoTracking()
                .Where(e => e.ChildId == childId && e.Day == today && e.Source != ItemReviewSource.Test && e.PlanPositionId != null
                    && positions.Contains(e.PlanPositionId.Value))
                .Select(e => e.PlanPositionId!.Value).Distinct().ToListAsync(ct));
            // B-3601: free practice (B-821) is not work done - it must not spare the stick on a position never played.
            touched.UnionWith(await db.PracticeSessions.AsNoTracking()
                .Where(s => s.Day == today && s.Mode != PlayMode.Frei && s.PlanPositionId != null && positions.Contains(s.PlanPositionId.Value))
                .Select(s => s.PlanPositionId!.Value).Distinct().ToListAsync(ct));
            touched.UnionWith(await db.TestAttempts.AsNoTracking()
                .Where(a => a.Day == today && !a.BySupervisor && a.PlanPositionId != null && positions.Contains(a.PlanPositionId.Value))
                .Select(a => a.PlanPositionId!.Value).Distinct().ToListAsync(ct));
            touched.UnionWith(await db.TowerGameRuns.AsNoTracking()
                // A free run (B-5216) has no position: it spares no task's stick.
                .Where(r => r.ChildId == childId && r.Day == today && r.PlanPositionId != null && positions.Contains(r.PlanPositionId.Value))
                .Select(r => r.PlanPositionId!.Value).Distinct().ToListAsync(ct));
        }
        return tasks.Where(t => t.DoneAt != null || (t.PlanPositionId is { } p && touched.Contains(p))).Select(t => t.Id).ToHashSet();
    }
}
