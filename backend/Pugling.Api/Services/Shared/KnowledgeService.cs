using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Reads the knowledge grade (<see cref="KnowledgeCalculator"/>, B-1158) of a child's words from the answer history. The grade
/// is computed, not stored: one grouped read of the history and of the item states for all words asked for, never one per word.
/// </summary>
public class KnowledgeService(PuglingDbContext db, TimeProvider time)
{
    /// <summary>
    /// The end of the child's rows from before B-732 (no box on the row): the first instant with a boxed row. A child without
    /// any boxed row has no old rows to explain, so <see cref="DateTime.MinValue"/> - unlike the daily evaluation, which reads
    /// "no boxed row yet" as "all old": here a new child's first typed answer that did not count (an eased learn-card recall)
    /// would then count as a legacy answer and lift a word nobody knows.
    /// </summary>
    internal static async Task<DateTime> LegacyUntilAsync(PuglingDbContext db, int childId, CancellationToken ct) =>
        await db.ItemReviewEvents.AsNoTracking().Where(e => e.ChildId == childId && e.BoxBefore != null)
            .MinAsync(e => (DateTime?)e.At, ct) ?? DateTime.MinValue;

    /// <summary>
    /// The knowledge grade per store word, decayed by the pause since the word's last counted answer. A word without any history
    /// is 0. The pause is read from the word's most recently answered item - a word may sit in several exercises.
    /// </summary>
    public async Task<Dictionary<int, int>> GradesAsync(int childId, IReadOnlyCollection<int> vocabularyIds, CancellationToken ct)
    {
        var grades = new Dictionary<int, int>();
        if (vocabularyIds.Count == 0) return grades;
        var now = time.GetUtcNow().UtcDateTime;

        var legacyUntil = await LegacyUntilAsync(db, childId, ct);
        var events = await db.ItemReviewEvents.AsNoTracking()
            .Where(e => e.ChildId == childId && vocabularyIds.Contains(e.VocabularyId))
            .OrderBy(e => e.At).ThenBy(e => e.Id)
            .ToListAsync(ct);
        var states = await db.ItemProgress.AsNoTracking()
            .Where(p => p.ChildId == childId && vocabularyIds.Contains(p.VocabularyId) && p.LastAnswerAt != null)
            .Select(p => new { p.VocabularyId, p.Box, LastAnswerAt = p.LastAnswerAt!.Value })
            .ToListAsync(ct);
        var latest = states.GroupBy(s => s.VocabularyId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.LastAnswerAt).First());

        foreach (var byWord in events.GroupBy(e => e.VocabularyId))
        {
            var grade = KnowledgeCalculator.Grade(byWord.Select(e => KnowledgeCalculator.AnswerOf(e, legacyUntil)).ToList());
            if (latest.TryGetValue(byWord.Key, out var s)) grade = KnowledgeCalculator.Decayed(grade, s.Box, s.LastAnswerAt, now);
            grades[byWord.Key] = grade;
        }
        return grades;
    }
}
