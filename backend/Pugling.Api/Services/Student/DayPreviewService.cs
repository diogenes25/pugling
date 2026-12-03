using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The preview of the child's next school day (B-1447): per timetable entry of tomorrow's weekday the subject and the topic -
/// the school's own (WebUntis, B-1445) first, else the current unit of the child's book in that subject. A suggestion only
/// (decision 2): reading it books nothing, plans nothing and owes nothing.
/// </summary>
public class DayPreviewService(PuglingDbContext db, LearningDay learningDay)
{
    /// <summary>Tomorrow's lessons of the child, by time text and subject name.</summary>
    public async Task<DayPreviewResponse> TomorrowAsync(int childId, CancellationToken ct)
    {
        var day = learningDay.Today.AddDays(1);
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

        var lessons = entries
            .OrderBy(e => e.TimeOfDay ?? "").ThenBy(e => e.SubjectName, StringComparer.CurrentCultureIgnoreCase)
            .Select(e =>
            {
                if (!string.IsNullOrWhiteSpace(e.Topic) && learningDay.DayOf(e.CreatedAt) >= freshFrom)
                    return new DayPreviewLessonResponse(e.SubjectId, e.SubjectName, e.TimeOfDay, e.Topic, DayPreviewTopicSource.School,
                        null, null, []);
                return units.TryGetValue(e.SubjectId, out var unit)
                    ? new DayPreviewLessonResponse(e.SubjectId, e.SubjectName, e.TimeOfDay, unit.Label, DayPreviewTopicSource.Unit,
                        unit.UnitId, unit.Label, unit.Topics)
                    : new DayPreviewLessonResponse(e.SubjectId, e.SubjectName, e.TimeOfDay, null, DayPreviewTopicSource.None,
                        null, null, []);
            })
            .ToList();
        return new DayPreviewResponse(day, lessons);
    }
}
