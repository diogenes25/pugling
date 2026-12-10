using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The supervisor's one look per child: is it on track with its daily duty, does it do its homework, when is the next
/// class test. It computes nothing of its own - the duty comes from <see cref="ChildrenDashboardService"/>, the test's
/// readiness from <see cref="ClassTestReadinessService"/> - so the glance cannot disagree with the pages behind it.
/// </summary>
public class ChildrenGlanceService(PuglingDbContext db, ChildrenDashboardService dashboard, ClassTestReadinessService readiness,
    HomeworkService homeworks, DutyCalendar calendar)
{
    /// <summary>Days before today the duty and the missed homework look back on.</summary>
    public const int WindowDays = 7;

    /// <summary>Builds the glance for all of the supervisor's children on <paramref name="today"/>.</summary>
    public async Task<ChildrenGlance> BuildAsync(int supervisorId, DateOnly today, CancellationToken ct)
    {
        var children = await dashboard.ChildrenOfAsync(supervisorId, ct);
        var rows = new List<ChildGlance>(children.Count);
        foreach (var (childId, name) in children)
        {
            var duty = await DutyAsync(childId, await dashboard.GlanceDayAsync(childId, today, ct), today, ct);
            var homework = await HomeworkAsync(childId, today, ct);
            var (next, ungraded) = await ClassTestsAsync(childId, today, ct);
            rows.Add(new ChildGlance(childId, name, duty, homework, next, ungraded));
        }
        return new ChildrenGlance(today, rows);
    }

    private async Task<GlanceDuty> DutyAsync(int childId, ChildrenDashboardService.GlanceDay today, DateOnly date, CancellationToken ct)
    {
        // Only finished days are judged: a look in the morning must not read as a missed day.
        var days = await dashboard.ChildDaysAsync(childId, date.AddDays(-WindowDays), date.AddDays(-1), ct);
        var dutyDays = days.Count(d => d.DutyDone is not null);
        var missed = days.Count(d => d.DutyDone == false);
        var track = dutyDays == 0 && today.GoalsTotal == 0 ? GlanceTrack.NoDuty
            : missed == 0 ? GlanceTrack.OnTrack
            : missed == 1 ? GlanceTrack.Slipping
            : GlanceTrack.Behind;
        return new GlanceDuty(track, dutyDays, missed, days.Sum(d => d.GoalsMet), days.Sum(d => d.GoalsTotal), today.GoalsTotal, today.GoalsMet, today.DutyDone, today.Answers,
            today.DailyTotal, today.DailyMet, today.WeeklyTotal, today.WeeklyMet);
    }

    private async Task<GlanceHomework> HomeworkAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var since = today.AddDays(-WindowDays);
        var rows = await db.Homeworks.AsNoTracking().Include(h => h.Submissions)
            .Where(h => h.ChildId == childId && (h.DueOn >= since || h.Status == HomeworkStatus.Submitted))
            .ToListAsync(ct);
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        // Rework counts as not handed in: the child has to hand in again.
        static bool NothingIn(HomeworkStatus s) => s is HomeworkStatus.Open or HomeworkStatus.Rework;
        return new GlanceHomework(
            Open: rows.Count(h => h.DueOn >= today && NothingIn(h.Status)),
            // Finished only: a hand-in still waiting for review counts under AwaitingReview, not twice.
            DoneToday: rows.Count(h => h.DueOn == today && h.Status is HomeworkStatus.Accepted or HomeworkStatus.Done),
            // The penalty's own rule, not the status: on time and given back is not missed, handed in late is.
            Missed: rows.Count(h => h.DueOn >= since && h.DueOn < today && homeworks.IsMissed(h, dutyDays)),
            AwaitingReview: rows.Count(h => h.Status == HomeworkStatus.Submitted));
    }

    private async Task<(GlanceClassTest? Next, int Ungraded)> ClassTestsAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var next = await readiness.Upcoming(childId, today)
            .Select(k => new { k.Id, k.Title, SubjectName = k.Subject != null ? k.Subject.Name : null, k.ScheduledDate })
            .FirstOrDefaultAsync(ct);
        var ungraded = await db.Klassenarbeiten.AsNoTracking()
            .CountAsync(k => k.ChildId == childId && k.Grade == null
                && ((k.Status == KlassenarbeitStatus.Planned && k.ScheduledDate < today) || k.Status == KlassenarbeitStatus.Written), ct);
        if (next is null) return (null, ungraded);

        var ready = await readiness.ComputeAsync(childId, next.Id, ct);
        return (new GlanceClassTest(next.Id, next.Title, next.SubjectName, next.ScheduledDate,
            next.ScheduledDate.DayNumber - today.DayNumber, ready.TotalItems, ready.SecureItems), ungraded);
    }
}
