using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

// B-1159: a tower rises only when the child writes the words it received. The server keeps the words per tower place
// (TowerGameRunItem.Slot) and the writing round, grades every answer and books it as a typed answer of the game.
public partial class TowerGameService
{
    /// <summary>The stage value of an assignment in the item history; a written answer carries its typing stage instead.</summary>
    public const int AssignStage = 0;
    /// <summary>
    /// Words a tower on <paramref name="level"/> must hold before a writing round can start: level + 2, so the first rise
    /// needs three and every further one a word more (B-1622 decision 1). Computed from the level, never stored.
    /// </summary>
    public static int UpgradeWordsNeeded(int level) => level + 2;

    /// <summary>
    /// Points a writing round on <paramref name="level"/> needs over all its words to raise the tower: the needed words
    /// written from memory (B-1622 decision 4) - a fixed bar would make a three-word round unwinnable.
    /// </summary>
    public static int UpgradePointsNeeded(int level) => UpgradeWordsNeeded(level) * UpgradePoints(TowerUpgradeEase.Free);

    /// <summary>
    /// What a right written answer is worth by the help chosen before it (B-1159 decision 3): from memory most, letter
    /// boxes less, the scrambled letters least. The order is the decision; the values may be tuned.
    /// </summary>
    public static int UpgradePoints(TowerUpgradeEase ease) => ease switch
    {
        TowerUpgradeEase.Free => 5,
        TowerUpgradeEase.LetterBoxes => 3,
        TowerUpgradeEase.LetterScramble => 1,
        _ => 0,
    };

    private sealed record UpgradeWord(int ExerciseId, ContentItem Item);

    /// <summary>The towers of a run by the server's count - a pure read; <c>not_found</c> for a run that is not the child's.</summary>
    public async Task<Outcome<IReadOnlyList<TowerSlotState>>> TowersAsync(int childId, int runId, CancellationToken ct)
    {
        if (!await db.TowerGameRuns.AnyAsync(r => r.Id == runId && r.ChildId == childId, ct))
            return Outcome<IReadOnlyList<TowerSlotState>>.NotFound;
        var towers = new List<TowerSlotState>(MaxTowerPlaces);
        for (var slot = 0; slot < MaxTowerPlaces; slot++) towers.Add(await SlotStateAsync(runId, slot, ct));
        return towers;
    }

    /// <summary>
    /// Starts a writing round for the tower at <paramref name="slot"/>: every word the tower holds, each once, in a random
    /// order. A round still open in the run (of another tower) is left first. Fails with
    /// <c>validation_error</c> for a place outside the field, <c>tower_upgrade_not_ready</c> below
    /// <see cref="UpgradeWordsNeeded"/> words of its level, <c>tower_upgrade_needs_new_word</c> until a word came after the last round
    /// (<see cref="WaitsForNewWordAsync"/>) and like an assignment for a run that is over. The play time up to the start
    /// counts; the writing time does not (see <see cref="PauseClock"/>).
    /// </summary>
    public async Task<Outcome<TowerUpgradeState>> StartUpgradeAsync(int childId, int runId, int slot, CancellationToken ct)
    {
        if (slot is < 0 or >= MaxTowerPlaces)
            return Outcome<TowerUpgradeState>.Fail(ApiErrors.ValidationError, $"The tower place must be between 0 and {MaxTowerPlaces - 1}.");
        var (run, error, detail) = await PlayingRunAsync(childId, runId, ct);
        if (run is null) return Outcome<TowerUpgradeState>.Fail(error!.Value, detail!);

        var items = await db.TowerGameRunItems
            .Where(i => i.RunId == runId && i.Slot == slot && i.ConsumedAt == null)
            .Select(i => i.Id).ToListAsync(ct);
        var needed = UpgradeWordsNeeded(await LevelAsync(runId, slot, int.MaxValue, ct));
        if (items.Count < needed)
            return Outcome<TowerUpgradeState>.Fail(ApiErrors.TowerUpgradeNotReady,
                $"The tower has {items.Count} of {needed} words for an upgrade.");
        if (await WaitsForNewWordAsync(runId, slot, ct))
            return Outcome<TowerUpgradeState>.Fail(ApiErrors.TowerUpgradeNeedsNewWord,
                "This tower already had an upgrade round with these words; a new word for this tower allows the next one.");

        var now = time.GetUtcNow().UtcDateTime;
        await LeaveOpenRoundsAsync(run, now, ct);
        Beat(run);
        var round = new TowerUpgradeRound
        {
            RunId = runId,
            Slot = slot,
            StartedAt = now,
            Words = [.. items.OrderBy(_ => Random.Shared.Next())
                .Select((id, i) => new TowerUpgradeWord { RunItemId = id, Order = i, Ease = TowerUpgradeEase.Free })],
        };
        db.TowerUpgradeRounds.Add(round);
        if (!await TrySaveAsync(ct))
            return Outcome<TowerUpgradeState>.Fail(ApiErrors.ConcurrencyConflict,
                "Another tower upgrade was started at the same time. Please try again.");
        return await StateAsync(round, ct);
    }

