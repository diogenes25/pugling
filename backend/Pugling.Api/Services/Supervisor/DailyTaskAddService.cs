using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>Why adding a daily task was refused, or <see cref="None"/> when it was added.</summary>
public enum TaskAddRefusal
{
    /// <summary>The task is added.</summary>
    None,
    /// <summary>The position is not one of an active plan of this child.</summary>
    NotFound,
    /// <summary>The position belongs to an active plan but owes no duty today (a free position, a duty ended or not begun).</summary>
    NoDuty,
    /// <summary>Today has no enforced plan: the planner is off or in shadow mode, it is before 6 a.m., or today owes no duty.</summary>
    NotEnforced,
    /// <summary>The position has a task in force today.</summary>
    ExistsForPosition,
    /// <summary>The position is cold (none of its words introduced) and no new word is left under the ceiling.</summary>
    NothingToDo,
}

/// <summary>
/// The outcome of <see cref="DailyTaskAddService.AddAsync"/>: the refusal, or the added task with the names its response shows (the
/// subject's, empty without one, and the adding adult's).
/// </summary>
public sealed record TaskAddResult(TaskAddRefusal Refusal, DailyTask? Task = null, string SubjectName = "", string? AdultName = null);

/// <summary>
/// The supervisor's second intervention on the day planner (B-1204): adds a position of an active plan to today's enforced plan as a
/// task of their own. The dose is the planner's (<see cref="DailyPlanRules.AddedTask"/> over <see cref="DailyPlanner.TodayCandidatesAsync"/>),
/// within what the day's new-word ceiling leaves. The added task is an ordinary task from then on - duty, streak, penalty, catch-up and
/// striking read it like the planner's - and only <see cref="DailyTask.AddedByAdultId"/> tells whose it is.
/// </summary>
public class DailyTaskAddService(PuglingDbContext db, DailyPlanner planner, LearningDay learningDay, TimeProvider time)
{
    private const int SqliteForeignKeyViolation = 787;

    /// <summary>The local hour from which the supervisor's view asks before adding (decision 7): little of the day is left.</summary>
    public const int LateHour = 18;

    /// <summary>
    /// The positions the supervisor may add today with the dose each would get, or <c>null</c> when today has no enforced plan. Today's
    /// plan is made first if it is due, like the supervisor's list does.
    /// </summary>
    public async Task<DailyTaskCandidatesResponse?> CandidatesAsync(int childId, CancellationToken ct)
    {
        if (await TodayEnforcedPlanAsync(childId, ct) is not { } plan) return null;
        var (candidates, penaltyCoins) = await planner.TodayCandidatesAsync(childId, ct);
        var inForce = plan.Tasks.Where(t => t.StruckAt == null).ToList();
        var left = Math.Max(0, plan.NewWordsBudget - inForce.Sum(t => t.NewWords));
        var subjects = await SubjectNamesAsync(candidates, ct);
        var positions = candidates.Select(c =>
        {
            var dose = DailyPlanRules.AddedTask(c, left, 0, "");
            string? blocked = inForce.Any(t => t.PlanPositionId == c.PositionId) ? Errors.ApiErrors.TaskExistsForPosition.Code
                : dose is null ? Errors.ApiErrors.TaskHasNothingToDo.Code
                : null;
            return new DailyTaskCandidateResponse(c.PositionId, c.ExerciseId, c.ExerciseTitle, c.SubjectId,
                c.SubjectId is { } sid ? subjects.GetValueOrDefault(sid, "") : "", c.DueReviews, dose?.NewWords ?? 0, blocked is null,
                blocked);
        }).ToList();
        var hoursLeft = (int)Math.Ceiling((learningDay.StartUtc(plan.Day.AddDays(1)) - time.GetUtcNow().UtcDateTime).TotalHours);
        return new DailyTaskCandidatesResponse(plan.Day, left, learningDay.LocalNow.Hour >= LateHour, hoursLeft, penaltyCoins, positions);
    }

