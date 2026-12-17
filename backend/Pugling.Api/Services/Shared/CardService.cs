using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The card collection (B-1157, stage 1): a card is won the first time a word's knowledge grade (<see cref="KnowledgeCalculator"/>)
/// reaches <see cref="GradeThreshold"/>, the rarity comes from the mistakes on the way, and the card stays. No chance decides
/// whether work counts. Won inside the unit of work that records the answer - one save, no second counter.
/// </summary>
public class CardService(PuglingDbContext db, TimeProvider time)
{
    /// <summary>The knowledge grade (percent) from which a word becomes a card.</summary>
    public const int GradeThreshold = 80;

    /// <summary>Rarity from the number of wrong answers before the card (0-1 common, 2-4 rare, 5+ epic).</summary>
    public static CardRarity RarityOf(int mistakes) => mistakes >= 5 ? CardRarity.Epic : mistakes >= 2 ? CardRarity.Rare : CardRarity.Common;

    /// <summary>
    /// Adds - unsaved - the card of <paramref name="vocabularyId"/> when its new grade reaches the threshold and the child holds no
    /// card of it yet (also none added earlier in the same unit of work).
    /// </summary>
    public async Task WinAsync(int childId, int vocabularyId, int gradeAfter, int mistakes, CancellationToken ct)
    {
        if (gradeAfter < GradeThreshold) return;
        if (db.CollectedCards.Local.Any(c => c.ChildId == childId && c.VocabularyId == vocabularyId)
            || await db.CollectedCards.AnyAsync(c => c.ChildId == childId && c.VocabularyId == vocabularyId, ct)) return;
        var word = await db.Vocabularies.AsNoTracking().Where(v => v.Id == vocabularyId)
            .Select(v => new { v.Word, v.Translation }).FirstOrDefaultAsync(ct);
        if (word is null) return;
        db.CollectedCards.Add(new CollectedCard
        {
            ChildId = childId,
            VocabularyId = vocabularyId,
            Word = word.Word,
            Translation = word.Translation,
            CollectedAt = time.GetUtcNow().UtcDateTime,
            Rarity = RarityOf(mistakes),
            Mistakes = mistakes,
        });
    }

    /// <summary>The album: units holding at least one card, each with "N of M" over the unit's distinct words.</summary>
    public async Task<CardAlbum> AlbumAsync(int childId, CancellationToken ct)
    {
        var cards = await db.CollectedCards.AsNoTracking().Where(c => c.ChildId == childId && c.VocabularyId != null)
            .OrderBy(c => c.CollectedAt).ThenBy(c => c.Id).ToListAsync(ct);
        var cardWords = cards.Select(c => c.VocabularyId!.Value).ToHashSet();
        // The words of every unit a card sits in: exercise items by the exercise's unit.
        var placed = await db.ExerciseItems.AsNoTracking()
            .Where(i => cardWords.Contains(i.VocabularyId))
            .Select(i => i.Exercise!.SeriesUnitId).Distinct().ToListAsync(ct);
        var unitWords = await db.ExerciseItems.AsNoTracking().Where(i => placed.Contains(i.Exercise!.SeriesUnitId))
            .Select(i => new { Unit = i.Exercise!.SeriesUnitId, i.VocabularyId }).Distinct().ToListAsync(ct);
        var labels = await db.SeriesUnits.AsNoTracking().Where(u => placed.Contains(u.Id))
            .Select(u => new { u.Id, u.Label, u.OrderIndex }).ToListAsync(ct);
        var units = new List<AlbumUnit>();
        foreach (var u in labels.OrderBy(u => u.OrderIndex).ThenBy(u => u.Id))
        {
            var words = unitWords.Where(w => w.Unit == u.Id).Select(w => w.VocabularyId).ToHashSet();
            var here = cards.Where(c => words.Contains(c.VocabularyId!.Value))
                .Select(c => new CollectedCardView(c.Id, c.Word, c.Translation, c.Rarity, c.CollectedAt, c.Mistakes)).ToList();
            units.Add(new AlbumUnit(u.Id, u.Label, here.Count, words.Count, here));
        }
        return new CardAlbum(cards.Count, units);
    }
}