    /// <summary>
    /// Chooses a help for the word asked now (B-1159 decision 4): only a stronger one than it has (boxes, then letters),
    /// and only before its answer - a word is answered once, so the current word is always unanswered. The help itself
    /// (box mask, shuffled letters) comes only with this choice, and the letters only for a word that can be scrambled.
    /// <c>concurrency_conflict</c> when <see cref="EaseTowerUpgradeDto.Order"/> is not the word asked now (a late repeat).
    /// </summary>
    public async Task<Outcome<TowerUpgradeState>> EaseUpgradeAsync(int childId, int runId, EaseTowerUpgradeDto dto,
        CancellationToken ct)
    {
        var (round, run, error, detail) = await OpenRoundAsync(childId, runId, ct);
        if (round is null || run is null) return Outcome<TowerUpgradeState>.Fail(error!.Value, detail!);
        var current = Current(round)!;
        if (current.Order != dto.Order) return Moved<TowerUpgradeState>();
        if (!Enum.IsDefined(dto.Ease) || dto.Ease <= current.Ease)
            return Outcome<TowerUpgradeState>.Fail(ApiErrors.ValidationError, "Only a stronger help than the current one can be chosen.");
        if (dto.Ease == TowerUpgradeEase.LetterScramble
            && !StageMechanics.IsScramblableEntry((await UpgradeWordAsync(current.RunItemId, ct)).Item.Answer))
            return Outcome<TowerUpgradeState>.Fail(ApiErrors.ValidationError, "This word cannot be played as scrambled letters.");

        current.Ease = dto.Ease;
        round.ConcurrencyStamp = Guid.NewGuid();
        PauseClock(run);
        if (!await TrySaveAsync(ct)) return Collided<TowerUpgradeState>();
        return await StateAsync(round, ct);
    }

