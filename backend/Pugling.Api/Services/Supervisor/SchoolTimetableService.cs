using System.Globalization;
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

    /// <summary>The longest file text taken: a school year's timetable is a few kilobytes, so half a megabyte is generous.</summary>
    public const int MaxFileLength = 512_000;

    /// <summary>The longest topic kept; the column's convention length.</summary>
    private const int MaxTopicLength = 200;

    /// <summary>
    /// Reads the next <see cref="ImportDays"/> days of the child's timetable and writes one entry per weekday and matched
    /// subject. A lesson whose subject matches no Pugling subject (short name first, then long name, case ignored - <see cref="SchoolHomeworkService.SubjectIdFor"/>) is reported, not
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
            var subjectId = SchoolHomeworkService.SubjectIdFor(lesson.Subject,
                lesson.SubjectLong is { } longName ? [longName] : [], subjects);
            if (subjectId is null)
            {
                unmatched.Add(lesson.SubjectLong ?? lesson.Subject);
                continue;
            }
            var key = (lesson.Day.DayOfWeek, subjectId.Value);
            // Of two lessons of one subject on one weekday, the first with a text gives the topic.
            if (!slots.TryGetValue(key, out var topic) || topic is null) slots[key] = Truncate(lesson.Text);
        }

        return await ApplyAsync(childId, TimetableSource.WebUntis,
            slots.ToDictionary(x => x.Key, x => (Time: (string?)null, Topic: x.Value)), seenDays, [.. unmatched], ct);
    }

    /// <summary>
    /// Reads the child's timetable from an iCalendar file (B-1446) and writes one entry per weekday and matched subject, marked
    /// <c>File</c>. A repeated import replaces only the file's entries on the weekdays the file shows lessons on; entries made by
    /// hand or taken from WebUntis stay. An unreadable file changes nothing and is refused with the line; subjects that match
    /// no Pugling subject are listed, not guessed.
    /// </summary>
    public async Task<SchoolHomeworkService.Outcome<TimetableImportResponse>> ImportFileAsync(int childId, string ics, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(ics) || ics.Length > MaxFileLength)
            return new(null, ApiErrors.ValidationError, $"The file must hold text of at most {MaxFileLength} characters.");
        var parsed = IcsTimetableParser.Parse(ics, learningDay.LocalTimeOf);
        if (parsed.Lessons is not { } lessons)
            return new(null, ApiErrors.ValidationError, $"Line {parsed.Line}: {parsed.Error}");
        var subjects = await school.SubjectIdsByNameAsync(ct);
        var slots = new Dictionary<(DayOfWeek Day, int SubjectId), (string? Time, string? Topic)>();
        var unmatched = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lesson in lessons.OrderBy(l => l.Start ?? TimeOnly.MaxValue))
        {
            // "Englisch" first; an export often writes "Englisch - Raum 12" or "E, Müller": the part before the first separator is tried too.
            var subjectId = SchoolHomeworkService.SubjectIdFor(lesson.Subject, [BeforeSeparator(lesson.Subject)], subjects);
            if (subjectId is null)
            {
                unmatched.Add(lesson.Subject);
                continue;
            }
            // Of two lessons of one subject on one weekday, the earlier one gives the time.
            slots.TryAdd((lesson.Day, subjectId.Value), (lesson.Start?.ToString("HH:mm", CultureInfo.InvariantCulture), null));
        }
        return await ApplyAsync(childId, TimetableSource.File, slots, lessons.Select(l => l.Day).ToHashSet(), [.. unmatched], ct);
    }

    private static string BeforeSeparator(string subject)
    {
        var cut = subject.IndexOfAny([',', '-', ':', '(']);
        return cut > 0 ? subject[..cut].Trim() : subject;
    }

    // The shared write of every import: replaces the entries of `source` on the seen weekdays, keeps all others (a slot that
    // another source holds is not entered twice).
    private async Task<SchoolHomeworkService.Outcome<TimetableImportResponse>> ApplyAsync(int childId, TimetableSource source,
        Dictionary<(DayOfWeek Day, int SubjectId), (string? Time, string? Topic)> slots, HashSet<DayOfWeek> seenDays,
        IReadOnlyList<string> unmatched, CancellationToken ct)
    {
        var existing = await db.TimetableEntries.Where(t => t.ChildId == childId).ToListAsync(ct);
        var replaced = existing.Where(t => t.Source == source && seenDays.Contains(t.DayOfWeek)).ToList();
        db.TimetableEntries.RemoveRange(replaced);
        var kept = existing.Except(replaced).Select(t => (t.DayOfWeek, t.SubjectId)).ToHashSet();
        foreach (var ((day, subjectId), (time, topic)) in slots.Where(s => !kept.Contains(s.Key)))
            db.TimetableEntries.Add(new TimetableEntry
            {
                ChildId = childId,
                SubjectId = subjectId,
                DayOfWeek = day,
                Source = source,
                TimeOfDay = time,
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
        // Within a weekday the school day's order (B-3500); the stable sort keeps the subject-name order for equal times.
        entries = [.. entries.OrderBy(t => t.DayOfWeek).ThenBy(t => LessonOrder.Key(t.TimeOfDay))];
        return new(new TimetableImportResponse([.. entries.Select(Map)], unmatched));
    }

    /// <summary>The contract form of an entry; the subject must be loaded.</summary>
    public static EntryResponse Map(TimetableEntry t) =>
        new(t.Id, t.ChildId, t.SubjectId, t.Subject!.Name, t.DayOfWeek, t.TimeOfDay, t.Source, t.Topic);

    private static string? Truncate(string? text) => text is { Length: > MaxTopicLength } ? text[..MaxTopicLength] : text;
}
