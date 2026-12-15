using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The child's standing against the stuff taught so far (B-3101): per vocabulary subject how many of the words the supervisor
/// confirmed as taught are secure. One rule for "secure" with the class-test readiness (<see cref="ItemProgress.WeakBelowPercent"/>),
/// so the two numbers cannot disagree about the same word; the hit rate stays a separate figure beside it.
/// </summary>
public class TargetStatusService(PuglingDbContext db, ExerciseTypeRegistry types, ClassTestReadinessService classTests,
    DutyCalendar duty, LearningDay learningDay)
{
    /// <summary>
    /// The subjects of the child that have a confirmed assignment, with the secure count of their words. The stuff of a subject is
    /// the union of all its confirmed assignments: a unit without a word range counts the whole unit, a range counts the words
    /// with those 1-based numbers of the unit's word list (the distinct store words in exercise and item order). A suggestion
    /// that was never confirmed adds nothing.
    /// </summary>
    public async Task<IReadOnlyList<SubjectTargetResponse>> ForChildAsync(int childId, CancellationToken ct)
    {
        var assigned = await db.Homeworks.AsNoTracking()
            .Where(h => h.ChildId == childId && h.SubjectId != null && h.StoffSeriesUnitId != null)
            .Select(h => new { SubjectId = h.SubjectId!.Value, SubjectName = h.Subject!.Name, UnitId = h.StoffSeriesUnitId!.Value, h.StoffWordFrom, h.StoffWordTo })
            .ToListAsync(ct);
        if (assigned.Count == 0) return [];

        var unitIds = assigned.Select(a => a.UnitId).Distinct().ToList();
        var items = await db.ExerciseItems.AsNoTracking()
            .Where(i => unitIds.Contains(i.Exercise!.SeriesUnitId))
            .OrderBy(i => i.Exercise!.OrderIndex).ThenBy(i => i.ExerciseId).ThenBy(i => i.OrderIndex).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.VocabularyId, i.Exercise!.SeriesUnitId, ExerciseType = i.Exercise.Type })
            .ToListAsync(ct);
        // Only item-table types carry a mastery (see ClassTestReadinessService); the others hold no word of the list.
        items = [.. items.Where(i => types.ByKey(i.ExerciseType)?.StoreResolution == StoreResolution.ItemTable)];
        var itemIds = items.Select(i => i.Id).ToList();
        var mastery = await db.ItemProgress.AsNoTracking()
            .Where(p => p.ChildId == childId && itemIds.Contains(p.ItemId))
            .ToDictionaryAsync(p => p.ItemId, p => p.MasteryPercent, ct);
        // A word's mastery is the average over its items of the stuff's units; an unpractised item counts 0 and pulls it down.
        var wordsOfUnit = items.GroupBy(i => i.SeriesUnitId).ToDictionary(g => g.Key,
            g => g.GroupBy(i => i.VocabularyId).Select(w => (VocabularyId: w.Key, Mastery: w.Average(i => mastery.GetValueOrDefault(i.Id)))).ToList());

        // B-3102: the next planned class test per subject; the learning days are the child's duty days (weekday rule and pauses),
        // never the calendar - the Sunday and a pause cannot be learnt on, so counting them would shrink the daily target.
        var today = learningDay.Today;
        var nextTests = (await classTests.Upcoming(childId, today).Where(k => k.SubjectId != null)
                .Select(k => new { SubjectId = k.SubjectId!.Value, k.ScheduledDate }).ToListAsync(ct))
            .GroupBy(k => k.SubjectId).ToDictionary(g => g.Key, g => g.Min(k => k.ScheduledDate));
        var dutyDays = await duty.ForChildAsync(childId, ct);

        var result = new List<SubjectTargetResponse>();
        foreach (var subject in assigned.GroupBy(a => a.SubjectId).OrderBy(g => g.First().SubjectName))
        {
            var words = new Dictionary<int, double>();
            foreach (var a in subject)
            {
                if (!wordsOfUnit.TryGetValue(a.UnitId, out var list)) continue;
                var from = a.StoffWordFrom ?? 1;
                var to = a.StoffWordTo ?? list.Count;
                for (var n = Math.Max(1, from); n <= Math.Min(to, list.Count); n++)
                    words[list[n - 1].VocabularyId] = list[n - 1].Mastery;
            }
            // Nothing resolvable (unit without vocabulary, range beyond a shrunken list): no target, not "0 of 0".
            if (words.Count == 0) continue;
            var secure = words.Values.Count(m => m >= ItemProgress.WeakBelowPercent);
            DateOnly? testOn = nextTests.TryGetValue(subject.Key, out var d) ? d : null;
            int? daysLeft = null, dailyTarget = null;
            if (testOn is { } on)
            {
                daysLeft = Enumerable.Range(0, Math.Max(0, on.DayNumber - today.DayNumber)).Count(i => dutyDays.IsDutyDay(today.AddDays(i)));
                if (daysLeft > 0) dailyTarget = (int)Math.Ceiling((words.Count - secure) / (double)daysLeft.Value);
            }
            result.Add(new SubjectTargetResponse(subject.Key, subject.First().SubjectName, words.Count, secure,
                ItemProgress.WeakBelowPercent, testOn, daysLeft, dailyTarget));
        }
        return result;
    }
}