    /// <summary>
    /// Grades the written answer for the word asked now with the rule of the exercises (alternatives, article, word-list
    /// meanings) and books it as a typed answer of the game, its box moving once per word and day. A right answer brings
    /// the points of its help, a miss none, and the next word follows. The round runs over every word, also once the goal
    /// is out of reach or already met, so every word is practised (B-1245 decision 2); after the last word it passes with
    /// at least <see cref="UpgradePointsNeeded"/> points of the tower's level. A pass raises the tower and uses up only the words written from
    /// memory; a word that needed a help or was missed stays (decision 5). A fail keeps every word (decision 4). The word
    /// is revealed only in the result.
    /// <c>concurrency_conflict</c> when <see cref="AnswerTowerUpgradeDto.Order"/> is not the word asked now: a repeated tap
    /// must not grade the first word's answer against the next one.
    /// </summary>
    public async Task<Outcome<TowerUpgradeAnswerResult>> AnswerUpgradeAsync(int childId, int runId, AnswerTowerUpgradeDto dto,
        CancellationToken ct)
    {
        var (round, run, error, detail) = await OpenRoundAsync(childId, runId, ct);
        if (round is null || run is null) return Outcome<TowerUpgradeAnswerResult>.Fail(error!.Value, detail!);
        var current = Current(round)!;
        if (current.Order != dto.Order) return Moved<TowerUpgradeAnswerResult>();

        var (correct, item, knowledge) = await BookAsync(run, current, dto.GivenAnswer, ct);
        var now = time.GetUtcNow().UtcDateTime;
        var points = correct ? UpgradePoints(current.Ease) : 0;
        current.Points = points;
        round.Points += points;
        if (round.Words.All(w => w.AnsweredAt != null))
        {
            round.EndedAt = now;
            round.Succeeded = round.Points >= UpgradePointsNeeded(await LevelAsync(round.RunId, round.Slot, round.Id, ct));
            if (round.Succeeded)
            {
                var full = UsedUp(round).ToList();
                foreach (var used in await db.TowerGameRunItems.Where(i => full.Contains(i.Id)).ToListAsync(ct))
                    used.ConsumedAt = now;
            }
        }
        round.ConcurrencyStamp = Guid.NewGuid();
        PauseClock(run);
        if (!await TrySaveAsync(ct)) return Collided<TowerUpgradeAnswerResult>();
        return new TowerUpgradeAnswerResult(correct, item.Answer, AnswerVariants.CopyForm(item.Answer), points, knowledge,
            await StateAsync(round, ct));
    }

    /// <summary>
    /// The run's most recent writing round, open or over - a pure read. A client whose answer was saved but whose reply got
    /// lost finds here where the round stands (the next word, or its result) instead of repeating a word already graded.
    /// <c>not_found</c> for a run that is not the child's, <c>tower_upgrade_none</c> for a run without any round.
    /// </summary>
    public async Task<Outcome<TowerUpgradeState>> RoundAsync(int childId, int runId, CancellationToken ct)
    {
        if (!await db.TowerGameRuns.AnyAsync(r => r.Id == runId && r.ChildId == childId, ct))
            return Outcome<TowerUpgradeState>.NotFound;
        var round = await db.TowerUpgradeRounds.AsNoTracking().Include(r => r.Words)
            .Where(r => r.RunId == runId).OrderByDescending(r => r.Id).FirstOrDefaultAsync(ct);
        return round is null
            ? Outcome<TowerUpgradeState>.Fail(ApiErrors.TowerUpgradeNone, "This level has no tower upgrade.")
            : await StateAsync(round, ct);
    }

    /// <summary>
    /// Leaves the open writing round: no points are kept, the tower keeps its words, and the round counts as a failed one -
    /// the next needs a new word first (B-1245 decision 4).
    /// </summary>
    public async Task<Outcome<TowerUpgradeState>> CancelUpgradeAsync(int childId, int runId, CancellationToken ct)
    {
        var (round, run, error, detail) = await OpenRoundAsync(childId, runId, ct);
        if (round is null || run is null) return Outcome<TowerUpgradeState>.Fail(error!.Value, detail!);
        await LeaveAsync(run, round, time.GetUtcNow().UtcDateTime, ct);
        PauseClock(run);
        if (!await TrySaveAsync(ct)) return Collided<TowerUpgradeState>();
        return await StateAsync(round, ct);
    }

    /// <summary>
    /// Ends a round without a pass - left, replaced by a new start or closed with the run. A help that was shown binds: the
    /// word asked with it is booked as a miss, otherwise peeking at the letters, leaving and writing the word "from memory"
    /// in the next round would earn the free answer's points and grade. The stamp changes, so an answer to this round that
    /// is under way in parallel loses instead of passing it with words a new round holds again. The words must be loaded.
    /// </summary>
    private async Task LeaveAsync(TowerGameRun run, TowerUpgradeRound round, DateTime now, CancellationToken ct)
    {
        if (Current(round) is { Ease: not TowerUpgradeEase.Free } shown) await BookAsync(run, shown, null, ct);
        round.EndedAt = now;
        round.Succeeded = false;
        round.ConcurrencyStamp = Guid.NewGuid();
    }

