using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// Takes a child's timetable over from WebUntis into the weekly <see cref="TimetableEntry"/> pattern (B-1445). The planner
/// and every other reader already read that pattern, so an imported lesson works like one entered by hand. An import
/// replaces only the entries of its own source and only on the weekdays the fetched week shows lessons on: what the supervisor
/// entered stays and is not entered twice, and a holiday week (no lessons at all) leaves the imported timetable standing.
/// </summary>
public class SchoolTimetableService(PuglingDbContext db, SchoolHomeworkService school, IWebUntisConnector connector,
    LearningDay learningDay)
{
    /// <summary>How many days from today one import reads - a full school week, so every weekday is seen once.</summary>
    public const int ImportDays = 7;

    /// <summary>The longest topic kept; the column's convention length.</summary>
    private const int MaxTopicLength = 200;

    /// <summary>
    /// Reads the next <see cref="ImportDays"/> days of the child's timetable and writes one entry per weekday and matched
    /// subject. A lesson whose subject matches no Pugling subject (by long or short name, case ignored) is reported, not
    /// guessed. On any failure of the fetch the timetable stays untouched; a parallel write to the same slots ends as
    /// <c>concurrency_conflict</c>, not as a half-saved timetable.
    /// </summary>
    public async Task<SchoolHomeworkService.Outcome<TimetableImportResponse>> ImportAsync(int childId, CancellationToken ct)
    {
        var from = learningDay.Today;
        var to = from.AddDays(ImportDays - 1);
        var fetched = await school.WithSchoolLoginAsync(childId,
            (login, account, token) => connector.FetchTimetableAsync(login, account.StudentId, from, to, token), ct);
        if (fetched.Error is not null) return new(null, fetched.Error, fetched.Detail);

        var lessons = fetched.Value.Result;
        // A weekday without any lesson in the fetched week (holiday, day off) says nothing about the weekly pattern.
        var seenDays = lessons.Select(l => l.Day.DayOfWeek).ToHashSet();
        var subjects = await school.SubjectIdsByNameAsync(ct);
        var slots = new Dictionary<(DayOfWeek Day, int SubjectId), string?>();
        var unmatched = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lesson in lessons.OrderBy(l => l.Day))
        {
            int? subjectId = lesson.SubjectLong is { } longName && subjects.TryGetValue(longName.Trim(), out var byLong) ? byLong
                : subjects.TryGetValue(lesson.Subject.Trim(), out var byShort) ? byShort
                : null;
            if (subjectId is null)
            {
                unmatched.Add(lesson.SubjectLong ?? lesson.Subject);
                continue;
            }
            var key = (lesson.Day.DayOfWeek, subjectId.Value);
            // Of two lessons of one subject on one weekday, the first with a text gives the topic.
            if (!slots.TryGetValue(key, out var topic) || topic is null) slots[key] = Truncate(lesson.Text);
        }

        var existing = await db.TimetableEntries.Where(t => t.ChildId == childId).ToListAsync(ct);
        var replaced = existing.Where(t => t.Source == TimetableSource.WebUntis && seenDays.Contains(t.DayOfWeek)).ToList();
        db.TimetableEntries.RemoveRange(replaced);
        var kept = existing.Except(replaced).Select(t => (t.DayOfWeek, t.SubjectId)).ToHashSet();
        foreach (var ((day, subjectId), topic) in slots.Where(s => !kept.Contains(s.Key)))
            db.TimetableEntries.Add(new TimetableEntry
            {
                ChildId = childId,
                SubjectId = subjectId,
                DayOfWeek = day,
                Source = TimetableSource.WebUntis,
                Topic = topic,
            });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A second import or a hand entry wrote the same slots in between (unique child/subject/weekday, or a row
            // already removed): nothing of this import is saved, the supervisor imports again.
            return new(null, ApiErrors.ConcurrencyConflict, "The timetable changed while importing; please import again.");
        }

        var entries = await db.TimetableEntries.AsNoTracking().Include(t => t.Subject)
            .Where(t => t.ChildId == childId)
            .OrderBy(t => t.DayOfWeek).ThenBy(t => t.Subject!.Name)
            .ToListAsync(ct);
        return new(new TimetableImportResponse([.. entries.Select(Map)], [.. unmatched]));
    }

    /// <summary>The contract form of an entry; the subject must be loaded.</summary>
    public static EntryResponse Map(TimetableEntry t) =>
        new(t.Id, t.ChildId, t.SubjectId, t.Subject!.Name, t.DayOfWeek, t.TimeOfDay, t.Source, t.Topic);

    private static string? Truncate(string? text) => text is { Length: > MaxTopicLength } ? text[..MaxTopicLength] : text;
}
