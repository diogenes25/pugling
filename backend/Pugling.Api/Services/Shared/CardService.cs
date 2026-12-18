using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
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

    /// <summary>Coins of the one-off bonus for a completed album page.</summary>
    public const int SetBonusCoins = 25;

    /// <summary>
    /// The fewest distinct words an album page needs to count as a set. Without it a unit trimmed to one or two words (the
    /// creator edits units) would pay out for a single card.
    /// </summary>
    public const int MinSetSize = 5;

    /// <summary>One card in this many is shiny.</summary>
    public const int ShinyOneIn = 10;

    /// <summary>
    /// Whether the card of <paramref name="vocabularyId"/> is shiny for <paramref name="childId"/>. The only chance in the
    /// collection, and a fixed one: a stable mix of the two ids, so the same word is always (not) shiny for the same child -
    /// it cannot be re-rolled by repeating anything, and it never decides whether work counts (shiny is cosmetic).
    /// </summary>
    public static bool IsShiny(int childId, int vocabularyId)
    {
        unchecked
        {
            // FNV-1a over the eight id bytes; string.GetHashCode would differ per process.
            var h = 2166136261u;
            foreach (var v in new[] { childId, vocabularyId })
                for (var shift = 0; shift < 32; shift += 8)
                    h = (h ^ (uint)((v >> shift) & 0xFF)) * 16777619u;
            return h % ShinyOneIn == 0;
        }
    }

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
            IsShiny = IsShiny(childId, vocabularyId),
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
        var claimed = (await db.CardSetBonuses.AsNoTracking().Where(b => b.ChildId == childId)
            .Select(b => b.SeriesUnitId).ToListAsync(ct)).ToHashSet();
        var units = new List<AlbumUnit>();
        foreach (var u in labels.OrderBy(u => u.OrderIndex).ThenBy(u => u.Id))
        {
            var words = unitWords.Where(w => w.Unit == u.Id).Select(w => w.VocabularyId).ToHashSet();
            var here = cards.Where(c => words.Contains(c.VocabularyId!.Value))
                .Select(c => new CollectedCardView(c.Id, c.Word, c.Translation, c.Rarity, c.CollectedAt, c.Mistakes, c.IsShiny)).ToList();
            var complete = words.Count >= MinSetSize && here.Count >= words.Count;
            units.Add(new AlbumUnit(u.Id, u.Label, here.Count, words.Count, here, complete,
                complete ? SetBonusCoins : 0, claimed.Contains(u.Id)));
        }
        return new CardAlbum(cards.Count, units);
    }

    /// <summary>Outcome of claiming a set bonus: the booking, or the error to answer with.</summary>
    public record ClaimOutcome(CardSetBonusClaimed? Value, ApiError? Error = null, string? Detail = null);

    /// <summary>
    /// Books the one-off coins of a completed album page. Two guards keep a double tap from booking twice: the unique
    /// (child, unit) row is written in the same save as the ledger entry, and the child's concurrency stamp serializes the
    /// booking against every other wallet write.
    /// </summary>
    public async Task<ClaimOutcome> ClaimSetBonusAsync(int childId, int unitId, CancellationToken ct)
    {
        // The child first: its stamp only protects what is read after it.
        var child = await db.Children.FirstAsync(c => c.Id == childId, ct);
        var page = (await AlbumAsync(childId, ct)).Units.FirstOrDefault(u => u.UnitId == unitId);
        if (page is not { Complete: true })
            return new ClaimOutcome(null, ApiErrors.CardSetIncomplete, "This album page is not complete yet.");
        if (page.BonusClaimed)
            return new ClaimOutcome(null, ApiErrors.CardSetClaimed, "The bonus of this album page was claimed already.");

        var now = time.GetUtcNow().UtcDateTime;
        db.CardSetBonuses.Add(new CardSetBonus { ChildId = childId, SeriesUnitId = unitId, Coins = SetBonusCoins, ClaimedAt = now });
        db.ChildPointsEntries.Add(new ChildPointsEntry
        {
            ChildId = childId,
            Kind = PointKind.CardSetCoins,
            Amount = SetBonusCoins,
            Reason = $"Album komplett: {page.Label}",
            CreatedAt = now,
        });
        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return new ClaimOutcome(null, ApiErrors.ConcurrencyConflict, "Your coins were changed at the same time. Please try again.");
        }
        catch (DbUpdateException)
        {
            // Only the unique (child, unit) row means "a parallel tap booked first"; any other failure surfaces as itself.
            db.ChangeTracker.Clear();
            if (!await db.CardSetBonuses.AnyAsync(b => b.ChildId == childId && b.SeriesUnitId == unitId, ct)) throw;
            return new ClaimOutcome(null, ApiErrors.CardSetClaimed, "The bonus of this album page was claimed already.");
        }
        return new ClaimOutcome(new CardSetBonusClaimed(unitId, SetBonusCoins));
    }
}
