using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The child's queue (B-220): the open duties, the due cards, the open missions and the overdue objectives, grouped by when
/// they are due and ordered by what doing nothing costs. A pure read model over the existing sources - the duties come from
/// <see cref="PositionProgressService.ComputeChildDayAsync"/> like the day view, missions from
/// <see cref="GamificationService"/>, objectives from <see cref="ObjectiveEvaluationService"/>. It invents no rule of its
/// own about what is a duty, what is met or what a missed period costs.
/// </summary>
public class ChildQueueService(PuglingDbContext db, PositionProgressService progress, GamificationService gamification,
    ObjectiveEvaluationService objectives)
{
    /// <summary>The kinds of <see cref="QueueEntry.Kind"/>; an open set in the contract, so clients skip unknown ones.</summary>
    public static class Kinds
    {
        /// <summary>An open goal of a position.</summary>
        public const string Duty = "duty";
        /// <summary>A position's cards due today.</summary>
        public const string Cards = "cards";
        /// <summary>An open mission.</summary>
        public const string Mission = "mission";
        /// <summary>An objective past its due date.</summary>
        public const string Objective = "objective";
        /// <summary>The planner's one optional bonus round (B-1205): free, never charged, only once every duty of the day is done.</summary>
        public const string Bonus = "bonus";
        /// <summary>The warm-up for a lesson whose homework is still open (B-2301): free, no duty, stateless to play.</summary>
        public const string Prep = "prep";
    }

    private enum Group { Today, ThisWeek, Overdue }

    /// <summary>The queue of <paramref name="childId"/> on the learning day <paramref name="day"/>.</summary>
    public async Task<QueueResponse> ComputeAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var entries = new List<(Group Group, QueueEntry Entry)>();

        var childDay = await progress.ComputeChildDayAsync(childId, day, ct);
        var overdueCards = await progress.OverdueCardsAsync(childDay, ct);
        // A remediation (B-635) plays its open tasks, not the Leitner due list: its due count is no work of its round, so it
        // shows no cards - the duty line itself is the remediation.
        var ids = childDay.Positions.Select(s => s.PositionId).ToList();
        var remediations = (await db.PlanPositions.AsNoTracking().Where(p => ids.Contains(p.Id) && p.Remediation)
            .Select(p => p.Id).ToListAsync(ct)).ToHashSet();
        foreach (var s in childDay.Positions)
        {
            var duty = s.Cadence != GoalCadence.None;
            var cards = s.UseLeitner && !remediations.Contains(s.PositionId) ? s.DueCount : 0;
            var late = overdueCards.ContainsKey(s.PositionId);
            // A met goal has nothing left to do; a closed period never shows here, it is already booked (AK 3, AK 4).
            if (duty && !s.GoalMet)
            {
                var dueBy = PositionProgressService.PeriodEnd(s.Cadence, day);
                // One line per position (B-1414): the open goal carries its cards, and late cards do not move it out of its
                // group - the goal comes first. The price only where the settlement would charge it, the same gate as the
                // deadline on the path (B-1022).
                entries.Add((dueBy is { } end && end > day ? Group.ThisWeek : Group.Today,
                    new QueueEntry(Kinds.Duty, s.ExerciseTitle, s.SubjectName, dueBy, true, s.OwesDuty ? s.PenaltyCoins : 0, cards,
                        s.Cadence, s.PositionId, s.PlanId, CardsOverdue: late)));
            }
            // Without an open goal the cards stand alone: a free position, or one whose goal is met - never charged.
            else if (cards > 0)
                entries.Add((late ? Group.Overdue : Group.Today,
                    new QueueEntry(Kinds.Cards, s.ExerciseTitle, s.SubjectName, day, duty, 0, cards, GoalCadence.None,
                        s.PositionId, s.PlanId)));
        }

        // B-1205: the enforced plan's bonus round. After the duties only (no open duty line), and never for a position that is a
        // duty itself today (a supervisor may have added it by hand) nor one whose cards already stand in the queue.
        if (!entries.Any(e => e.Entry.Kind == Kinds.Duty))
        {
            var bonus = await db.DailyPlans.AsNoTracking()
                .Where(p => p.ChildId == childId && p.Day == day && p.Mode == PlannerMode.Enforced && p.BonusPositionId != null)
                .Select(p => new { p.BonusPositionId, p.BonusExerciseTitle, p.BonusReason }).FirstOrDefaultAsync(ct);
            var s = bonus is null ? null : childDay.Positions.FirstOrDefault(x => x.PositionId == bonus.BonusPositionId);
            // One round: once the child answered on the bonus position today, the suggestion is used up and leaves the queue.
            var played = bonus is not null && await db.ItemReviewEvents.AsNoTracking()
                .AnyAsync(e => e.ChildId == childId && e.PlanPositionId == bonus.BonusPositionId && e.Day == day, ct);
            if (bonus is not null && s is not null && !played && entries.All(e => e.Entry.PositionId != s.PositionId))
                entries.Add((Group.Today, new QueueEntry(Kinds.Bonus, bonus.BonusExerciseTitle ?? s.ExerciseTitle, s.SubjectName, day, false, 0, 0,
                    GoalCadence.None, s.PositionId, s.PlanId, Reason: bonus.BonusReason)));
        }

        // B-2301: the warm-up the child's preview of yesterday named for today - only under the enforced planner (like the bonus),
        // and only while the homework is still open: a handed-in one takes it off the queue when read.
        var enforced = await db.DailyPlans.AsNoTracking()
            .AnyAsync(p => p.ChildId == childId && p.Day == day && p.Mode == PlannerMode.Enforced, ct);
        if (enforced)
        {
            var preps = await db.PrepReminders.AsNoTracking()
                .Where(r => r.ChildId == childId && r.Day == day
                    && (r.Homework!.Status == HomeworkStatus.Open || r.Homework.Status == HomeworkStatus.Rework))
                // The homework is a task of today's plan (B-5213): the duty line already carries it, the warm-up would list it twice.
                .Where(r => !db.DailyTasks.Any(t => t.HomeworkId == r.HomeworkId && t.ExerciseId == r.ExerciseId && t.DailyPlan!.ChildId == childId
                    && t.DailyPlan.Day == day && t.StruckAt == null))
                .OrderBy(r => r.Id)
                .Select(r => new { r.ExerciseId, r.Exercise!.Title, SubjectName = r.Homework!.Subject != null ? r.Homework.Subject.Name : "" })
                .ToListAsync(ct);
            foreach (var r in preps)
                entries.Add((Group.Today, new QueueEntry(Kinds.Prep, r.Title, r.SubjectName, day, false, 0, 0, GoalCadence.None,
                    ExerciseId: r.ExerciseId)));
        }

        var (missions, _) = await gamification.MissionStatusesAsync(childId, day, 0, int.MaxValue, ct);
        foreach (var m in missions.Where(m => !m.Completed))
        {
            DateOnly? dueBy = m.DaysLeft is { } left ? day.AddDays(left) : null;
            entries.Add((dueBy is { } end && end > day ? Group.ThisWeek : Group.Today,
                new QueueEntry(Kinds.Mission, m.Title, "", dueBy, false, 0, Math.Max(0, m.Target - m.Current), GoalCadence.None,
                    MissionId: m.Id)));
        }

        // The evaluation loads the child's learning state; most days no objective is past its date, so ask that first.
        var anyLate = await db.Objectives.AsNoTracking().AnyAsync(o => o.ChildId == childId && o.Active && o.DueDate < day, ct);
        foreach (var o in (anyLate ? await objectives.EvaluateAllAsync(childId, day, activeOnly: true, ct) : [])
                     .Where(o => o.Status == GoalStatus.Overdue))
            entries.Add((Group.Overdue, new QueueEntry(Kinds.Objective, o.Objective.Title, "", o.Objective.DueDate, false, 0, 0,
                GoalCadence.None, ObjectiveId: o.Objective.Id)));

        return new QueueResponse(childId, day, Ordered(entries, Group.Today), Ordered(entries, Group.ThisWeek),
            Ordered(entries, Group.Overdue));
    }

    // Culture-independent, yet "Ä" sorts with "A" - an ordinal compare would put an umlaut subject after "Z".
    private static readonly StringComparer SubjectOrder = StringComparer.Create(CultureInfo.InvariantCulture, false);

    // Decision 5: the highest price first, then the subject; entries without a price after every priced one. The sort is
    // stable, so equal entries keep the order of their source (plan and path order, then missions, then objectives).
    private static List<QueueEntry> Ordered(List<(Group Group, QueueEntry Entry)> entries, Group group) =>
        entries.Where(e => e.Group == group).Select(e => e.Entry)
            .OrderByDescending(e => e.PenaltyCoins)
            .ThenBy(e => e.SubjectName, SubjectOrder)
            .ToList();
}
