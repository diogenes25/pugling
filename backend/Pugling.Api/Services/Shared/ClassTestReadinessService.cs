using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The measure of one class test's bundle, without the mock-exam flag of the contract (B-1791): that flag is the mock exam's
/// rule, so this shared rule does not carry a value for it - a <c>false</c> here would read as "nothing to ask" where
/// "not computed" is meant. The child's endpoint adds it through <see cref="ToResponse"/>.
/// </summary>
public record ClassTestReadiness(int ClassTestId, int ExerciseCount, int VocabularyExerciseCount,
    int? TotalItems, int? SecureItems, int WeakBelowPercent)
{
    /// <summary>The contract form, with the answer of the mock exam's own candidate rule.</summary>
    public ClassTestReadinessResponse ToResponse(bool hasCheckableCards) => new(ClassTestId, ExerciseCount,
        VocabularyExerciseCount, TotalItems, SecureItems, WeakBelowPercent, hasCheckableCards);
}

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
    public async Task<ClassTestReadiness> ComputeAsync(int childId, int classTestId, CancellationToken ct)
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

        return new ClassTestReadiness(classTestId, exerciseTypes.Count, vocabIds.Count,
            total == 0 ? null : total, total == 0 ? null : secure, ItemProgress.WeakBelowPercent);
    }
}