    /// <summary>
    /// Grades a written answer for <paramref name="word"/> (no answer is a miss) and books it in the learning progress as a
    /// typed answer of the game at its help's stage. The box moves once per word and day, like a tower hit: rounds may be
    /// repeated, and a repeated round must not farm it. Marks the word answered.
    /// </summary>
    private async Task<(bool Correct, ContentItem Item, KnowledgeJump? Knowledge)> BookAsync(TowerGameRun run,
        TowerUpgradeWord word, string? givenAnswer, CancellationToken ct)
    {
        var (exerciseId, item) = await UpgradeWordAsync(word.RunItemId, ct);
        var correct = grader.Matches(givenAnswer, item);
        var accentSlip = !correct && grader.IsAccentSlip(givenAnswer, item);
        var errorKind = correct ? null : grader.SpellingSlip(givenAnswer, item, [item]);
        var today = learningDay.Today;
        var itemId = item.ItemId!.Value;
        var childId = run.ChildId;
        var counts = !await db.ItemReviewEvents.AnyAsync(e => e.ChildId == childId && e.ItemId == itemId
            && e.Source == ItemReviewSource.Game && e.StageValue != AssignStage && e.BoxBefore != null && e.Day == today, ct);
        var knowledge = await progress.RecordAsync(childId, exerciseId, item, correct, (int)StageOf(word.Ease), givenAnswer,
            ItemReviewSource.Game, run.PlanPositionId, today, counts, accentSlip, errorKind, ct);
        word.AnsweredAt = time.GetUtcNow().UtcDateTime;
        word.Correct = correct;
        return (correct, item, knowledge);
    }

    /// <summary>Closes the open writing round of a run that ends (decision 5); the caller saves.</summary>
    private async Task LeaveOpenRoundsAsync(TowerGameRun run, DateTime now, CancellationToken ct)
    {
        foreach (var open in await db.TowerUpgradeRounds.Include(r => r.Words)
            .Where(r => r.RunId == run.Id && r.EndedAt == null).ToListAsync(ct))
            await LeaveAsync(run, open, now, ct);
    }

    /// <summary>
    /// The writing time is no play time (B-1159 decision 5): the game sends no heartbeats while the mask is open, and every
    /// writing call moves the last beat to now, so the next heartbeat counts only the play after the round. The minute
    /// limit still holds - a run whose time is up takes no writing call (<see cref="PlayingRunAsync"/>).
    /// </summary>
    private void PauseClock(TowerGameRun run) => run.LastBeatAt = time.GetUtcNow().UtcDateTime;

    /// <summary>
    /// The tower at <paramref name="slot"/>: level 1 plus one per passed round, its words not used up yet, and whether a
    /// round can start - enough words and no wait for a new one.
    /// </summary>
    private async Task<TowerSlotState> SlotStateAsync(int runId, int slot, CancellationToken ct)
    {
        var words = await db.TowerGameRunItems.CountAsync(i => i.RunId == runId && i.Slot == slot && i.ConsumedAt == null, ct);
        var level = await LevelAsync(runId, slot, int.MaxValue, ct);
        var waits = await WaitsForNewWordAsync(runId, slot, ct);
        var needed = UpgradeWordsNeeded(level);
        return new TowerSlotState(slot, level, words, needed, words >= needed && !waits, waits);
    }

    /// <summary>
    /// The tower's level before the round <paramref name="beforeRoundId"/>: 1 plus the passed rounds started earlier.
    /// A round is judged by the level it was started on - after its own pass the tower stands one higher, and a past
    /// round's result must not take the threshold of a later level (<see cref="int.MaxValue"/> = the level now).
    /// </summary>
    private async Task<int> LevelAsync(int runId, int slot, int beforeRoundId, CancellationToken ct) =>
        1 + await db.TowerUpgradeRounds.CountAsync(r => r.RunId == runId && r.Slot == slot && r.Succeeded && r.Id < beforeRoundId, ct);

