using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The supervisor's one look per child: is it on track with its daily duty, does it do its homework, when is the next
/// class test. It computes nothing of its own - the duty comes from <see cref="ChildrenDashboardService"/>, the test's
/// readiness from <see cref="ClassTestReadinessService"/>, the grade level from <see cref="SubjectLevelService"/> - so the
/// glance cannot disagree with the pages behind it.
/// </summary>
public class ChildrenGlanceService(PuglingDbContext db, ChildrenDashboardService dashboard, ClassTestReadinessService readiness,
    HomeworkService homeworks, DutyCalendar calendar, SubjectLevelService levels)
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
            var calendarOfChild = await calendar.ForChildAsync(childId, ct);
            var (duty, lastDay) = await DutyAsync(childId, await dashboard.GlanceDayAsync(childId, today, ct), today, calendarOfChild, ct);
            var homework = await HomeworkAsync(childId, today, calendarOfChild, ct);
            // The same lazily evaluated levels the child's hub reads (B-742 decision 3: a supervisor's read evaluates the day).
            var subjectLevels = await levels.ReadAsync(childId, today, ct);
            var (next, ungraded) = await ClassTestsAsync(childId, today, subjectLevels, ct);
            var level = await LevelAsync(childId, today, next?.SubjectId, subjectLevels, ct);
            rows.Add(new ChildGlance(childId, name, duty, homework, next?.Test, ungraded, lastDay, level));
        }
        return new ChildrenGlance(today, rows);
    }

    /// <summary>
    /// Weekdays from which the open weekly goals' price is named (B-592 decision 4): Friday, Saturday and Sunday. Sunday only
    /// matters where it is a learning day; with Sunday free the duty-day gate in <see cref="DutyAsync"/> names nothing then.
    /// </summary>
    internal static bool WeeklyPriceShownOn(DateOnly day) => day.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday or DayOfWeek.Sunday;

    private async Task<(GlanceDuty Duty, GlanceLastDay LastDay)> DutyAsync(int childId, ChildrenDashboardService.GlanceDay today,
        DateOnly date, ChildDutyDays dutyDays, CancellationToken ct)
    {
        // Only finished days are judged: a look in the morning must not read as a missed day.
        var days = await dashboard.ChildDaysAsync(childId, date.AddDays(-WindowDays), date.AddDays(-1), ct);
        var dutyDayCount = days.Count(d => d.DutyDone is not null);
        var missed = days.Count(d => d.DutyDone == false);
        var track = dutyDayCount == 0 && today.GoalsTotal == 0 ? GlanceTrack.NoDuty
            : missed == 0 ? GlanceTrack.OnTrack
            : missed == 1 ? GlanceTrack.Slipping
            : GlanceTrack.Behind;
        // B-592: the prices are the child's own (PositionProgressService.PriceOn), so the line cannot drift from it. A day
        // without duty owes no daily goal by that rule already; the week, which does owe on a free Sunday, is not named on such a
        // day either (decision 3).
        var dutyToday = dutyDays.IsDutyDay(date);
        var duty = new GlanceDuty(track, dutyDayCount, missed, days.Sum(d => d.GoalsMet), days.Sum(d => d.GoalsTotal), today.GoalsTotal, today.GoalsMet, today.DutyDone, today.Answers,
            today.DailyTotal, today.DailyMet, today.WeeklyTotal, today.WeeklyMet,
            today.DailyPenaltyOpen,
            dutyToday && WeeklyPriceShownOn(date) ? today.WeeklyPenaltyOpen : null);
        return (duty, LastDutyDay(days, dutyDays));
    }

    /// <summary>
    /// B-748 decisions 1 and 2: the youngest learning weekday of the window (Saturday on a Monday when Sunday is free), judged as
    /// the track judges it. A day that owed nothing - a pause, no plan - reads as a pause, never as a miss.
    /// </summary>
    private static GlanceLastDay LastDutyDay(List<ChildrenDashboardService.DayState> days, ChildDutyDays dutyDays)
    {
        // The window holds seven days, so it always holds a weekday; the fallback only guards a changed window.
        var day = days.LastOrDefault(d => dutyDays.IsWeekday(d.Day), days[^1]);
        return new GlanceLastDay(day.Day, day.DutyDone switch
        {
            true => GlanceDayOutcome.Done,
            false => GlanceDayOutcome.Missed,
            null => GlanceDayOutcome.Pause,
        });
    }

    /// <summary>
    /// B-748 decision 6: the level of the next class test's subject; without one (no test, or a test without subject) the
    /// subject with the most duty positions in today's active plans, ties by subject name. Null without a measured level.
    /// </summary>
    private async Task<GlanceLevel?> LevelAsync(int childId, DateOnly today, int? testSubjectId,
        List<SubjectLevelResponse> subjectLevels, CancellationToken ct)
    {
        if (subjectLevels.Count == 0) return null;
        SubjectLevelResponse? chosen;
        if (testSubjectId is { } subjectId)
            chosen = subjectLevels.FirstOrDefault(l => l.SubjectId == subjectId);
        else
        {
            var positions = await db.PlanPositions.AsNoTracking()
                .Where(p => p.StudyPlan!.ChildId == childId && p.StudyPlan.Active && p.StudyPlan.StartDate <= today
                    && (p.StudyPlan.EndDate == null || p.StudyPlan.EndDate >= today))
                // The subject the level is measured in: the plan's, else the exercise's series' (ActiveSubjectMeasuresAsync).
                // Only the fields DutyCadenceOn reads.
                .Select(p => new
                {
                    Position = new Models.PlanPosition { Cadence = p.Cadence, CadenceUntil = p.CadenceUntil, DutyUntil = p.DutyUntil },
                    SubjectId = p.StudyPlan!.SubjectId ?? p.Exercise!.SeriesUnit!.Series!.SubjectId,
                })
                .ToListAsync(ct);
            var dutiesBySubject = positions
                .Where(p => p.SubjectId != null && PositionProgressService.DutyCadenceOn(p.Position, today) != GoalCadence.None)
                .GroupBy(p => p.SubjectId!.Value)
                .ToDictionary(g => g.Key, g => g.Count());
            // subjectLevels is sorted by subject name, so the first of the most wins a tie.
            chosen = subjectLevels
                .Where(l => dutiesBySubject.ContainsKey(l.SubjectId))
                .OrderByDescending(l => dutiesBySubject[l.SubjectId])
                .FirstOrDefault();
        }
        return chosen is null ? null : new GlanceLevel(chosen.SubjectId, chosen.SubjectName, chosen.Level);
    }

    /// <summary>B-748 decision 3: the light of an expected grade - 1 to 3 good, 4 shaky, 5 and 6 at risk.</summary>
    internal static GlanceOutlook OutlookOf(int grade) => grade switch
    {
        <= 3 => GlanceOutlook.Good,
        4 => GlanceOutlook.Shaky,
        _ => GlanceOutlook.AtRisk,
    };

    private async Task<GlanceHomework> HomeworkAsync(int childId, DateOnly today, ChildDutyDays dutyDays, CancellationToken ct)
    {
        var since = today.AddDays(-WindowDays);
        var rows = await db.Homeworks.AsNoTracking().Include(h => h.Submissions)
            .Where(h => h.ChildId == childId && (h.DueOn >= since || h.Status == HomeworkStatus.Submitted))
            .ToListAsync(ct);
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

    private async Task<((GlanceClassTest Test, int? SubjectId)? Next, int Ungraded)> ClassTestsAsync(int childId, DateOnly today,
        List<SubjectLevelResponse> subjectLevels, CancellationToken ct)
    {
        var next = await readiness.Upcoming(childId, today)
            .Select(k => new { k.Id, k.Title, k.SubjectId, SubjectName = k.Subject != null ? k.Subject.Name : null, k.ScheduledDate })
            .FirstOrDefaultAsync(ct);
        var ungraded = await db.Klassenarbeiten.AsNoTracking()
            .CountAsync(k => k.ChildId == childId && k.Grade == null
                && ((k.Status == KlassenarbeitStatus.Planned && k.ScheduledDate < today) || k.Status == KlassenarbeitStatus.Written), ct);
        if (next is null) return (null, ungraded);

        var ready = await readiness.ComputeAsync(childId, next.Id, ct);
        // B-748 decision 3: the expected grade is the running level of the test's subject; without either, no guess.
        var expected = subjectLevels.FirstOrDefault(l => l.SubjectId == next.SubjectId)?.Level;
        return ((new GlanceClassTest(next.Id, next.Title, next.SubjectName, next.ScheduledDate,
            next.ScheduledDate.DayNumber - today.DayNumber, ready.TotalItems, ready.SecureItems,
            expected, expected is { } grade ? OutlookOf(grade) : null, expected is null ? null : GlanceGradeSource.SubjectLevel),
            next.SubjectId), ungraded);
    }
}
