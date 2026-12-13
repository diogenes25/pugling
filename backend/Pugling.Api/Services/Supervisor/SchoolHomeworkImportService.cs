using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// Takes a child's school homework from WebUntis over into Pugling homework (B-1260): one homework per subject, due today,
/// holding every entry of that subject not taken over before. The child confirms it with "Ja, erledigt", which finishes it
/// without a photo, a review or coins (B-761 decision 9); no confirmation by the end of the day still costs the penalty.
/// Each WebUntis entry is taken over once (<see cref="SchoolHomeworkImport"/>), so a late entry
/// arrives with the next day's import and nothing comes twice.
/// </summary>
public class SchoolHomeworkImportService(PuglingDbContext db, SchoolHomeworkService school, HomeworkService homework,
    LearningDay learningDay, TimeProvider time)
{
    /// <summary>Result of an import: the created homework, or the fetch's error with its detail.</summary>
    public record Outcome(SchoolHomeworkImportResponse? Value, ApiError? Error = null, string? Detail = null);

    /// <summary>
    /// Fetches the child's homework and creates the day's homework from what is new: not ticked off in WebUntis nor by
    /// the supervisor, set by today and still to be done after today. An entry due today is left out - it was handed in at school this morning, a
    /// "yes" this afternoon would confirm nothing.
    /// </summary>
    public async Task<Outcome> ImportAsync(int childId, CancellationToken ct)
    {
        var fetched = await school.FetchAsync(childId, null, null, ct);
        if (fetched.Error is { } error) return new Outcome(null, error, fetched.Detail);

        var today = learningDay.Today;
        var candidates = fetched.Value!.Where(h => !h.Completed && h.CheckedAt is null && h.AssignedOn <= today && h.DueOn > today).ToList();
        if (candidates.Count == 0) return new Outcome(new SchoolHomeworkImportResponse(0, []));
        var ids = candidates.Select(h => h.Id).ToList();

        // Taken after the fetch, never across it, and before anything the save relies on is read (B-1780): a subject the
        // supervisor deletes in between would otherwise meet the insert's foreign key, and the catch below would report
        // "nothing new" for a run that dropped its entries.
        await using var writeLock = await db.Database.BeginTransactionAsync(ct);
        var known = await db.SchoolHomeworkImports.AsNoTracking()
            .Where(i => i.ChildId == childId && ids.Contains(i.WebUntisId)).Select(i => i.WebUntisId).ToListAsync(ct);
        var fresh = candidates.Where(h => !known.Contains(h.Id)).ToList();
        if (fresh.Count == 0) return new Outcome(new SchoolHomeworkImportResponse(0, []));

        // The fetch matched subjects before the lock; one deleted since then counts as no match, like an entry no subject fits.
        var matched = fresh.Where(h => h.SubjectId is not null).Select(h => h.SubjectId!.Value).Distinct().ToList();
        var standing = (await db.Subjects.AsNoTracking().Where(s => matched.Contains(s.Id)).Select(s => s.Id).ToListAsync(ct)).ToHashSet();

        var now = time.GetUtcNow().UtcDateTime;
        var created = new List<Homework>();
        foreach (var subject in fresh.GroupBy(h => h.Subject.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            var entries = subject.OrderBy(h => h.DueOn).ThenBy(h => h.Id).ToList();
            var subjectId = entries.Select(h => h.SubjectId).FirstOrDefault(id => id is { } s && standing.Contains(s));
            var row = new Homework
            {
                ChildId = childId,
                SubjectId = subjectId,
                Text = Compose(subject.Key, subjectId is null, entries),
                DueOn = today,
                CreatedAt = now,
            };
            db.Homeworks.Add(row);
            created.Add(row);
            foreach (var entry in entries)
                db.SchoolHomeworkImports.Add(new SchoolHomeworkImport
                {
                    ChildId = childId,
                    WebUntisId = entry.Id,
                    Homework = row,
                    ImportedAt = now,
                });
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await writeLock.CommitAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 1555 or 787 })
        {
            // Second net: under the lock a parallel import (timer and manual call) already sees the entries as taken over,
            // but should the unique index still refuse them, its homework stands and this run adds nothing. A 787 is the child
            // deleted meanwhile. Any other refusal is a bug and must not read as "nothing new".
            db.ChangeTracker.Clear();
            return new Outcome(new SchoolHomeworkImportResponse(0, []));
        }

        var createdIds = created.Select(h => h.Id).ToHashSet();
        var list = await homework.ListAsync(childId, null, ct);
        return new Outcome(new SchoolHomeworkImportResponse(fresh.Count, [.. list.Where(h => createdIds.Contains(h.Id)).OrderBy(h => h.Id)]));
    }

    /// <summary>
    /// The homework's text: one line per WebUntis entry with its due day, so the child sees what is to be done for when. The
    /// subject's name leads only when no Pugling subject matched - otherwise the homework carries the subject itself.
    /// </summary>
    private static string Compose(string subject, bool namesSubject, List<SchoolHomeworkResponse> entries)
    {
        var lines = entries.Select(h =>
        {
            var remark = string.IsNullOrWhiteSpace(h.Remark) ? "" : $" ({h.Remark.Trim()})";
            return $"{h.Text.Trim()}{remark} – fällig {h.DueOn.Day:00}.{h.DueOn.Month:00}.";
        });
        var text = (namesSubject && subject.Length > 0 ? subject + ":\n" : "") + string.Join("\n", lines);
        return text.Length <= HomeworkService.MaxTextLength
            ? text
            : HomeworkService.Truncate(text, HomeworkService.MaxTextLength - 1) + "…";
    }
}
