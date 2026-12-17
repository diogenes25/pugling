using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The signal behind the father's applause (B-5206): was the last learning day before today a day with at least one duty - a
/// task of an enforced plan the supervisor did not strike - and were all of them met? It holds no state: the client remembers the
/// day it applauded, so opening the app twice does not clap twice. A day without a duty, or without an enforced plan, is no
/// applause. Never an account effect.
/// </summary>
public class DayPraiseService(PuglingDbContext db, LearningDay learningDay, DutyCalendar calendar, PositionProgressService progress)
{
    /// <summary>The last duty day before today with its verdict, or <c>null</c> when that day owed nothing to applaud.</summary>
    public async Task<DayPraiseResponse?> GetAsync(int childId, CancellationToken ct)
    {
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        DateOnly? last = null;
        for (var d = learningDay.Today.AddDays(-1); d >= learningDay.Today.AddDays(-14); d = d.AddDays(-1))
            if (dutyDays.IsDutyDay(d)) { last = d; break; }
        if (last is not { } day) return null;

        var tasks = await db.DailyTasks.AsNoTracking()
            .Include(t => t.PlanPosition).ThenInclude(p => p!.StudyPlan)
            // The goal rule reads the position's exercise (check mode, prerequisites), as the settlement does.
            .Include(t => t.PlanPosition).ThenInclude(p => p!.Exercise).ThenInclude(e => e!.Prerequisites)
            .Where(t => t.DailyPlan!.ChildId == childId && t.DailyPlan.Day == day && t.DailyPlan.Mode == PlannerMode.Enforced
                && t.StruckAt == null)
            .ToListAsync(ct);
        if (tasks.Count == 0) return null;
        foreach (var t in tasks.Where(t => t.DoneAt == null))
        {
            // A task whose position is gone can no longer be met: no applause for that day.
            if (t.PlanPosition is not { StudyPlan: { } plan } pos || !await progress.IsTaskMetAsync(pos, plan, day, ct))
                return new DayPraiseResponse(day, false);
        }
        return new DayPraiseResponse(day, true);
    }
}
