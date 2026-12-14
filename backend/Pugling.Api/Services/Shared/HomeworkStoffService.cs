using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The stuff of a homework (B-3100): a suggestion read from its text against the child's textbook, and the supervisor's
/// confirmation. Only a confirmation is stored and only it may ever count toward a target; the suggestion is computed on
/// reading, so it also stands for homework that existed before (decision 4) and never needs a backfill.
/// </summary>
public class HomeworkStoffService(PuglingDbContext db)
{
    /// <summary>The unit's number of words: the distinct vocabulary entries of its exercises (a word stands in several exercises).</summary>
    public async Task<int> WordCountAsync(int seriesUnitId, CancellationToken ct) =>
        await db.ExerciseItems.AsNoTracking().Where(i => i.Exercise!.SeriesUnitId == seriesUnitId)
            .Select(i => i.VocabularyId).Distinct().CountAsync(ct);

    /// <summary>
    /// The suggestion for each homework of <paramref name="rows"/> that has none confirmed, by homework id. A homework gets one
    /// only when its text names a unit and exactly one unit of the child's book in that subject carries that number, and a named
    /// word range lies inside the unit's word list; any doubt leaves it out (decisions 1 and 2).
    /// </summary>
    public async Task<Dictionary<int, HomeworkStoffResponse>> SuggestAsync(int childId, IReadOnlyList<Homework> rows, CancellationToken ct)
    {
        var result = new Dictionary<int, HomeworkStoffResponse>();
        var candidates = rows.Where(h => h.StoffSeriesUnitId == null && h.SubjectId != null)
            .Select(h => (Homework: h, Reading: HomeworkStoffParser.Parse(h.Text)))
            .Where(x => x.Reading != null).ToList();
        if (candidates.Count == 0) return result;

        var subjectIds = candidates.Select(c => c.Homework.SubjectId!.Value).Distinct().ToList();
        var books = await db.Textbooks.AsNoTracking()
            .Where(b => b.ChildId == childId && b.SeriesId != null && b.SubjectId != null && subjectIds.Contains(b.SubjectId.Value))
            .Select(b => new { b.SubjectId, SeriesId = b.SeriesId!.Value, b.Grade }).ToListAsync(ct);
        var seriesIds = books.Select(b => b.SeriesId).Distinct().ToList();
        var units = await db.SeriesUnits.AsNoTracking().Where(u => seriesIds.Contains(u.SeriesId))
            .Select(u => new { u.Id, u.SeriesId, u.Grade, u.Label, u.BookType }).ToListAsync(ct);
        var wordCounts = new Dictionary<int, int>();

        foreach (var (homework, reading) in candidates)
        {
            // A book that names its volume only counts for the units of that volume; "Unit 1" recurs in every volume.
            var matches = books.Where(b => b.SubjectId == homework.SubjectId)
                .SelectMany(b => units.Where(u => u.SeriesId == b.SeriesId && (b.Grade == null || u.Grade == null || u.Grade == b.Grade)))
                .Where(u => u.BookType == BookType.Textbook && HomeworkStoffParser.LabelCarries(u.Label, reading!.UnitNumber))
                .DistinctBy(u => u.Id).ToList();
            if (matches.Count != 1) continue;
            var unit = matches[0];
            if (reading!.WordFrom is { } from && reading.WordTo is { } to)
            {
                if (!wordCounts.TryGetValue(unit.Id, out var count)) wordCounts[unit.Id] = count = await WordCountAsync(unit.Id, ct);
                // A number with no anchor in the unit's word list: no suggestion at all (decision 2).
                if (to > count) continue;
                result[homework.Id] = new HomeworkStoffResponse(unit.Id, unit.Label, from, to);
            }
            else
                result[homework.Id] = new HomeworkStoffResponse(unit.Id, unit.Label, null, null);
        }
        return result;
    }

    /// <summary>The confirmed stuff of each homework of <paramref name="rows"/> that has one, by homework id.</summary>
    public async Task<Dictionary<int, HomeworkStoffResponse>> ConfirmedAsync(IReadOnlyList<Homework> rows, CancellationToken ct)
    {
        var ids = rows.Where(h => h.StoffSeriesUnitId != null).Select(h => h.StoffSeriesUnitId!.Value).Distinct().ToList();
        if (ids.Count == 0) return [];
        var labels = await db.SeriesUnits.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Label, ct);
        return rows.Where(h => h.StoffSeriesUnitId != null && labels.ContainsKey(h.StoffSeriesUnitId.Value))
            .ToDictionary(h => h.Id, h => new HomeworkStoffResponse(h.StoffSeriesUnitId!.Value, labels[h.StoffSeriesUnitId.Value],
                h.StoffWordFrom, h.StoffWordTo));
    }
}
