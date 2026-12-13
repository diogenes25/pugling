using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// How sure a child already is in the vocabulary of a class test's bundle (B-751). One rule for the child's countdown and
/// the supervisor's at-a-glance view: two copies would let the two screens disagree about the same test.
/// </summary>
public class ClassTestReadinessService(PuglingDbContext db, ExerciseTypeRegistry types)
{
    /// <summary>
    /// The child's upcoming class tests, earliest first: planned ones dated <paramref name="today"/> or later. Cancelled,
    /// written and overdue tests are not upcoming. The child's countdown and the supervisor's glance read this one rule.
    /// </summary>
    public IQueryable<Klassenarbeit> Upcoming(int childId, DateOnly today) =>
        db.Klassenarbeiten.AsNoTracking()
            .Where(k => k.ChildId == childId && k.Status == KlassenarbeitStatus.Planned && k.ScheduledDate >= today)
            .OrderBy(k => k.ScheduledDate).ThenBy(k => k.Id);

    /// <summary>
    /// Of all distinct words of the bundle (practised or not), how many are not weak. The caller has checked that the
    /// class test belongs to the child. A bundle without vocabulary has no measure (both counts null).
    /// </summary>
    public async Task<ClassTestReadinessResponse> ComputeAsync(int childId, int classTestId, CancellationToken ct)
    {
        var exerciseIds = await ClassTestBundle.ExerciseIdsAsync(db, [classTestId], ct);
        var exerciseTypes = await db.Exercises.AsNoTracking()
            .Where(e => exerciseIds.Contains(e.Id))
            .Select(e => new { e.Id, e.Type })
            .ToListAsync(ct);
        // Only types whose items live in the item table carry a mastery (ItemProgress); for the others nothing is estimated.
        var vocabIds = exerciseTypes
            .Where(e => types.ByKey(e.Type)?.StoreResolution == StoreResolution.ItemTable)
            .Select(e => e.Id).ToList();

        // The card says "x of y words": a store word in two bundle exercises is one word (B-945). It is secure when its
        // average mastery over its bundle items reaches the weak threshold, and an unpractised item
        // has no progress row and counts as 0, so it pulls the word down instead of vanishing.
        var items = await db.ExerciseItems.AsNoTracking()
            .Where(i => vocabIds.Contains(i.ExerciseId))
            .Select(i => new { i.Id, i.VocabularyId })
            .ToListAsync(ct);
        var itemIds = items.Select(i => i.Id).ToList();
        var mastery = await db.ItemProgress.AsNoTracking()
            .Where(p => p.ChildId == childId && itemIds.Contains(p.ItemId))
            .ToDictionaryAsync(p => p.ItemId, p => p.MasteryPercent, ct);
        var words = items.GroupBy(i => i.VocabularyId)
            .Select(g => g.Average(i => mastery.GetValueOrDefault(i.Id)))
            .ToList();
        var total = words.Count;
        var secure = words.Count(avg => avg >= ItemProgress.WeakBelowPercent);

        // Whether a mock exam could ask anything is the mock exam's rule (ProbeService); the child's readiness endpoint
        // fills it in, the supervisor's glance does not read it (B-1754).
        return new ClassTestReadinessResponse(classTestId, exerciseTypes.Count, vocabIds.Count,
            total == 0 ? null : total, total == 0 ? null : secure, ItemProgress.WeakBelowPercent, HasCheckableCards: false);
    }
}
