using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The offline sync (B-6102): takes what a device played from an offline pack (<see cref="OfflinePackService"/>), grades it
/// again with the rule of the online game and books it like online - the learning state of the words, a closed run per level
/// that pays coins, trophies and path gems through <see cref="TowerGameService.EndAsync"/>, and written answers as typed
/// answers of the game.
/// <para>
/// Nothing the device says is believed beyond what it can prove. Every word reference must be sealed for this child and the
/// pack named; every time must lie inside the pack's 72 hours; a level's solved towers and a written answer's grade are the
/// server's own count; the box of a word rises only with the first hit per word and learning day (also across levels of one
/// sync); the play time of a level is bounded by its number of answers, which bounds the wave it can claim. Coins stay under
/// the daily cap of the day they are paid (the sync day) - what the device claims never lifts it.
/// </para>
/// <para>
/// Idempotent by the device's own ids: an <see cref="OfflineSyncRecord"/> per level or answer is written in the same
/// transaction as its bookings, and the unique index makes a parallel second sync lose. A rejected report books nothing.
/// </para>
/// </summary>
public class OfflineSyncService(PuglingDbContext db, OfflinePackService packs, TowerGameService game, ItemProgressService progress,
    LearningDay learningDay, AnswerGrader grader, IOptions<TowerGameOptions> options, TimeProvider time)
{
    /// <summary>Levels per sync.</summary>
    public const int MaxLevels = 50;
    /// <summary>Assignments per level and written answers per sync.</summary>
    public const int MaxItems = 500;
    /// <summary>
    /// The least play time one assignment counts, whatever the device's time stamps say: a level whose stamps all equal its start
    /// would otherwise cost no minutes, and the trophies and path gems of a level do not depend on time. Three seconds is below
    /// a human pick; the minute limit of the day then bounds the answers (and so the trophies) of a day offline as it does online.
    /// </summary>
    public const int MinSecondsPerAssignment = 3;
    /// <summary>Words of a position a level holds - the pack's bound; a reference beyond it names no tower of the level.</summary>
    private const int MaxWordsPerLevel = 150;
    /// <summary>The device's clock may run this far ahead of the server's.</summary>
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    private sealed record Word(int ItemId, int ExerciseId, int VocabularyId, string Foreign, string Meaning, string Language,
        PartOfSpeech PartOfSpeech);

    /// <summary>
    /// Grades and books the reports. Fails with <c>offline_pack_unreadable</c> when the pack id cannot be read and with
    /// <c>validation_error</c> for a request over the limits; a single bad report is rejected in the result, not the request.
    /// </summary>
    public async Task<TowerGameService.Outcome<OfflineSyncResponse>> SyncAsync(int childId, OfflineSyncRequest request,
        CancellationToken ct)
    {
        var levels = request.Levels ?? [];
        var writings = request.Writings ?? [];
        if (levels.Count > MaxLevels || writings.Count > MaxItems || levels.Any(l => l.Assignments.Count > MaxItems))
            return TowerGameService.Outcome<OfflineSyncResponse>.Fail(ApiErrors.ValidationError,
                $"At most {MaxLevels} levels, {MaxItems} assignments per level and {MaxItems} written answers per sync.");
        if (packs.TryOpenPack(request.PackId, childId) is not { } pack)
            return TowerGameService.Outcome<OfflineSyncResponse>.Fail(ApiErrors.OfflinePackUnreadable,
                "The offline pack is unreadable: forged, of another child, or sealed with a key ring the server no longer has.");

        var results = new List<OfflineSyncItemResult>();
        // The words whose box already rose on a learning day in this sync: the first hit per word and day counts, as online.
        var risen = new HashSet<(int ItemId, DateOnly Day)>();
        foreach (var level in levels) results.Add(await SyncLevelAsync(childId, pack, level, risen, ct));
        foreach (var writing in writings) results.Add(await SyncWritingAsync(childId, pack, writing, risen, ct));
        return new OfflineSyncResponse(results);
    }

    private bool InWindow(OfflinePackService.OpenedPack pack, DateTime at) =>
        at.ToUniversalTime() >= pack.IssuedAt && at.ToUniversalTime() <= pack.ValidUntil && at.ToUniversalTime() <= time.GetUtcNow().UtcDateTime + ClockSkew;

    private static OfflineSyncItemResult Rejected(string id, string reason) => new(id, OfflineSyncStatus.Rejected, reason);

    private async Task<bool> KnownAsync(int childId, string clientId, CancellationToken ct) =>
        await db.OfflineSyncRecords.AnyAsync(r => r.ChildId == childId && r.ClientId == clientId, ct);

    private async Task<OfflineSyncItemResult> SyncLevelAsync(int childId, OfflinePackService.OpenedPack pack, OfflineLevelReport report,
        HashSet<(int, DateOnly)> risen, CancellationToken ct)
    {
        var id = report.LevelId ?? "";
        if (id.Length is 0 or > 64) return Rejected(id, "validation_error");
        if (await KnownAsync(childId, id, ct)) return new(id, OfflineSyncStatus.Duplicate);
        var assignments = report.Assignments ?? [];
        if (assignments.Count == 0) return Rejected(id, "no_answers");
        if (!InWindow(pack, report.StartedAt) || assignments.Any(a => !InWindow(pack, a.At)))
            return Rejected(id, "outside_pack_window");

        // The position must be playable on the day the level was played, like at an online start: an active plan that runs then.
        // Mirrors TowerGameService.PlayableAsync, which only knows today; it takes a day parameter once that class is free of other work.
        var startedDay = learningDay.DayOf(report.StartedAt);
        var position = await db.PlanPositions.AsNoTracking()
            .Where(p => p.Id == report.PlanPositionId && p.StudyPlan!.ChildId == childId)
            .Select(p => new { p.ExerciseId, p.StudyPlan!.Active, p.StudyPlan.StartDate, p.StudyPlan.EndDate })
            .FirstOrDefaultAsync(ct);
        if (position is null) return Rejected(id, "unknown_position");
        if (!position.Active || position.StartDate > startedDay || (position.EndDate is { } planEnd && startedDay > planEnd))
            return Rejected(id, "position_not_playable");
        var exerciseId = (int?)position.ExerciseId;
        var words = await WordsOfExerciseAsync(exerciseId.Value, ct);
        if (words.Count < TowerGameService.MinWords) return Rejected(id, "too_few_words");
        // Exactly the words the pack held for the position (same order, same bound): a level of 400 towers earns more than online.
        words = [.. words.OrderBy(w => w.ItemId).Take(MaxWordsPerLevel)];
        var byItem = words.ToDictionary(w => w.ItemId);

        var graded = new List<(DateTime At, Word Tower, Word Token)>();
        foreach (var a in assignments.OrderBy(a => a.At))
        {
            if (packs.TryOpenWord(a.TowerWordRef ?? "", childId, pack.Nonce) is not { } towerItem
                || packs.TryOpenWord(a.TokenWordRef ?? "", childId, pack.Nonce) is not { } tokenItem
                || !byItem.TryGetValue(towerItem, out var tower) || !byItem.TryGetValue(tokenItem, out var token))
                return Rejected(id, "unknown_word");
            graded.Add((a.At, tower, token));
        }

        var opts = options.Value;
        var boxes = await db.ItemProgress.AsNoTracking()
            .Where(p => p.ChildId == childId && byItem.Keys.Contains(p.ItemId)).ToDictionaryAsync(p => p.ItemId, p => p.Box, ct);
        var now = time.GetUtcNow().UtcDateTime;
        var seconds = (int)Math.Clamp(Math.Max((graded[^1].At - report.StartedAt).TotalSeconds, graded.Count * MinSecondsPerAssignment),
            0, graded.Count * opts.MaxSecondsPerBeat);
        // The minute limit of the day the level was played on holds offline too (online it is checked at the start): the
        // time of a level is the device's claim, so what the day's runs already hold plus this level must fit limit + grace.
        var limit = ((await db.Children.AsNoTracking().Where(c => c.Id == childId).Select(c => c.TowerGameMinutesPerDay)
            .FirstAsync(ct)) ?? opts.MinutesPerDay) * 60 + opts.GraceMinutes * 60;
        var used = await db.TowerGameRuns.Where(r => r.ChildId == childId && r.Day == startedDay).SumAsync(r => r.PlayedSeconds, ct);
        if (used + seconds > limit) return Rejected(id, "time_limit_reached");
        var run = new TowerGameRun
        {
            ChildId = childId,
            PlanPositionId = report.PlanPositionId,
            Day = startedDay,
            StartedAt = report.StartedAt,
            LastBeatAt = now,
            PlayedSeconds = seconds,
            Items = [.. words.OrderBy(w => w.ItemId).Select((w, i) => new TowerGameRunItem
            {
                ExerciseItemId = w.ItemId,
                Order = i,
                Value = TowerGameService.WordValue(boxes.TryGetValue(w.ItemId, out var box) ? box : null),
            })],
        };
        var record = new OfflineSyncRecord
        {
            ChildId = childId,
            ClientId = id,
            Kind = OfflineSyncKind.Level,
            PackNonce = pack.Nonce,
            TowerGameRun = run,
            SyncedAt = now,
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.OfflineSyncRecords.Add(record);
        foreach (var (at, tower, token) in graded)
        {
            // The rule of the online assignment: the same word or the same meaning counts - the child cannot tell them apart.
            var correct = tower.ItemId == token.ItemId
                || string.Equals(tower.Foreign.Trim(), token.Foreign.Trim(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(tower.Meaning.Trim(), token.Meaning.Trim(), StringComparison.OrdinalIgnoreCase);
            var day = learningDay.DayOf(at);
            var counts = !correct || await FirstHitAsync(childId, tower.ItemId, day, risen, ct);
            var item = new ContentItem(0, tower.Meaning, tower.Foreign, [tower.Foreign], ItemId: tower.ItemId,
                VocabularyId: tower.VocabularyId);
            await progress.RecordAsync(childId, tower.ExerciseId, item, correct, TowerGameService.AssignStage, token.Foreign,
                ItemReviewSource.Game, report.PlanPositionId, day, counts, accentSlip: false, errorKind: null, ct);
            run.Assignments++;
            if (correct)
            {
                run.Hits++;
                run.Items.First(i => i.ExerciseItemId == tower.ItemId).SolvedAt ??= at;
            }
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The parallel sync of the same device won: its bookings stand, this one books nothing. Anything else is a real error.
            if (!await ClearAndCheckKnownAsync(childId, id, ct)) throw;
            return new(id, OfflineSyncStatus.Duplicate);
        }

        var end = await game.EndAsync(childId, run.Id, Math.Max(0, report.Wave), ct);
        if (end.Value is null)
        {
            // Nothing of the level stays when its payout collided: the device sends it again.
            await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            foreach (var key in risen.Where(k => graded.Any(g => g.Tower.ItemId == k.Item1)).ToList()) risen.Remove(key);
            return Rejected(id, end.Error?.Code ?? "conflict");
        }
        await tx.CommitAsync(ct);
        return new(id, OfflineSyncStatus.Applied, Level: end.Value);
    }

    private async Task<OfflineSyncItemResult> SyncWritingAsync(int childId, OfflinePackService.OpenedPack pack, OfflineWritingReport report,
        HashSet<(int, DateOnly)> risen, CancellationToken ct)
    {
        var id = report.AnswerId ?? "";
        if (id.Length is 0 or > 64 || !Enum.IsDefined(report.Ease)) return Rejected(id, "validation_error");
        if (await KnownAsync(childId, id, ct)) return new(id, OfflineSyncStatus.Duplicate);
        if (!InWindow(pack, report.At)) return Rejected(id, "outside_pack_window");
        if (packs.TryOpenWord(report.WordRef ?? "", childId, pack.Nonce) is not { } itemId) return Rejected(id, "unknown_word");

        var row = await (
            from i in db.ExerciseItems.AsNoTracking().Where(i => i.Id == itemId)
            join v in db.Vocabularies.AsNoTracking() on i.VocabularyId equals v.Id
            select new Word(i.Id, i.ExerciseId, v.Id, v.Word, v.Translation, v.SourceLanguage, v.PartOfSpeech))
            .FirstOrDefaultAsync(ct);
        // Only a word the child's own plans hold: a reference is sealed for the pack, but the plans may have changed since.
        if (row is null || !await db.PlanPositions.AsNoTracking().AnyAsync(p => p.ExerciseId == row.ExerciseId && p.StudyPlan!.ChildId == childId, ct))
            return Rejected(id, "unknown_word");

        var language = row.Language.Trim();
        var item = new ContentItem(0, row.Meaning, row.Foreign, [row.Foreign], ItemId: row.ItemId, VocabularyId: row.VocabularyId,
            ArticleOptionalIn: language.Length > 0 && ExerciseContentResolver.MayDropArticle(row.PartOfSpeech) ? language : null,
            MeaningsSeparable: true);
        var correct = grader.Matches(report.Given, item);
        var accentSlip = !correct && grader.IsAccentSlip(report.Given, item);
        var errorKind = correct ? null : grader.SpellingSlip(report.Given, item, [item]);
        var day = learningDay.DayOf(report.At);
        // As online: a typed answer moves the box once per word and day (the first one, hit or miss).
        var counts = risen.Add((-row.ItemId, day))
            && !await db.ItemReviewEvents.AnyAsync(e => e.ChildId == childId && e.ItemId == row.ItemId
                && e.Source == ItemReviewSource.Game && e.StageValue != TowerGameService.AssignStage && e.BoxBefore != null && e.Day == day, ct);
        var stage = report.Ease switch
        {
            TowerUpgradeEase.Free => TestStage.FreeText,
            TowerUpgradeEase.LetterScramble => TestStage.LetterScramble,
            _ => TestStage.LetterBoxes,
        };
        await progress.RecordAsync(childId, row.ExerciseId, item, correct, (int)stage, report.Given, ItemReviewSource.Game, null, day,
            counts, accentSlip, errorKind, ct);
        db.OfflineSyncRecords.Add(new OfflineSyncRecord
        {
            ChildId = childId,
            ClientId = id,
            Kind = OfflineSyncKind.Writing,
            PackNonce = pack.Nonce,
            SyncedAt = time.GetUtcNow().UtcDateTime,
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (!await ClearAndCheckKnownAsync(childId, id, ct)) throw;
            return new(id, OfflineSyncStatus.Duplicate);
        }
        return new(id, OfflineSyncStatus.Applied, Correct: correct);
    }

    /// <summary>Whether a correct answer is the first of its word on the learning day, in the database and in this sync.</summary>
    private async Task<bool> FirstHitAsync(int childId, int itemId, DateOnly day, HashSet<(int, DateOnly)> risen, CancellationToken ct)
    {
        if (!risen.Add((itemId, day))) return false;
        return !await db.ItemReviewEvents.AnyAsync(e => e.ChildId == childId && e.ItemId == itemId
            && e.Source == ItemReviewSource.Game && e.WasCorrect && e.Day == day, ct);
    }

    private async Task<bool> ClearAndCheckKnownAsync(int childId, string clientId, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        return await KnownAsync(childId, clientId, ct);
    }

    private async Task<List<Word>> WordsOfExerciseAsync(int exerciseId, CancellationToken ct)
    {
        var rows = await (
            from i in db.ExerciseItems.AsNoTracking().Where(i => i.ExerciseId == exerciseId)
            join v in db.Vocabularies.AsNoTracking() on i.VocabularyId equals v.Id
            select new Word(i.Id, i.ExerciseId, v.Id, v.Word, v.Translation, v.SourceLanguage, v.PartOfSpeech))
            .ToListAsync(ct);
        return [.. rows.Where(w => !string.IsNullOrWhiteSpace(w.Foreign) && !string.IsNullOrWhiteSpace(w.Meaning))];
    }
}
