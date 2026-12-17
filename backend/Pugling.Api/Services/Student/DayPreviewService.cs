using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The preview of the child's next school day (B-1447): per timetable entry of tomorrow's weekday the subject and the topic -
/// the school's own (WebUntis, B-1445) first, else the current unit of the child's book in that subject. A suggestion only
/// (decision 2): reading it books nothing, plans nothing and owes nothing.
/// </summary>
public class DayPreviewService(PuglingDbContext db, LearningDay learningDay)
{
    /// <summary>Tomorrow's lessons of the child, by time text and subject name.</summary>
    public Task<DayPreviewResponse> TomorrowAsync(int childId, CancellationToken ct) =>
        ForDayAsync(childId, learningDay.Today.AddDays(1), ct);

    /// <summary>
    /// Today's lessons (B-2301): the morning reminder of the warm-up. It is the same reading as the evening before, not a stored
    /// copy of it - a homework handed in since drops out by itself, and nothing is written when the child merely looks.
    /// </summary>
    public Task<DayPreviewResponse> TodayAsync(int childId, CancellationToken ct) => ForDayAsync(childId, learningDay.Today, ct);

    private async Task<DayPreviewResponse> ForDayAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var entries = await db.TimetableEntries.AsNoTracking()
            .Where(t => t.ChildId == childId && t.DayOfWeek == day.DayOfWeek)
            .Select(t => new { t.SubjectId, SubjectName = t.Subject!.Name, t.TimeOfDay, t.Topic, t.CreatedAt })
            .ToListAsync(ct);
        // The school's text belongs to one dated lesson of the import's window: it is tomorrow's topic only when that window held
        // tomorrow. An older one (no import since) would show last week's lesson as tomorrow's and hide the book's current unit.
        var freshFrom = day.AddDays(-(SchoolTimetableService.ImportDays - 1));
        var subjectIds = entries.Select(e => e.SubjectId).Distinct().ToList();
        // The hand-kept topic: the current unit of the child's book in the subject; of two books the older one with a unit wins.
        var units = (await db.Textbooks.AsNoTracking()
                .Where(b => b.ChildId == childId && b.SubjectId != null && subjectIds.Contains(b.SubjectId.Value) && b.CurrentUnitId != null)
                .OrderBy(b => b.Id)
                .Select(b => new { SubjectId = b.SubjectId!.Value, UnitId = b.CurrentUnitId!.Value, b.CurrentUnit!.Label, b.CurrentUnit.Topics })
                .ToListAsync(ct))
            .GroupBy(u => u.SubjectId)
            .ToDictionary(g => g.Key, g => g.First());

        // B-2300: a subject whose homework is still open (nothing handed in, or given back) and not overdue gets a warm-up: the first
        // exercise of the current unit. The penalty of B-760 stays as it is - this books nothing (B-1448 decision 1).
        var today = learningDay.Today;
        var openHomework = (await db.Homeworks.AsNoTracking()
                .Where(h => h.ChildId == childId && h.SubjectId != null && subjectIds.Contains(h.SubjectId.Value)
                    && h.DueOn >= today && (h.Status == HomeworkStatus.Open || h.Status == HomeworkStatus.Rework))
                .OrderBy(h => h.DueOn).ThenBy(h => h.Id)
                .Select(h => new { SubjectId = h.SubjectId!.Value, h.Id })
                .ToListAsync(ct))
            .GroupBy(h => h.SubjectId).ToDictionary(g => g.Key, g => g.First().Id);
        var unitIds = units.Values.Select(u => u.UnitId).ToList();
        var firstExercises = (await db.Exercises.AsNoTracking()
                .Where(e => unitIds.Contains(e.SeriesUnitId))
                .OrderBy(e => e.OrderIndex).ThenBy(e => e.Id)
                .Select(e => new { e.SeriesUnitId, e.Id, e.Title })
                .ToListAsync(ct))
            .GroupBy(e => e.SeriesUnitId).ToDictionary(g => g.Key, g => g.First());
        DayPreviewPrepResponse? PrepFor(int subjectId) =>
            openHomework.TryGetValue(subjectId, out var homeworkId) && units.TryGetValue(subjectId, out var unit)
                && firstExercises.TryGetValue(unit.UnitId, out var exercise)
                ? new DayPreviewPrepResponse(exercise.Id, exercise.Title, homeworkId) : null;

        var lessons = entries
            .OrderBy(e => LessonOrder.Key(e.TimeOfDay)).ThenBy(e => e.SubjectName, StringComparer.CurrentCultureIgnoreCase)
            .Select(e =>
            {
                if (!string.IsNullOrWhiteSpace(e.Topic) && learningDay.DayOf(e.CreatedAt) >= freshFrom)
                    return new DayPreviewLessonResponse(e.SubjectId, e.SubjectName, e.TimeOfDay, e.Topic, DayPreviewTopicSource.School,
                        null, null, [], PrepFor(e.SubjectId));
                return units.TryGetValue(e.SubjectId, out var unit)
                    ? new DayPreviewLessonResponse(e.SubjectId, e.SubjectName, e.TimeOfDay, unit.Label, DayPreviewTopicSource.Unit,
                        unit.UnitId, unit.Label, unit.Topics, PrepFor(e.SubjectId))
                    : new DayPreviewLessonResponse(e.SubjectId, e.SubjectName, e.TimeOfDay, null, DayPreviewTopicSource.None,
                        null, null, []);
            })
            .ToList();
        await RememberPrepAsync(childId, day, lessons, ct);
        return new DayPreviewResponse(day, lessons);
    }

    // B-2301: opening the preview remembers the warm-ups for the day they are meant for, so that day's queue can offer them.
    // Idempotent: the unique key is the guarantee, a parallel open that lost the race simply finds the row there.
    private async Task RememberPrepAsync(int childId, DateOnly day, List<DayPreviewLessonResponse> lessons, CancellationToken ct)
    {
        var preps = lessons.Where(l => l.Prep is not null).Select(l => l.Prep!).DistinctBy(p => p.ExerciseId).ToList();
        if (preps.Count == 0) return;
        var known = await db.PrepReminders.Where(r => r.ChildId == childId && r.Day == day).Select(r => r.ExerciseId).ToListAsync(ct);
        var fresh = preps.Where(p => !known.Contains(p.ExerciseId)).ToList();
        if (fresh.Count == 0) return;
        foreach (var p in fresh)
            db.PrepReminders.Add(new PrepReminder { ChildId = childId, Day = day, ExerciseId = p.ExerciseId, HomeworkId = p.HomeworkId });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            foreach (var e in db.ChangeTracker.Entries<PrepReminder>().ToList()) e.State = EntityState.Detached;
        }
    }
}
