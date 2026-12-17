using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Creator;

/// <summary>
/// Turns a teacher's class assignment into point-free positions in the members' plans and reads how far they are (B-1761).
/// Everything is idempotent over <see cref="AssignmentPosition"/>; nothing runs in the background (no scheduler, B-739 line).
/// </summary>
public class AssignmentService(PuglingDbContext db, LearningDay learningDay, TimeProvider time, ExerciseTypeRegistry types)
{
    /// <summary>How many exercises of the unit each child gets.</summary>
    public const int SetSize = 3;

    // Never evicted on purpose (a semaphore is a few bytes; removing one in the finally would race a waiter). One run per assignment at a time: the "already holds positions" check and the insert are two steps, and a double click on
    // "materialize" (or a join racing it) would otherwise hand a child two sets - the unique index cannot see it, each run
    // creates new positions. The lock is per process, like the whole app.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim> Locks = new();

    /// <summary>
    /// Materialises <paramref name="assignment"/> for the members (all of the class, or just <paramref name="onlyChildId"/>).
    /// A child that already holds positions of the assignment, or has no active plan in the subject (one that starts later gets its positions now and plays them from its start), is skipped. Saves itself.
    /// </summary>
    public async Task<int> MaterializeAsync(TeacherAssignment assignment, int? onlyChildId, CancellationToken ct)
    {
        var gate = Locks.GetOrAdd(assignment.Id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            return await MaterializeLockedAsync(assignment, onlyChildId, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<int> MaterializeLockedAsync(TeacherAssignment assignment, int? onlyChildId, CancellationToken ct)
    {
        var today = learningDay.Today;
        var childIds = await db.ClassMemberships.Where(m => m.ClassId == assignment.ClassId && (onlyChildId == null || m.ChildId == onlyChildId))
            .Select(m => m.ChildId).ToListAsync(ct);
        var made = 0;
        foreach (var childId in childIds)
        {
            if (await db.AssignmentPositions.AnyAsync(p => p.AssignmentId == assignment.Id && p.ChildId == childId, ct)) continue;
            // The plan the father steers in this subject: active and not ended (B-539 allows one active plan per subject).
            var plan = await db.StudyPlans.Where(p => p.ChildId == childId && p.Active && p.SubjectId == assignment.SubjectId
                    && (p.EndDate == null || p.EndDate >= today))
                .OrderByDescending(p => p.Id).FirstOrDefaultAsync(ct);
            if (plan is null) continue;

            var inPlan = await db.PlanPositions.Where(p => p.StudyPlanId == plan.Id).Select(p => p.ExerciseId).ToListAsync(ct);
            // Executable for the child's supervisors, the rule of the class-test duty (B-941); an empty exercise would be a duty nobody can meet.
            var candidates = await db.Exercises.AsNoTracking().Include(e => e.InterestLinks)
                .Where(e => e.SeriesUnitId == assignment.SeriesUnitId && !inPlan.Contains(e.Id)
                    && (e.ExecutePublic || db.ExerciseGrants.Any(g => g.ExerciseId == e.Id
                        && db.SupervisorLinks.Any(l => l.StudentId == childId && l.SupervisorId == g.CreatorId))))
                .ToListAsync(ct);
            var filled = new List<Exercise>();
            foreach (var e in candidates)
                if (types.ByKey(e.Type)?.StoreResolution != StoreResolution.ItemTable || await db.ExerciseItems.AnyAsync(i => i.ExerciseId == e.Id, ct))
                    filled.Add(e);
            if (filled.Count == 0) continue;

            var weights = await db.ChildInterests.Where(i => i.ChildId == childId).ToDictionaryAsync(i => i.InterestTagId, i => i.Weight, ct);
            var chosen = Pick(filled, weights, childId);

            var now = time.GetUtcNow().UtcDateTime;
            var order = ((await db.PlanPositions.Where(p => p.StudyPlanId == plan.Id).MaxAsync(p => (int?)p.Order, ct)) ?? -1) + 1;
            foreach (var exercise in chosen)
            {
                // Point-free and without duty: no goal reward, no new-content points, no penalty, no cadence (decisions 6, 9).
                var position = new PlanPosition
                {
                    StudyPlanId = plan.Id,
                    ExerciseId = exercise.Id,
                    Order = order++,
                    CreatedAt = now,
                    DutySince = learningDay.DayOf(now),
                    Cadence = GoalCadence.None,
                    PointsGoalMet = 0,
                    NewContentPoints = 0,
                    ComboBonusPoints = 0,
                    SpeedBonusPoints = 0,
                    PenaltyCoins = 0,
                    UseLeitner = exercise.DefaultUseLeitner,
                    RequireTypedTest = exercise.DefaultRequireTypedTest,
                };
                db.AssignmentPositions.Add(new AssignmentPosition { AssignmentId = assignment.Id, ChildId = childId, PlanPosition = position });
                made++;
            }
        }
        await db.SaveChangesAsync(ct);
        return made;
    }

    /// <summary>
    /// The child's set: most matching interests first (a disliked tag counts against), ties by a fixed hash of child and exercise,
    /// so the same data gives the same set and two children with different interests get different ones.
    /// </summary>
    public static List<Exercise> Pick(IReadOnlyList<Exercise> exercises, IReadOnlyDictionary<int, int> interestWeights, int childId) =>
        exercises
            .OrderByDescending(e => e.InterestLinks.Sum(l => interestWeights.TryGetValue(l.InterestTagId, out var w) ? Math.Sign(w) : 0))
            .ThenBy(e => unchecked(((long)childId * 73856093L) ^ ((long)e.Id * 19349663L)) % 100003)
            .ThenBy(e => e.Id)
            .Take(SetSize).ToList();

    /// <summary>Each member's state for the assignment, under the alias the parent chose.</summary>
    public async Task<List<AssignmentCompletionResponse>> CompletionsAsync(TeacherAssignment a, CancellationToken ct) =>
        (await CompletionsManyAsync([a], ct))[a.Id];

    /// <summary>
    /// <see cref="CompletionsAsync"/> for several assignments of ONE class with a fixed number of queries (members, positions,
    /// passed tests) instead of three per assignment.
    /// </summary>
    public async Task<Dictionary<int, List<AssignmentCompletionResponse>>> CompletionsManyAsync(IReadOnlyList<TeacherAssignment> assignments, CancellationToken ct)
    {
        var result = new Dictionary<int, List<AssignmentCompletionResponse>>();
        if (assignments.Count == 0) return result;
        var classIds = assignments.Select(a => a.ClassId).Distinct().ToList();
        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var members = await db.ClassMemberships.AsNoTracking().Where(m => classIds.Contains(m.ClassId))
            .OrderBy(m => m.Alias).ThenBy(m => m.Id).Select(m => new { m.ClassId, m.ChildId, m.Alias }).ToListAsync(ct);
        var positions = await db.AssignmentPositions.AsNoTracking().Where(p => assignmentIds.Contains(p.AssignmentId))
            .Select(p => new { p.AssignmentId, p.ChildId, p.PlanPositionId }).ToListAsync(ct);
        var ids = positions.Select(p => p.PlanPositionId).ToList();
        // First passed completion per position; the view-as-child attempts are hidden by the global filter, supervisor catch-ups do not count.
        var passed = (await db.TestAttempts.AsNoTracking()
                .Where(t => t.PlanPositionId != null && ids.Contains(t.PlanPositionId.Value) && t.Passed && !t.BySupervisor && t.CompletedAt != null)
                .Select(t => new { Id = t.PlanPositionId!.Value, At = t.CompletedAt!.Value }).ToListAsync(ct))
            .GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.Min(t => t.At));

        foreach (var a in assignments)
        {
            var rows = new List<AssignmentCompletionResponse>();
            foreach (var m in members.Where(m => m.ClassId == a.ClassId))
            {
                var mine = positions.Where(p => p.AssignmentId == a.Id && p.ChildId == m.ChildId).Select(p => p.PlanPositionId).ToList();
                if (mine.Count == 0) { rows.Add(new(m.Alias, AssignmentStatus.Pending, 0, 0, null)); continue; }
                var done = mine.Count(passed.ContainsKey);
                var all = done == mine.Count;
                DateTime? completedAt = all ? mine.Max(id => passed[id]) : null;
                rows.Add(new(m.Alias, StatusOf(all, completedAt, a.DueDate), mine.Count, done, completedAt));
            }
            result[a.Id] = rows;
        }
        return result;
    }

    /// <summary>Done only if every test passed on or before the due day; past the due day anything else is overdue, never "done".</summary>
    private string StatusOf(bool all, DateTime? completedAt, DateOnly due) =>
        all && learningDay.DayOf(completedAt!.Value) <= due ? AssignmentStatus.Done
        : learningDay.Today > due ? AssignmentStatus.Overdue : AssignmentStatus.Open;

    /// <summary>The child's own view (B-1762): its assignments, nearest due day first, each with its positions and state.</summary>
    public async Task<List<SchoolAssignmentResponse>> ForChildAsync(int childId, CancellationToken ct)
    {
        var rows = await db.AssignmentPositions.AsNoTracking().Where(p => p.ChildId == childId)
            .Select(p => new
            {
                p.AssignmentId,
                p.PlanPositionId,
                PlanId = p.PlanPosition!.StudyPlanId,
                Title = p.PlanPosition.Exercise!.Title,
                Class = p.Assignment!.Class!.Name,
                Subject = p.Assignment.Subject!.Name,
                Unit = p.Assignment.SeriesUnit!.Label,
                p.Assignment.DueDate,
            }).ToListAsync(ct);
        var ids = rows.Select(r => r.PlanPositionId).ToList();
        var passed = (await db.TestAttempts.AsNoTracking()
                .Where(t => t.PlanPositionId != null && ids.Contains(t.PlanPositionId.Value) && t.Passed && !t.BySupervisor && t.CompletedAt != null)
                .Select(t => new { Id = t.PlanPositionId!.Value, At = t.CompletedAt!.Value }).ToListAsync(ct))
            .GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.Min(t => t.At));
        return rows.GroupBy(r => r.AssignmentId).Select(g =>
            {
                var first = g.First();
                var all = g.All(r => passed.ContainsKey(r.PlanPositionId));
                DateTime? completedAt = all ? g.Max(r => passed[r.PlanPositionId]) : null;
                return new SchoolAssignmentResponse(g.Key, first.Class, first.Subject, first.Unit, first.DueDate, StatusOf(all, completedAt, first.DueDate),
                    g.OrderBy(r => r.PlanPositionId).Select(r => new SchoolAssignmentPosition(r.PlanId, r.PlanPositionId, r.Title, passed.ContainsKey(r.PlanPositionId))).ToList());
            })
            .OrderBy(a => a.DueDate).ThenBy(a => a.AssignmentId).ToList();
    }

    /// <summary>The positions of a plan that stem from a class assignment, for the father's plan view (B-1762).</summary>
    public Task<List<PlanAssignmentMark>> MarksOfPlanAsync(int planId, CancellationToken ct) =>
        db.AssignmentPositions.AsNoTracking().Where(p => p.PlanPosition!.StudyPlanId == planId)
            .OrderBy(p => p.PlanPositionId)
            .Select(p => new PlanAssignmentMark(p.PlanPositionId, p.AssignmentId, p.Assignment!.Class!.Name, p.Assignment.DueDate)).ToListAsync(ct);
}
