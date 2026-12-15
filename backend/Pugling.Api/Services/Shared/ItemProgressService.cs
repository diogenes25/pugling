using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Advances the plan-spanning learning progress per (child, item) and logs every answer. Called at the
/// server-authoritative grading points (practice/test) – exclusively for vocabulary items that carry a
/// stable <see cref="ContentItem.ItemId"/>. Updates <see cref="ItemProgress"/> (box/mastery, counters,
/// last answer) and appends an <see cref="ItemReviewEvent"/> to the history. Deliberately without its
/// own <c>SaveChanges</c>: the calling controllers save bundled together with their remaining writes.
/// </summary>
public class ItemProgressService(PuglingDbContext db, TimeProvider time, CardService cards)
{
    /// <summary>Mastery in percent derived from the Leitner box (box 1 = 0% … MaxBox = 100%; as in the position report).</summary>
    private static int MasteryOf(int box) =>
        (int)Math.Round(100.0 * (Math.Clamp(box, 1, ItemProgress.MaxBox) - 1) / (ItemProgress.MaxBox - 1));

    /// <summary>
    /// Logs a graded answer for an item. If the content carries no stable item/store identity
    /// (non-vocabulary types), nothing happens. The answer history (<see cref="ItemReviewEvent"/>) is
    /// always written; the aggregated learning progress (<see cref="ItemProgress"/>: box/mastery/counters)
    /// is only advanced if the answer <paramref name="countsForMastery"/> is true – otherwise the box
    /// could be farmed up by repeating the same card within one session (anti-farming, as with the
    /// position engine). No <c>SaveChanges</c> – see class doc.
    /// <paramref name="accentSlip"/> marks a miss that practice counted half (B-624); the learning progress still records
    /// it as the miss <paramref name="wasCorrect"/> says (decision 7), the flag only tells the report why.
    /// <paramref name="partlyRight"/> marks a miss of several fields that practice counted half the same way (B-1493); the grade
    /// reads it like a slip (x3/4), the accent report does not count it.
    /// <paramref name="errorKind"/> is why a typed answer was wrong (B-732), decided by the caller where it graded the
    /// answer (<see cref="AnswerErrorClassifier"/>); <c>null</c> for a hit, a pick and a self-assessment. The box before
    /// the answer is taken here, where the box moves, so no caller can store one that differs from it.
    /// <paramref name="today"/> is the learning day the answer belongs to (the round's or test's day), stored on the history
    /// row (B-1028): a supervisor's catch-up for a past day belongs to that day, not to the moment it was entered.
    /// </summary>
    public async Task<KnowledgeJump?> RecordAsync(int childId, int exerciseId, ContentItem item, bool wasCorrect, int stageValue,
        string? givenAnswer, ItemReviewSource source, int? planPositionId, DateOnly today, bool countsForMastery,
        bool accentSlip, AnswerErrorKind? errorKind, CancellationToken ct = default, bool partlyRight = false)
    {
        if (item.ItemId is not { } itemId || item.VocabularyId is not { } vocabId) return null;

        var now = time.GetUtcNow().UtcDateTime;
        // The word's answers before this one - read before the new row joins the tracker.
        var prior = await AnswersOfWordAsync(childId, vocabId, ct);

        // The history records every answer - including ungraded repetitions (that is genuine history).
        var review = new ItemReviewEvent
        {
            ChildId = childId,
            ItemId = itemId,
            ExerciseId = exerciseId,
            VocabularyId = vocabId,
            PlanPositionId = planPositionId,
            Source = source,
            StageValue = stageValue,
            GivenAnswer = givenAnswer,
            WasCorrect = wasCorrect,
            AccentSlip = accentSlip,
            PartlyRight = partlyRight && !wasCorrect,
            ErrorKind = wasCorrect ? null : errorKind,
            Day = today,
            At = now,
        };
        db.ItemReviewEvents.Add(review);

        // The tracker first: a test submission records all its answers before saving, and with "both" two cards share
        // one item (B-472). The query alone does not see a row added earlier in the same run - a second row for the
        // same item would then break the unique index.
        var prog = db.ItemProgress.Local.FirstOrDefault(p => p.ChildId == childId && p.ItemId == itemId)
            ?? await db.ItemProgress.FirstOrDefaultAsync(p => p.ChildId == childId && p.ItemId == itemId, ct);
        // The pause the grade decays over is the word's, as the list reads it (KnowledgeService): the box and the last answer
        // of the item of this word answered most recently - not of this item alone, a word sits in several exercises.
        var latest = await db.ItemProgress.AsNoTracking()
            .Where(p => p.ChildId == childId && p.VocabularyId == vocabId && p.LastAnswerAt != null)
            .OrderByDescending(p => p.LastAnswerAt)
            .Select(p => new { p.Box, LastAnswerAt = p.LastAnswerAt!.Value })
            .FirstOrDefaultAsync(ct);
        var stoodAt = latest is null ? ((int, DateTime)?)null : (latest.Box, latest.LastAnswerAt);

        if (!countsForMastery)
        {
            var stayed = JumpOf(prior, review, stoodAt, now);
            await WinCardAsync(childId, vocabId, prior, review, stayed, ct);
            return stayed;
        }

        if (prog is null)
        {
            prog = new ItemProgress { ChildId = childId, ItemId = itemId, IntroducedAt = today };
            db.ItemProgress.Add(prog);
        }
        // Keep the denormalized references current (the item may have been reassigned to another vocabulary entry).
        prog.ExerciseId = exerciseId;
        prog.VocabularyId = vocabId;
        prog.IntroducedAt ??= today;
        review.BoxBefore = prog.Box;
        prog.SeenCount++;
        if (wasCorrect) prog.CorrectCount++;
        // Leitner step: correct → one box up (capped), wrong → back to box 1 (as in the position engine).
        prog.Box = wasCorrect ? Math.Min(ItemProgress.MaxBox, Math.Max(1, prog.Box) + 1) : 1;
        prog.MasteryPercent = MasteryOf(prog.Box);
        prog.LastAnswerAt = now;
        prog.LastCorrect = wasCorrect;
        var jump = JumpOf(prior, review, stoodAt, now);
        await WinCardAsync(childId, vocabId, prior, review, jump, ct);
        return jump;
    }