    /// <summary>
    /// Adds the position to today's enforced plan as the adult's task, at the end of the list, or refuses without changing anything.
    /// The row is the transaction's first write, so a second add (a double tap, another supervisor) or a strike of the same day waits
    /// for the database lock and then reads this row: never two tasks in force for one position, never a ceiling spent twice.
    /// </summary>
    public async Task<TaskAddResult> AddAsync(int childId, int positionId, int adultId, CancellationToken ct)
    {
        var belongs = await db.PlanPositions.AsNoTracking()
            .AnyAsync(p => p.Id == positionId && p.StudyPlan!.ChildId == childId && p.StudyPlan.Active, ct);
        if (!belongs) return new(TaskAddRefusal.NotFound);
        if (await TodayEnforcedPlanAsync(childId, ct) is not { } plan) return new(TaskAddRefusal.NotEnforced);
        var (candidates, _) = await planner.TodayCandidatesAsync(childId, ct);
        if (candidates.FirstOrDefault(c => c.PositionId == positionId) is not { } candidate) return new(TaskAddRefusal.NoDuty);
        var adultName = await db.Adults.AsNoTracking().Where(a => a.Id == adultId).Select(a => a.Name).FirstOrDefaultAsync(ct) ?? "";

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var task = new DailyTask
        {
            DailyPlanId = plan.Id,
            PlanPositionId = positionId,
            ExerciseId = candidate.ExerciseId,
            ExerciseTitle = candidate.ExerciseTitle,
            SubjectId = candidate.SubjectId,
            DueReviews = candidate.DueReviews,
            AddedByAdultId = adultId,
        };
        db.DailyTasks.Add(task);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19, SqliteExtendedErrorCode: SqliteForeignKeyViolation })
        {
            // The position (or the plan) was deleted between the checks above and the insert: it is gone, as if never there.
            db.Entry(task).State = EntityState.Detached;
            return new(TaskAddRefusal.NotFound);
        }

        // Under the lock: the day's other tasks as they stand now, including one a racing add or strike committed meanwhile.
        var others = await db.DailyTasks.AsNoTracking().Where(t => t.DailyPlanId == plan.Id && t.Id != task.Id)
            .Select(t => new { t.PlanPositionId, t.NewWords, t.Order, t.StruckAt }).ToListAsync(ct);
        var refusal = TaskAddRefusal.None;
        PlannedTask? dose = null;
        if (others.Any(t => t.StruckAt == null && t.PlanPositionId == positionId))
            refusal = TaskAddRefusal.ExistsForPosition;
        else
        {
            var left = plan.NewWordsBudget - others.Where(t => t.StruckAt == null).Sum(t => t.NewWords);
            dose = DailyPlanRules.AddedTask(candidate, left, others.Count == 0 ? 1 : others.Max(t => t.Order) + 1, adultName);
            if (dose is null) refusal = TaskAddRefusal.NothingToDo;
        }
        if (refusal != TaskAddRefusal.None || dose is null)
        {
            // Disposing the transaction rolls the row back; the tracked entity must not ride along into a later save.
            db.Entry(task).State = EntityState.Detached;
            return new(refusal);
        }
        task.Order = dose.Order;
        task.NewWords = dose.NewWords;
        task.Stage = dose.Stage;
        task.Reason = dose.Reason;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        var subjectName = (await SubjectNamesAsync([candidate], ct)).GetValueOrDefault(candidate.SubjectId ?? 0, "");
        return new(TaskAddRefusal.None, task, subjectName, adultName);
    }

    // Today's plan when it is enforced, made first if it is due; a shadow plan owes nothing, so nothing can be added to it.
    private async Task<DailyPlan?> TodayEnforcedPlanAsync(int childId, CancellationToken ct)
    {
        await planner.TryEnsureTodayAsync(childId, ct);
        var today = learningDay.Today;
        return await db.DailyPlans.AsNoTracking().Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.ChildId == childId && p.Day == today && p.Mode == PlannerMode.Enforced, ct);
    }

    private async Task<Dictionary<int, string>> SubjectNamesAsync(IReadOnlyList<PlannerCandidate> candidates, CancellationToken ct)
    {
        var ids = candidates.Where(c => c.SubjectId != null).Select(c => c.SubjectId!.Value).Distinct().ToList();
        return ids.Count == 0 ? [] : await db.Subjects.AsNoTracking().Where(s => ids.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, ct);
    }
}
