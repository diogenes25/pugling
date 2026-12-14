using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>Mock exam settings from the configuration (section <c>Probe</c>, B-1750).</summary>
public class ProbeOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "Probe";

    /// <summary>Most cards one round asks: a bundle of 300 words must not become a three-hour exam.</summary>
    public int MaxQuestions { get; set; } = 20;
}

/// <summary>
/// The mock exam over the bundle of an upcoming class test (B-1750): a random draw of the bundle's checkable cards, frozen
/// at the start, asked strictly one after the other and graded only on submit - the solutions stay on the server until
/// then. The percentage turns into a forecast grade by the one grading key (<see cref="GradeKey"/>).
/// <para>
/// It measures and changes nothing: no coins, no duty, no Leitner box, no learning state. Recording its answers would move
/// the readiness and the knowledge grade the child is measured by, and a forecast that moves what it forecasts is none.
/// The forecast of a day is the round started first on that day; a round still open is resumed, never doubled, so the
/// first round started is the first one submitted. Rounds after it are free practice.
/// </para>
/// </summary>
public class ProbeService(PuglingDbContext db, ClassTestReadinessService readiness, ExerciseContentResolver content,
    ExerciseTypeRegistry registry, ExercisePreviewService preview, IOptions<ProbeOptions> options,
    IOptions<GradingOptions> grading, TimeProvider time, LearningDay learningDay)
{
    /// <summary>Outcome of a call: either the value or the error to answer with.</summary>
    public record Outcome<T>(T? Value, ApiError? Error = null, string? Detail = null) where T : class
    {
        /// <summary>A failed outcome answered with <paramref name="error"/>.</summary>
        public static Outcome<T> Fail(ApiError error, string detail) => new(null, error, detail);
    }

    /// <summary>
    /// The mock exams of a class test: the open round and per day the forecast (the first round of the day, once
    /// submitted). <c>null</c> when the class test is not the child's.
    /// </summary>
    public async Task<ProbeOverview?> OverviewAsync(int childId, int classTestId, CancellationToken ct)
    {
        var test = await db.Klassenarbeiten.AsNoTracking().Where(k => k.Id == classTestId && k.ChildId == childId)
            .Select(k => new { k.GradeThresholds }).FirstOrDefaultAsync(ct);
        if (test is null) return null;
        var runs = await db.ProbeRuns.AsNoTracking().Where(r => r.KlassenarbeitId == classTestId).ToListAsync(ct);
        var key = KeyOf(test.GradeThresholds);
        var days = ForecastRuns(runs)
            .Select(r => new ProbeDayForecast(r.Day, r.Id, r.GradedCount, r.CorrectCount, PercentOf(r)!.Value, GradeOf(r, key)!.Value))
            .ToList();
        var open = runs.FirstOrDefault(r => r.CompletedAt is null && r.Day == learningDay.Today)?.Id;
        return new ProbeOverview(classTestId, open, days);
    }

    /// <summary>The supervisor's summary of a test's mock exams (B-1752): the grade of the latest forecast day and how many
    /// days have one. The default (<c>null</c>, 0) means no graded mock exam.</summary>
    public readonly record struct LatestForecast(int? Grade, int Days);

    /// <summary>
    /// <see cref="LatestForecast"/> for every given test in one query, by the same day rule as <see cref="OverviewAsync"/>
    /// and graded with each test's own key. A test without a graded mock exam is missing from the result.
    /// </summary>
    public async Task<Dictionary<int, LatestForecast>> LatestForecastsAsync(IReadOnlyCollection<Klassenarbeit> tests,
        CancellationToken ct)
    {
        if (tests.Count == 0) return [];
        var ids = tests.Select(t => t.Id).ToList();
        var runs = await db.ProbeRuns.AsNoTracking().Where(r => ids.Contains(r.KlassenarbeitId)).ToListAsync(ct);
        var result = new Dictionary<int, LatestForecast>();
        foreach (var test in tests)
        {
            var days = ForecastRuns(runs.Where(r => r.KlassenarbeitId == test.Id)).ToList();
            if (days.Count > 0) result[test.Id] = new LatestForecast(GradeOf(days[^1], KeyOf(test.GradeThresholds)), days.Count);
        }
        return result;
    }

    // The forecast of a day is the round started first on it, once submitted with at least one graded card; a round
    // submitted without one measured nothing and leaves the place to the next. A round left open counts for nothing
    // (B-1752 decision 3), and the next round of that day is practice. Ordered by day.
    private static IEnumerable<ProbeRun> ForecastRuns(IEnumerable<ProbeRun> runs) =>
        runs.Where(r => !(r.CompletedAt is not null && r.GradedCount == 0))
            .OrderBy(r => r.StartedAt).ThenBy(r => r.Id)
            .GroupBy(r => r.Day).OrderBy(g => g.Key)
            .Select(g => g.First())
            .Where(r => r.CompletedAt is not null);

    // The test's own grading key, or the configured default (B-1753).
    private IReadOnlyList<decimal> KeyOf(List<decimal>? own) => own ?? grading.Value.Thresholds;

    /// <summary>
    /// Starts a round over the bundle of an upcoming class test, or resumes today's open one at its cursor. A round left
    /// open from an earlier day is discarded first: it may not become today's forecast after its questions were seen.
    /// </summary>
    public async Task<Outcome<ProbeRunResponse>> StartAsync(int childId, int classTestId, CancellationToken ct)
    {
        var today = learningDay.Today;
        // The class test and its bundle are read and the round stored under the write lock a delete of the class test or
        // of a bundled exercise takes (rule of B-1712/B-1713): read outside it, a delete in between would leave the insert
        // to the foreign key, and the double-tap fallback below would end in a 500.
        await using var writeLock = await db.Database.BeginTransactionAsync(ct);
        var test = await db.Klassenarbeiten.AsNoTracking().FirstOrDefaultAsync(k => k.Id == classTestId && k.ChildId == childId, ct);
        if (test is null) return Outcome<ProbeRunResponse>.Fail(ApiErrors.NotFound, "Class test not found.");
        // "Upcoming" has one definition, the countdown's: planned and dated today or later.
        if (!await readiness.Upcoming(childId, today).AnyAsync(k => k.Id == classTestId, ct))
            return Outcome<ProbeRunResponse>.Fail(ApiErrors.ClassTestNotUpcoming,
                "Only a planned class test that is still to come can be rehearsed.");

        var run = await OpenRunAsync(classTestId, ct);
        if (run is not null && await DiscardIfStaleAsync(run, ct)) run = null;

        if (run is null)
        {
            var pool = await CandidatesAsync(classTestId, firstOnly: false, ct);
            if (pool.Count == 0)
            {
                // A stale round discarded above stays discarded, even though no new one can start.
                await writeLock.CommitAsync(ct);
                return Outcome<ProbeRunResponse>.Fail(ApiErrors.NoCheckableContent,
                    "The class test has no exercise with checkable questions to rehearse.");
            }

            // "Every round newly shuffled" (B-249): a new draw and a new order per round.
            var drawn = pool.OrderBy(_ => Random.Shared.Next()).Take(Math.Max(1, options.Value.MaxQuestions)).ToList();
            run = new ProbeRun { KlassenarbeitId = classTestId, Day = today, StartedAt = time.GetUtcNow().UtcDateTime };
            run.Cards.AddRange(drawn.Select((c, order) => new ProbeCard
            {
                ExerciseId = c.Exercise.Id,
                ItemIndex = c.ItemIndex,
                Order = order,
                Stage = c.Stage,
                ContentHash = c.Hash,
            }));
            db.ProbeRuns.Add(run);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
            {
                // Only the filtered unique index: any other failure (a foreign key of a deleted exercise) is no double tap and must
                // surface as the concurrency conflict, not be hidden behind a re-read. A parallel start (double tap) won the filtered unique index: resume its round instead of failing.
                db.ChangeTracker.Clear();
                run = await OpenRunAsync(classTestId, ct);
                if (run is null) throw;
            }
        }

        await writeLock.CommitAsync(ct);
        return new Outcome<ProbeRunResponse>(await StateAsync(run, ct));
    }

    /// <summary>
    /// Stores the answer to the card at the cursor and moves on. Strictly in order: an answer naming another card of the
    /// round is refused, so a card can be neither skipped nor answered twice. An answer to a card the round no longer holds
    /// lapses and gets the round's current state (B-1771). Nothing is graded or revealed here.
    /// </summary>
    public Task<Outcome<ProbeRunResponse>> AnswerAsync(int childId, int classTestId, int runId, int cardId,
        string? givenAnswer, CancellationToken ct) =>
        AnswerAsync(childId, classTestId, runId, cardId, givenAnswer, retried: false, ct);

    private async Task<Outcome<ProbeRunResponse>> AnswerAsync(int childId, int classTestId, int runId, int cardId,
        string? givenAnswer, bool retried, CancellationToken ct)
    {
        if (await RunOfAsync(childId, classTestId, runId, ct) is not { } run)
            return Outcome<ProbeRunResponse>.Fail(ApiErrors.NotFound, "Mock exam round not found.");
        if (run.CompletedAt is not null)
            return Outcome<ProbeRunResponse>.Fail(ApiErrors.ProbeCompleted, "This mock exam round has already been submitted.");
        if (await DiscardIfStaleAsync(run, ct))
            return Outcome<ProbeRunResponse>.Fail(ApiErrors.ProbeStale, StaleDetail);
        var current = CurrentCard(run);
        if (current is null || current.Id != cardId)
        {
            // A card the round no longer holds lost its exercise since it was shown (B-1771): it could not be graded
            // anyway, so the answer lapses and the child gets the round as it stands - the same pass StateAsync gives a
            // card whose word was removed. "Already answered" would name a state the round does not have.
            if (run.Cards.FirstOrDefault(c => c.Id == cardId) is not { } named)
                return new Outcome<ProbeRunResponse>(await StateAsync(run, ct));
            return Outcome<ProbeRunResponse>.Fail(ApiErrors.ProbeOutOfOrder, named.Answered
                ? "This card has already been answered."
                : "The mock exam asks one card after the other; answer the card it shows now.");
        }

        current.GivenAnswer = givenAnswer;
        current.Answered = true;
        run.Cursor++;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException) when (!retried)
        {
            // Something changed the round between the load and this write: a double tap moved the cursor, or a delete took
            // the card or the whole round along. Answer by what the round now is, read once more (B-1771).
            db.ChangeTracker.Clear();
            return await AnswerAsync(childId, classTestId, runId, cardId, givenAnswer, retried: true, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A second conflict within the one re-run: no further loop, the round keeps moving under this request.
            return Outcome<ProbeRunResponse>.Fail(ApiErrors.ProbeOutOfOrder, "This card has already been answered.");
        }
        return new Outcome<ProbeRunResponse>(await StateAsync(run, ct));
    }

    /// <summary>
    /// Grades a round once all its cards are answered. Each card is graded against its exercise at its frozen stage; a card
    /// whose exercise changed or vanished since the start is left out of the count. The percentage turns into a grade by
    /// the grading key. Nothing outside the round is written.
    /// </summary>
    public Task<Outcome<ProbeResult>> SubmitAsync(int childId, int classTestId, int runId, CancellationToken ct) =>
        SubmitAsync(childId, classTestId, runId, retried: false, ct);

    private async Task<Outcome<ProbeResult>> SubmitAsync(int childId, int classTestId, int runId, bool retried,
        CancellationToken ct)
    {
        if (await RunOfAsync(childId, classTestId, runId, ct) is not { } run)
            return Outcome<ProbeResult>.Fail(ApiErrors.NotFound, "Mock exam round not found.");
        if (run.CompletedAt is not null)
            return Outcome<ProbeResult>.Fail(ApiErrors.ProbeCompleted, "This mock exam round has already been submitted.");
        if (await DiscardIfStaleAsync(run, ct))
            return Outcome<ProbeResult>.Fail(ApiErrors.ProbeStale, StaleDetail);
        if (CurrentCard(run) is not null)
            return Outcome<ProbeResult>.Fail(ApiErrors.ProbeIncomplete, "Answer every card of the mock exam before submitting it.");

        var exerciseIds = run.Cards.Select(c => c.ExerciseId).Distinct().ToList();
        var exercises = await db.Exercises.AsNoTracking().Where(e => exerciseIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id, ct);
        var verdicts = new Dictionary<int, PreviewItemOutcome>();
        foreach (var group in run.Cards.GroupBy(c => (c.ExerciseId, c.Stage)))
        {
            if (!exercises.TryGetValue(group.Key.ExerciseId, out var exercise)) continue;
            var items = await content.ItemsOfAsync(exercise, ct: ct);
            if (ExtraTrainingService.ContentFingerprint(exercise, items) != group.First().ContentHash) continue;
            var graded = await preview.CheckAsync(exercise,
                [.. group.Select(c => new PreviewAnswer(c.ItemIndex, c.GivenAnswer, null))], group.Key.Stage, ct);
            if (graded is null) continue;
            foreach (var card in group)
                if (graded.Items.FirstOrDefault(o => o.ItemIndex == card.ItemIndex) is { } outcome)
                    verdicts[card.Id] = outcome;
        }

        foreach (var card in run.Cards) card.WasCorrect = verdicts.TryGetValue(card.Id, out var v) ? v.WasCorrect : null;
        run.GradedCount = verdicts.Count;
        run.CorrectCount = verdicts.Values.Count(v => v.WasCorrect);
        run.CompletedAt = time.GetUtcNow().UtcDateTime;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException) when (!retried)
        {
            // A second submit graded the round first, or a delete took a graded card (or the round) along between the load
            // and this write. Grade once more by what the round now is (B-1771): a submitted round answers "already
            // submitted", a vanished one "not found", an open one is graded without the cards that left.
            db.ChangeTracker.Clear();
            return await SubmitAsync(childId, classTestId, runId, retried: true, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A second conflict within the one re-run: no further loop (B-1771 decision 3).
            return Outcome<ProbeResult>.Fail(ApiErrors.ProbeCompleted, "This mock exam round has already been submitted.");
        }

        var firstOfDay = await db.ProbeRuns.AsNoTracking()
            .Where(r => r.KlassenarbeitId == classTestId && r.Day == run.Day && !(r.CompletedAt != null && r.GradedCount == 0))
            .OrderBy(r => r.StartedAt).ThenBy(r => r.Id).Select(r => (int?)r.Id).FirstOrDefaultAsync(ct);
        var key = KeyOf(await db.Klassenarbeiten.AsNoTracking().Where(k => k.Id == classTestId)
            .Select(k => k.GradeThresholds).FirstOrDefaultAsync(ct));
        var outcomes = run.Cards.OrderBy(c => c.Order).Where(c => verdicts.ContainsKey(c.Id)).Select(c =>
        {
            var v = verdicts[c.Id];
            return new ProbeOutcome(c.Id, exercises[c.ExerciseId].Title, v.Prompt, v.Expected, c.GivenAnswer, v.WasCorrect,
                v.GapIndex);
        }).ToList();
        return new Outcome<ProbeResult>(new ProbeResult(run.Id, classTestId, run.Day, run.GradedCount, run.CorrectCount,
            PercentOf(run), GradeOf(run, key), run.GradedCount > 0 && firstOfDay == run.Id, outcomes));
    }

    // A round without a single graded card (its exercises were edited since the start) measured nothing: it has no share
    // and no grade, rather than a worst grade the child never wrote.
    private static int? PercentOf(ProbeRun run) =>
        run.GradedCount == 0 ? null : (int)Math.Round(100m * run.CorrectCount / run.GradedCount, MidpointRounding.AwayFromZero);

    // The grade from the exact share, not the rounded percentage: a share just under a bound must not be rounded over it.
    private static int? GradeOf(ProbeRun run, IReadOnlyList<decimal> key) => run.GradedCount == 0
        ? null
        : GradeKey.ShareToGrade(run.CorrectCount, run.GradedCount, key);

    // The card the round asks now: the first one not yet answered. Read by order rather than by the cursor, because a card
    // can vanish mid-round (its exercise deleted) and leave a gap the cursor would stop at.
    private static ProbeCard? CurrentCard(ProbeRun run) =>
        run.Cards.Where(c => !c.Answered).OrderBy(c => c.Order).FirstOrDefault();

    private const int SqliteUniqueViolation = 2067;

    private const string StaleDetail = "This mock exam round was started on an earlier day; start a new one.";

    // An open round from an earlier day is not continued: its questions were seen then, and finished now it would stand as
    // that day's forecast with answers looked up since. It is removed, like a start removes it.
    private async Task<bool> DiscardIfStaleAsync(ProbeRun run, CancellationToken ct)
    {
        if (run.Day == learningDay.Today) return false;
        db.ProbeRuns.Remove(run);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A parallel call removed it first - gone either way.
            db.ChangeTracker.Clear();
        }
        return true;
    }

    private Task<ProbeRun?> OpenRunAsync(int classTestId, CancellationToken ct) =>
        db.ProbeRuns.Include(r => r.Cards).FirstOrDefaultAsync(r => r.KlassenarbeitId == classTestId && r.CompletedAt == null, ct);

    private Task<ProbeRun?> RunOfAsync(int childId, int classTestId, int runId, CancellationToken ct) =>
        db.ProbeRuns.Include(r => r.Cards)
            .FirstOrDefaultAsync(r => r.Id == runId && r.KlassenarbeitId == classTestId && r.Klassenarbeit!.ChildId == childId, ct);

    /// <summary>
    /// Whether a round over the class test's bundle would find a card to ask (B-1754): the start's own candidate rule,
    /// stopped at the first card, so the child's class-test card offers the mock exam exactly where it can start.
    /// </summary>
    public async Task<bool> HasCheckableCardAsync(int classTestId, CancellationToken ct) =>
        (await CandidatesAsync(classTestId, firstOnly: true, ct)).Count > 0;

    private sealed record Candidate(Exercise Exercise, int ItemIndex, int Stage, string Hash);

    // Every card of the bundle a round may ask: each item of a bundle exercise at the exercise's checked stage, where the
    // card's own ceiling leaves it typed. A set-graded list has no single card to ask, and an exercise without a checked
    // stage has nothing the server could grade (B-249 point 8). With firstOnly the search ends at the first card - the
    // readiness asks on every load of the start page and needs no more than that.
    private async Task<List<Candidate>> CandidatesAsync(int classTestId, bool firstOnly, CancellationToken ct)
    {
        var ids = await ClassTestBundle.ExerciseIdsAsync(db, [classTestId], ct);
        var exercises = await db.Exercises.AsNoTracking().Where(e => ids.Contains(e.Id)).OrderBy(e => e.Id).ToListAsync(ct);
        var pool = new List<Candidate>();
        foreach (var exercise in exercises)
        {
            if (registry.ByKey(exercise.Type) is not { } type || type.GradesAsSet(exercise.ConfigJson)) continue;
            // Vocabulary is asked typed as in the position test's last form; other types at their fixed checked stage.
            int? stage = exercise.Type == ExerciseTypeKeys.Vocabulary ? (int)TestStage.FreeText
                : ExtraTrainingService.FixedCheckedStage(exercise, type);
            if (stage is not { } checkedStage) continue;
            var items = await content.ItemsOfAsync(exercise, ct: ct);
            var hash = ExtraTrainingService.ContentFingerprint(exercise, items);
            foreach (var item in items)
                if (type.IsTypedStage(type.CardCeiling(item, checkedStage)))
                {
                    pool.Add(new Candidate(exercise, item.Index, checkedStage, hash));
                    if (firstOnly) return pool;
                }
        }
        return pool;
    }

    // The round as the child sees it: the counts and the card at the cursor, without its solution and without a hint.
    private async Task<ProbeRunResponse> StateAsync(ProbeRun run, CancellationToken ct)
    {
        ProbeCardView? view = null;
        var skipped = false;
        while (view is null && CurrentCard(run) is { } card)
        {
            var exercise = await db.Exercises.AsNoTracking().Include(e => e.SeriesUnit).ThenInclude(u => u!.Series)
                .FirstOrDefaultAsync(e => e.Id == card.ExerciseId, ct);
            if (exercise is not null && registry.ByKey(exercise.Type) is { } type)
            {
                var items = await content.ItemsOfAsync(exercise, ct: ct);
                if (items.FirstOrDefault(i => i.Index == card.ItemIndex) is { } raw)
                {
                    view = new ProbeCardView(card.Id, card.Order, exercise.Title, card.Stage,
                        BuildCard(run.Id, card, exercise, type, items, raw));
                    break;
                }
            }
            // The card's item was removed since the start: it cannot be asked, so it is passed without an answer and
            // stays ungraded at the submit - otherwise the round would stand still at it.
            card.Answered = true;
            run.Cursor++;
            skipped = true;
        }
        if (skipped)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                // A parallel call passed the same cards first; the answer below still reads this request's view.
                db.ChangeTracker.Clear();
            }
        }
        return new ProbeRunResponse(run.Id, run.KlassenarbeitId, run.Day, run.Cards.Count, run.Cards.Count(c => c.Answered), view);
    }

    // One card at its stage, capped by its own ceiling - the projection the mixed review and the practice use, so the
    // grading reads the form the child saw. The hint is withheld: exam conditions (B-249 point 2).
    private static ExtraCard BuildCard(int runId, ProbeCard card, Exercise exercise, IExerciseType type,
        IReadOnlyList<ContentItem> items, ContentItem raw)
    {
        var stage = type.CardCeiling(raw, card.Stage);
        var staged = PositionPlayService.AtStage(type, items, stage);
        var item = type.CardForStage(raw, stage);
        var f = PositionPlayService.CardFacets(exercise.ConfigJson, staged, item, type, stage, typed: true, runId);
        var rng = new Random(card.Id);
        var choices = f.Choices is { } c ? c.OrderBy(_ => rng.Next()).ToList() : null;
        return new ExtraCard(item.Index, f.Prompt, f.GapIndex, Hint: null, f.AnswerLength, f.Reveal, f.RevealAlternatives,
            choices, f.AudioUrl, f.Passage, f.AnyOrder, f.Decoding, f.AnswerPattern, f.LetterTiles, f.CueBox, CoinsPerHit: 0,
            f.DictationSpokenAnswer, f.DictationLang, PositionPlayService.KeyboardLangOf(exercise), f.SetAnswer, f.AnswerFields,
            f.AnswerPatterns);
    }
}