    /// <summary>B-1157: a card when the answer lifted the word's grade to the threshold; its rarity reads the mistakes so far.</summary>
    private async Task WinCardAsync(int childId, int vocabId, List<KnowledgeCalculator.Answer> prior, ItemReviewEvent review,
        KnowledgeJump jump, CancellationToken ct)
    {
        if (jump.To < CardService.GradeThreshold) return;
        var mistakes = prior.Count(a => !a.WasCorrect) + (review.WasCorrect ? 0 : 1);
        await cards.WinAsync(childId, vocabId, jump.To, mistakes, ct);
    }

    /// <summary>
    /// How the answer just recorded moved the word's knowledge grade (B-1158). The grade before is read through the decay of
    /// the pause since the item's last answer; an answer that does not move the grade leaves it exactly where it stood (decayed),
    /// so equal values mean "did not count".
    /// </summary>
    private static KnowledgeJump JumpOf(List<KnowledgeCalculator.Answer> prior, ItemReviewEvent review,
        (int Box, DateTime LastAnswerAt)? stoodAt, DateTime now)
    {
        var from = KnowledgeCalculator.Grade(prior);
        if (stoodAt is { } s) from = KnowledgeCalculator.Decayed(from, s.Box, s.LastAnswerAt, now);
        var next = KnowledgeCalculator.AnswerOf(review, DateTime.MinValue);
        if (!KnowledgeCalculator.Moves(prior, next)) return new KnowledgeJump(from, from);
        return new KnowledgeJump(from, KnowledgeCalculator.Grade([.. prior, next]));
    }

    /// <summary>
    /// The recorded answers of one word in the order they were given: the saved history plus what this unit of work added and
    /// has not saved yet (a test records all its answers before one save, and two cards may share a word).
    /// </summary>
    private async Task<List<KnowledgeCalculator.Answer>> AnswersOfWordAsync(int childId, int vocabularyId, CancellationToken ct)
    {
        var legacyUntil = await KnowledgeService.LegacyUntilAsync(db, childId, ct);
        var saved = await db.ItemReviewEvents.AsNoTracking()
            .Where(e => e.ChildId == childId && e.VocabularyId == vocabularyId)
            .OrderBy(e => e.At).ThenBy(e => e.Id)
            .ToListAsync(ct);
        var answers = saved.ConvertAll(e => KnowledgeCalculator.AnswerOf(e, legacyUntil));
        // A row not yet saved is never old: it counted exactly when its box is set.
        answers.AddRange(db.ChangeTracker.Entries<ItemReviewEvent>()
            .Where(en => en.State == EntityState.Added && en.Entity.ChildId == childId && en.Entity.VocabularyId == vocabularyId)
            .Select(en => KnowledgeCalculator.AnswerOf(en.Entity, DateTime.MinValue)));
        return answers;
    }
}