    /// <summary>
    /// Whether the tower must receive a new word before its next round (B-1245 decision 4): after any round - passed,
    /// failed, left, or still open because the app died (a restart would be a free retry) - only a word the tower holds
    /// that the round did not ask lifts the wait. A round asks every word the
    /// tower held at its start, so that set is the "words at the last round" without a stored counter; after a pass the
    /// words that stayed (helped, missed) are in it too and do not lift the wait on their own (decision 5).
    /// </summary>
    private async Task<bool> WaitsForNewWordAsync(int runId, int slot, CancellationToken ct)
    {
        var last = await db.TowerUpgradeRounds.AsNoTracking()
            .Where(r => r.RunId == runId && r.Slot == slot)
            .OrderByDescending(r => r.Id).Select(r => (int?)r.Id).FirstOrDefaultAsync(ct);
        if (last is null) return false;
        return !await db.TowerGameRunItems.AnyAsync(i => i.RunId == runId && i.Slot == slot && i.ConsumedAt == null
            && !db.TowerUpgradeWords.Any(w => w.RoundId == last && w.RunItemId == i.Id), ct);
    }

    /// <summary>
    /// The run items a passed round uses up: the words written right from memory (decision 5) - read from the help, not from
    /// the points, so tuning a help's value cannot use up helped words.
    /// </summary>
    private static IEnumerable<int> UsedUp(TowerUpgradeRound round) =>
        round.Words.Where(w => w.Ease == TowerUpgradeEase.Free && w.Correct).Select(w => w.RunItemId);

    private async Task<TowerUpgradeState> StateAsync(TowerUpgradeRound round, CancellationToken ct)
    {
        var open = round.EndedAt is null;
        TowerUpgradePrompt? prompt = null;
        if (open && Current(round) is { } current)
            prompt = Prompt(current, (await UpgradeWordAsync(current.RunItemId, ct)).Item);
        return new TowerUpgradeState(round.Slot, round.Points,
            UpgradePointsNeeded(await LevelAsync(round.RunId, round.Slot, round.Id, ct)),
            open ? round.Words.Count(w => w.AnsweredAt == null) : 0, prompt, open ? null : round.Succeeded,
            await SlotStateAsync(round.RunId, round.Slot, ct), round.Succeeded ? UsedUp(round).Count() : 0);
    }

    private static TowerUpgradeWord? Current(TowerUpgradeRound round) =>
        round.Words.OrderBy(w => w.Order).FirstOrDefault(w => w.AnsweredAt == null);

    /// <summary>
    /// The prompt of a word with its help. The mask treats the word as a word-list entry like the vocabulary stages do
    /// (bracketed parts stay fixed); the scramble help is only ever chosen for a word that can be scrambled.
    /// </summary>
    private static TowerUpgradePrompt Prompt(TowerUpgradeWord word, ContentItem item)
    {
        var scramblable = StageMechanics.IsScramblableEntry(item.Answer);
        return word.Ease switch
        {
            TowerUpgradeEase.Free => new(word.Order, item.Prompt, word.Ease, null, null, scramblable),
            TowerUpgradeEase.LetterScramble => new(word.Order, item.Prompt, word.Ease, StageMechanics.ScrambleWordPattern(item.Answer),
                StageMechanics.ScrambleLetters(item.Answer, word.Id), scramblable),
            _ => new(word.Order, item.Prompt, word.Ease, StageMechanics.EntryLetterBoxPattern(item.Answer), null, scramblable),
        };
    }

    /// <summary>The typing stage a written answer is booked with.</summary>
    private static TestStage StageOf(TowerUpgradeEase ease) => ease switch
    {
        TowerUpgradeEase.Free => TestStage.FreeText,
        TowerUpgradeEase.LetterScramble => TestStage.LetterScramble,
        _ => TestStage.LetterBoxes,
    };

    /// <summary>
    /// The word of a run item as a writing card: the meaning is asked, the learnt word is written, with the tolerances of
    /// a written vocabulary card (alternatives of a word-list entry, a leading noun article of its language may be left
    /// out). The exercise's "article required" switch is not read here: the game is practice, not the test.
    /// </summary>
    private async Task<UpgradeWord> UpgradeWordAsync(int runItemId, CancellationToken ct)
    {
        var row = await db.TowerGameRunItems.AsNoTracking().Where(i => i.Id == runItemId)
            .Join(db.ExerciseItems.AsNoTracking(), i => i.ExerciseItemId, e => e.Id, (i, e) => e)
            .Join(db.Vocabularies.AsNoTracking(), e => e.VocabularyId, v => v.Id, (e, v) => new
            {
                ItemId = e.Id,
                e.ExerciseId,
                VocabularyId = v.Id,
                v.Word,
                v.Translation,
                v.SourceLanguage,
                v.PartOfSpeech,
            })
            .FirstAsync(ct);
        var language = row.SourceLanguage.Trim();
        var item = new ContentItem(0, row.Translation, row.Word, [row.Word], ItemId: row.ItemId, VocabularyId: row.VocabularyId,
            ArticleOptionalIn: language.Length > 0 && ExerciseContentResolver.MayDropArticle(row.PartOfSpeech) ? language : null,
            MeaningsSeparable: true);
        return new UpgradeWord(row.ExerciseId, item);
    }

    /// <summary>The child's run while it can still be played: not ended, of today, within the time and on a playable plan.</summary>
    private async Task<(TowerGameRun? Run, ApiError? Error, string? Detail)> PlayingRunAsync(int childId, int runId,
        CancellationToken ct)
    {
        var run = await db.TowerGameRuns.FirstOrDefaultAsync(r => r.Id == runId && r.ChildId == childId, ct);
        if (run is null || !await PlayableAsync(childId, run.PlanPositionId, ct))
            return (null, ApiErrors.NotFound, "Tower-game run not found for this child.");
        if (run.EndedAt is not null || run.Day != learningDay.Today || await TimeUpAsync(childId, ct))
            return (null, ApiErrors.TowerGameRunClosed, "This level is over.");
        return (run, null, null);
    }

    private async Task<(TowerUpgradeRound? Round, TowerGameRun? Run, ApiError? Error, string? Detail)> OpenRoundAsync(
        int childId, int runId, CancellationToken ct)
    {
        var (run, error, detail) = await PlayingRunAsync(childId, runId, ct);
        if (run is null) return (null, null, error, detail);
        var round = await db.TowerUpgradeRounds.Include(r => r.Words)
            .FirstOrDefaultAsync(r => r.RunId == runId && r.EndedAt == null, ct);
        return round is null
            ? (null, null, ApiErrors.TowerUpgradeNone, "This level has no open tower upgrade.")
            : (round, run, null, null);
    }

    /// <summary>The extended SQLite result code of a violated unique index (SQLITE_CONSTRAINT_UNIQUE).</summary>
    private const int SqliteUniqueViolation = 2067;

    /// <summary>
    /// Saves; <c>false</c> when a parallel call won - the stamp of a round, or a unique index: the one open round per run
    /// (a second start), or the first learning state of a word two answers wrote at once. Any other write error is a real
    /// one and is thrown; told apart by the database's code, not by "a round is open" - the round being answered is still
    /// open after any failed save, so that test would call every error a collision.
    /// </summary>
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static Outcome<T> Collided<T>() where T : class =>
        Outcome<T>.Fail(ApiErrors.ConcurrencyConflict, "Another answer of this upgrade was saved at the same time. Please try again.");

    private static Outcome<T> Moved<T>() where T : class =>
        Outcome<T>.Fail(ApiErrors.ConcurrencyConflict, "This word is no longer the one asked; reload the upgrade.");
}
