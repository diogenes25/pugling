using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// Final test of a single study plan position (new model): tests the content of ONE exercise.
/// Content comes from the exercise config (<see cref="ExerciseContentProvider"/>), grading is type-neutral
/// against the item solution. Passing is measured against <see cref="PlanPosition.GoalThreshold"/> (default 80 %).
/// The points for passing (per-position goal) follow in the goal/points engine (stage 4); here the
/// attempt already counts for metric-based missions (e.g. "tests passed").
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/study-plans/{planId:int}/positions/{positionId:int}/tests")]
[Tags("Student – Position Tests")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(PlanOwnershipFilter))]
public class PositionTestsController(PuglingDbContext db, PositionPlayService play,
    PositionProgressService progress, GamificationService gamification, AnswerGrader grader,
    ItemProgressService itemProgress, DailyBoxService dailyBox, TimeProvider time, LearningDay learningDay,
    AnswerErrorClassifier classifier, LedgerRunScope ledgerRun, LootService loot) : ControllerBase
{
    // No default for `ct`: it would make the call site look correct while the client's cancellation fizzles
    // out - neither CA2016 nor the guard sees an omitted optional argument.
    private Task<StudyPlan?> GetPlan(int planId, CancellationToken ct) =>
        db.StudyPlans.FirstOrDefaultAsync(p => p.Id == planId, ct);

    private Task<PlanPosition?> GetPosition(int planId, int positionId, CancellationToken ct) =>
        db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.SeriesUnit).ThenInclude(u => u!.Series)
            // B-848: the played prerequisite, with its series for the keyboard language like the target.
            .Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites!).ThenInclude(e => e.SeriesUnit)
            .ThenInclude(u => u!.Series)
            .FirstOrDefaultAsync(p => p.Id == positionId && p.StudyPlanId == planId, ct);

    // B-880: the father's level change has overtaken the attempt; its questions are another exercise's.
    private static bool IsStale(PlanPosition pos, TestAttempt attempt) =>
        PositionPlayService.IsOvertaken(pos, attempt.BuildLevel, attempt.Day);

    private ActionResult StaleAttempt() =>
        this.ProblemWithCode(ApiErrors.NotFound, "This test belongs to a level the position no longer plays.");

    // B-1442: the attempts this caller may drive. Under a "view as child" token only this supervisor's own impersonated
    // attempts - never the child's open one, which the resume below would otherwise hand over, nor another supervisor's
    // view; every other caller sees the child's attempts (the model's query filter hides the impersonated ones).
    private IQueryable<TestAttempt> Attempts => User.IsImpersonating()
        ? db.TestAttempts.IgnoreQueryFilters().OwnViewAttempts(User.AccountId())
        : db.TestAttempts;

    private Task<TestAttempt?> LoadAttempt(int planId, int positionId, int attemptId, CancellationToken ct) =>
        Attempts.Include(t => t.Results)
            .FirstOrDefaultAsync(t => t.Id == attemptId && t.StudyPlanId == planId && t.PlanPositionId == positionId, ct);

    // B-625: the fields the card showed, from the form it was asked in - the same rule as the card itself.
    private static IReadOnlyList<string>? FieldPartsOf(Exercise played, IExerciseType type, IReadOnlyList<ContentItem> items,
        ContentItem item, int stage) =>
        PositionPlayService.FieldParts(PositionPlayService.ConfigOf(played), PositionPlayService.AtStage(type, items, stage), item,
            type, stage);

    private static TestItem ToItem(Exercise exercise, IReadOnlyList<ContentItem> items, ContentItem item,
        IExerciseType type, int stage, bool typed, int attemptId)
    {
        // Shared anti-cheat projection (reveal/length/choices/audio per stage) - the same rule as the
        // practice card, minus the hint: the exam measures (B-544). The passage stays: on a "translation +" cloze stage
        // the meaning is the task's material (B-1540), not a tip. The image is deliberately left out: the exam renders none, and asking for one would
        // freeze the child's motif choice as a side effect of taking a test (see MediaSelector).
        var f = PositionPlayService.CardFacets(PositionPlayService.ConfigOf(exercise), items, item, type, stage, typed, attemptId);
        return new TestItem(item.Index, f.Prompt, stage, f.Reveal, f.AnswerLength, f.Choices, f.AudioUrl,
            f.GapIndex, f.Passage, f.AnyOrder, type.Key, f.RevealAlternatives, f.AnswerPattern, f.Decoding, f.LetterTiles,
            f.CueBox, f.DictationSpokenAnswer, f.DictationLang, PositionPlayService.KeyboardLangOf(exercise), f.SetAnswer, f.AnswerFields, f.AnswerPatterns);
    }

    // The stage a question was frozen at on start (B-476); the attempt's stage for a row that carries none of its own.
    private static int StageAt(TestAttempt attempt, int index) =>
        attempt.Results.FirstOrDefault(r => r.ItemIndex == index)?.StageValue ?? attempt.StageValue;

    /// <summary>
    /// The entries already credited within this attempt – the rows that carry an atom and were answered
    /// correctly. This is the set-mode counterpart to the practice path's "named today": inside one exam the
    /// attempt itself is the period, and its results already record every answer, so no extra state is needed.
    /// </summary>
    private static HashSet<int> CreditedEntries(TestAttempt attempt) =>
        [.. attempt.Results.Where(r => r.WasCorrect && r.ItemIndex is not null).Select(r => r.ItemIndex!.Value)];

    /// <summary>
    /// Books one answer of a set-graded exercise: it credits the first entry still open (and
    /// <paramref name="credited"/> grows by it), or – matching nothing – becomes a <b>wrong mention</b>, a
    /// result row without an atom (<see cref="TestItemResult.ItemIndex"/> is nullable for exactly this). A
    /// wrong mention must never be attributed to the card that carried it: that row still stands for an entry
    /// the child may yet name.
    ///
    /// Shared by the step-wise <see cref="Answer"/> and the bulk <see cref="Submit"/>, because a second copy of
    /// this rule is how the two paths would drift apart.
    /// </summary>
    private async Task CreditSetAnswerAsync(TestAttempt attempt, IReadOnlyList<ContentItem> items,
        HashSet<int> credited, string? given, CancellationToken ct)
    {
        if (PositionPlayService.MatchOpenEntry(items, attempt.Order.Where(i => !credited.Contains(i)), given, grader)
                is { } hit
            && attempt.Results.FirstOrDefault(r => r.ItemIndex == hit) is { } hitRow)
        {
            hitRow.GivenAnswer = given;
            hitRow.WasCorrect = true;
            credited.Add(hit);
            return;
        }
        // A blank answer is a skipped card, not a mention: it names nothing, the result screen would drop it
        // again, and a child clicking through a 16-entry list would leave sixteen empty rows behind.
        if (string.IsNullOrWhiteSpace(given)) return;
        // B-732: a wrong mention is typed and wrong - its kind is measured against the entries still open.
        var kind = await classifier.ClassifyMentionAsync(items, attempt.Order.Where(i => !credited.Contains(i) && i < items.Count),
            given, ct);
        attempt.Results.Add(new TestItemResult { ItemIndex = null, StageValue = attempt.StageValue, GivenAnswer = given, ErrorKind = kind });
    }

    /// <summary>
    /// Starts a test attempt for the position. The class-test mode is strictly server-driven: the start
    /// freezes the question order and returns only the metadata – the client fetches questions one at a time
    /// via <see cref="Next"/> and answers them via <see cref="Answer"/> (no going back, feedback only on
    /// <see cref="Submit"/>).
    /// </summary>
    [HttpPost]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttemptResponse>> Start(int planId, int positionId, StartTestDto dto, CancellationToken ct = default)
    {
        var plan = await GetPlan(planId, ct);
        if (plan is null) return NotFound();
        // The test plays the exercise of its day (B-849): a level raised today is played from tomorrow.
        var today = learningDay.Today;
        var day = dto.Day ?? today;
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, day) is not { } played) return NotFound();

        var items = await play.ItemsOfAsync(pos, day, ct: ct);
        var poolSize = play.PoolSize(pos, day, items.Count);
        if (poolSize == 0) return this.ProblemWithCode(ApiErrors.NoCheckableContent, "The exercise contains no checkable content.");

        if (dto.Day is { } dd && dd != today && !User.IsSupervisor()) return Forbid();
        // Anti-cheat: the child may only test its active, running plan (see the practice start).
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");

        // The child does not walk out of a running attempt and gets only a limited number per day.
        // The supervisor stays exempt: they use the endpoint for preview/catch-up with a stage of their own.
        // Both queries therefore ignore supervisor attempts (see TestAttempt.BySupervisor) - they belong to a
        // different actor under different rules and must not leak into the child's day.
        if (User.IsStudent())
        {
            // Resume instead of creating anew: cursor and order are persisted. Without that, an accidental
            // reload would burn one of the scarce attempts - the cap would then punish bad luck instead of farming.
            // An attempt a level change has overtaken is not resumed: its questions can no longer be answered (IsStale),
            // so handing it back would lock the child out of the test for the day. The level check runs in memory.
            if ((await Attempts.AsNoTracking()
                    .Where(t => t.PlanPositionId == positionId && t.Day == day && t.CompletedAt == null && !t.BySupervisor)
                    .OrderBy(t => t.Id)
                    .ToListAsync(ct))
                .FirstOrDefault(t => !IsStale(pos, t)) is { } open)
                return new AttemptResponse(open.Id, planId, positionId, open.Day, open.StageValue, open.TotalItems);

            // The START is counted, not the submission - by the same count the practice screen shows (B-522).
            if (await progress.TestAttemptsLeftAsync(positionId, day, forSupervisor: false, ct) == 0)
                return this.ProblemWithCode(ApiErrors.TestAttemptsExhausted,
                    "No test attempts left for today. Ask your parent.");
        }

        // Stage: only the supervisor may choose it freely; for the child the day's schedule/position stage applies.
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var explicitStage = User.IsSupervisor() && dto.Stage is not null;
        // A learn card is never tested (B-598, decision 9): it shows the solution. Its day - or the supervisor's pick of it -
        // is tested at the station's target.
        var stage = PositionPlayService.TestTargetStage(type, pos,
            explicitStage ? dto.Stage!.Value : PositionPlayService.StageForDay(pos, plan, day, type), day);
        // A free display stage (B-96) has no question to grade - a test without a question is not a test,
        // regardless of who requests it (student schedule or supervisor preview).
        if (type.IsDisplayOnlyStage(stage))
            return this.ProblemWithCode(ApiErrors.StageNotTestable, "This stage is a free display stage and cannot be tested.");
        var typed = type.IsTypedStage(stage);

        // The test is a position check: test the contents already introduced, otherwise the whole pool
        // (it does not block when practice has nothing "due" yet).
        var exerciseId = PositionPlayService.PlayedExerciseId(pos, day);
        var atomProgress = await db.PositionItemProgress
            .Where(p => p.PlanPositionId == positionId && p.ExerciseId == exerciseId && p.ItemIndex < poolSize)
            .ToDictionaryAsync(p => p.ItemIndex, ct);
        var introduced = atomProgress.Values.Where(p => p.IntroducedAt != null).Select(p => p.ItemIndex).ToList();
        // With a daily dose (B-04) the test checks the day's portion; otherwise everything introduced.
        var (dose, metElsewhere) = await play.TaskDoseAsync(pos, day, ct);
        var pool = dose is { } d
            ? PositionPlayService.DailyTestPortion(d, poolSize, atomProgress.Values, day, learningDay, metElsewhere,
                await play.NewContentFirstAsync(pos, day, ct))
            : introduced.Count > 0 ? introduced : Enumerable.Range(0, poolSize).ToList();
        // FREEZE the examination order per the position's strategy (strictly server-driven, no going back).
        var order = PositionPlayService.OrderIndices(pool.Select(i => (i, atomProgress.GetValueOrDefault(i))), pos.OrderStrategy);

        var attempt = new TestAttempt
        {
            StudyPlanId = planId,
            PlanPositionId = positionId,
            Day = day,
            StageValue = stage,
            StartedAt = time.GetUtcNow().UtcDateTime,
            Graded = typed,
            BuildLevel = PositionPlayService.ExaminedBuildLevel(pos, day),
            // Stamp the actor: everything below the child's rules (resume, attempt cap) keys off it.
            BySupervisor = !User.IsStudent(),
            Impersonated = User.IsImpersonating(),
            ImpersonatorAccountId = User.IsImpersonating() ? User.AccountId() : null,
            TotalItems = pool.Count,
            Order = [.. order],
            // The exercise sits on the attempt (through the position), not on every result row: ContentId was
            // an FK-less copy of PlanPosition.ExerciseId that nobody read.
            // Each question frozen at its own rung (B-476); a stage the supervisor picks for a preview holds for all - up to
            // the card's own ceiling (B-597), which no path lifts.
            Results = order.Select(i => new TestItemResult
            {
                ItemIndex = i,
                StageValue = explicitStage ? type.CardCeiling(items[i], stage) : PositionPlayService.TestItemStage(type, pos,
                    stage, atomProgress.GetValueOrDefault(i)?.Box,
                    atomProgress.GetValueOrDefault(i)?.IntroducedAt ?? day, day, items[i]),
            }).ToList(),
        };
        db.TestAttempts.Add(attempt);
        // Under a dose the child's test introduces its cold portion at the start (see DailyTestPortion) - the room of
        // the day is counted from it. Without a dose a cold word is introduced when the child answers it
        // (IntroduceAnsweredAsync). Either way its week of ladder starts on the test day, as the stage above assumes.
        // The supervisor's preview must not move the child's learning state.
        if (dose is not null && User.IsStudent())
            await play.IntroduceAsync(pos, pool.Where(i => !introduced.Contains(i)), day, ct);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { planId, positionId, attemptId = attempt.Id },
            new AttemptResponse(attempt.Id, planId, positionId, day, stage, attempt.TotalItems));
    }


    /// <summary>
    /// Returns the current test question at the cursor position (one-at-a-time, no going back). Items removed
    /// since the start are skipped. At the end of the order, <see cref="TestNextResponse.Done"/> is returned.
    /// </summary>
    [HttpGet("{attemptId:int}/next")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TestNextResponse>> Next(int planId, int positionId, int attemptId, CancellationToken ct = default)
    {
        var attempt = await LoadAttempt(planId, positionId, attemptId, ct);
        if (attempt is null) return NotFound();
        if (attempt.CompletedAt is not null)
            return new TestNextResponse(null, true, attempt.Cursor, attempt.TotalItems);
        var plan = (await GetPlan(planId, ct))!;
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, attempt.Day) is not { } played) return NotFound();
        if (IsStale(pos, attempt)) return StaleAttempt();

        var items = await play.ItemsOfAsync(pos, attempt.Day, ct: ct);
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var cursor = PositionPlayService.SkipRemoved(attempt.Order, attempt.Cursor, items.Count);
        if (cursor != attempt.Cursor) { attempt.Cursor = cursor; await db.SaveChangesAsync(ct); }
        if (cursor >= attempt.Order.Count) return new TestNextResponse(null, true, cursor, attempt.TotalItems);

        var index = attempt.Order[cursor];
        var stage = StageAt(attempt, index);
        // B-597: the question in the form its stage asks it - the same form Answer and Submit grade.
        var staged = PositionPlayService.AtStage(type, items, stage);
        var item = ToItem(played, staged, staged[index], type, stage, type.IsTypedStage(stage), attempt.Id);
        return new TestNextResponse(item, false, cursor, attempt.TotalItems);
    }


    /// <summary>
    /// Accepts the answer to the current test question, grades it server-side (and logs
    /// the plan-wide item progress), but does NOT return correctness (real class test:
    /// feedback only on <see cref="Submit"/>). Always addresses the cursor question – the client cannot
    /// bypass the order. The cursor then advances one question.
    /// </summary>
    [HttpPost("{attemptId:int}/answer")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AnswerAck>> Answer(int planId, int positionId, int attemptId, AnswerDto dto, CancellationToken ct = default)
    {
        // B-1691: the first answer to a cold word creates its progress row. Two at once stand on the same question and both
        // add it; the loser is worked out again from the stored state. The winner has already answered that question, so the
        // loser only acknowledges the cursor. Once: a retry that loses again is a 500.
        if (await AnswerOnceAsync(planId, positionId, attemptId, dto, retryOf: null, ct) is { } answered) return answered;
        db.ChangeTracker.Clear();
        return await AnswerOnceAsync(planId, positionId, attemptId, dto, retryOf: askedCursor, ct)
            ?? throw new InvalidOperationException("Testantwort verlor das Einfügen zweimal in Folge.", lostSave);
    }

    /// <summary>The save error of the last lost attempt, the inner exception when the retry loses too.</summary>
    private DbUpdateException? lostSave;

    /// <summary>The cursor the last attempt graded at - the question a lost answer was meant for.</summary>
    private int askedCursor;

    /// <summary>
    /// One attempt at <see cref="Answer"/>: <c>null</c> when its save lost a concurrent insert (<see cref="SaveRace"/>).
    /// <paramref name="retryOf"/> is the cursor the lost attempt graded at; once the winner has moved past it, the retry only
    /// acknowledges the current cursor.
    /// </summary>
    private async Task<ActionResult<AnswerAck>?> AnswerOnceAsync(int planId, int positionId, int attemptId, AnswerDto dto,
        int? retryOf, CancellationToken ct)
    {
        var attempt = await LoadAttempt(planId, positionId, attemptId, ct);
        if (attempt is null) return NotFound();
        if (attempt.CompletedAt is not null) return this.ProblemWithCode(ApiErrors.TestAlreadySubmitted, "The test has already been submitted.");
        var plan = (await GetPlan(planId, ct))!;
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, attempt.Day) is not { } played) return NotFound();
        if (IsStale(pos, attempt)) return StaleAttempt();
        // B-625: the fields of a card with several parts are graded and stored as one joined text.
        dto = dto with { GivenAnswer = AnswerGrader.Joined(dto.GivenAnswer, dto.GivenParts) };

        var items = await play.ItemsOfAsync(pos, attempt.Day, ct: ct);
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var typed = type.IsTypedStage(attempt.StageValue);
        var cursor = PositionPlayService.SkipRemoved(attempt.Order, attempt.Cursor, items.Count);
        // The winner of the race already answered the question this answer was sent for. Grading it against the next
        // question would book an answer to a question the child never saw.
        if (retryOf is { } asked && cursor != asked)
            return new AnswerAck(cursor >= attempt.Order.Count, cursor, attempt.TotalItems);
        askedCursor = cursor;
        // B-1660: a copy of the answer just given (double tap, a second tab) is acknowledged, not graded against the question
        // now under the cursor. Only the last answered question counts as a copy: the client may omit the index (it binds to 0), and
        // a set-graded exercise decides the entry by the answer, not by the card.
        if (cursor > 0 && attempt.Order[cursor - 1] == dto.ItemIndex && !(typed && type.GradesAsSet(PositionPlayService.ConfigOf(played))))
            return new AnswerAck(cursor >= attempt.Order.Count, cursor, attempt.TotalItems);
        if (cursor < attempt.Order.Count)
        {
            var index = attempt.Order[cursor];
            // Graded in the form the question was asked in (B-476, B-597), not the attempt's target.
            var item = type.CardForStage(items[index], StageAt(attempt, index));
            var itemTyped = type.IsTypedStage(StageAt(attempt, index));
            // Set-graded exercise (an unordered list): the answer decides which entry it credits, not the card
            // it arrived on - any entry not yet credited in this attempt counts. A repeat therefore matches
            // nothing and is a wrong mention, exactly as the catalog check consumes a mention (B-77/E1, E2, E4).
            if (typed && type.GradesAsSet(PositionPlayService.ConfigOf(played)))
            {
                await CreditSetAnswerAsync(attempt, items, CreditedEntries(attempt), dto.GivenAnswer, ct);
                await IntroduceAnsweredAsync(pos, attempt, [index], ct);
            }
            else
            {
                var result = attempt.Results.FirstOrDefault(r => r.ItemIndex == index);
                var correct = itemTyped
                    ? grader.GradeTyped(dto.GivenAnswer, item, FieldPartsOf(played, type, items, item, StageAt(attempt, index)),
                        accentLenient: false).Correct
                    : dto.WasKnown ?? false;
                if (result is not null)
                {
                    result.GivenAnswer = dto.GivenAnswer;
                    result.WasCorrect = correct;
                    result.ErrorKind = itemTyped
                        ? await classifier.ClassifyAsync(type, PositionPlayService.ConfigOf(played),
                            PositionPlayService.AtStage(type, items, StageAt(attempt, index)), item, StageAt(attempt, index),
                            dto.GivenAnswer, correct, FieldPartsOf(played, type, items, item, StageAt(attempt, index)), ct)
                        : null;
                }
                await IntroduceAnsweredAsync(pos, attempt, [index], ct);
                if (correct) await ImprintAnsweredAsync(pos, attempt, type, index, StageAt(attempt, index), ct);
            }
            // Deliberately NO cross-plan recording here: item progress and history are written ONCE on
            // completion (submit), so that aborted/repeated attempts do not distort the learning state
            // (otherwise every intermediate answer would count permanently, even without a submission).
            cursor++;
        }
        attempt.Cursor = PositionPlayService.SkipRemoved(attempt.Order, cursor, items.Count);
        if ((lostSave = await SaveRace.TrySaveAsync(db, ct)) is not null) return null;
        return new AnswerAck(attempt.Cursor >= attempt.Order.Count, attempt.Cursor, attempt.TotalItems);
    }


    /// <summary>
    /// Introduces the words a child answers in its test (B-476, decision 7): the first contact counts, in practice or
    /// test, so a word the test asks cold starts its week of ladder that day. Only an answer counts, not the start - a
    /// start alone would mark the whole pool as new words (paying <see cref="ProgressMetric.NewWords"/> missions) and
    /// start the ladder of words the child never saw. Under a dose the start has introduced the portion already, so
    /// this finds nothing left to do there. The supervisor's preview introduces nothing. The caller saves.
    /// </summary>
    private async Task IntroduceAnsweredAsync(PlanPosition pos, TestAttempt attempt, IEnumerable<int> indices,
        CancellationToken ct)
    {
        if (attempt.BySupervisor || !User.IsStudent()) return;
        await play.IntroduceAsync(pos, indices, attempt.Day, ct);
    }

    /// <summary>
    /// B-643 (decision 1): a word typed right in the free field of the test is written from memory without help - it is
    /// imprinted, as by the learn card's recall. Any easier form (letter boxes, choice) imprints nothing. The child's own
    /// answer only, like the introduction. The caller saves.
    /// </summary>
    private async Task ImprintAnsweredAsync(PlanPosition pos, TestAttempt attempt, IExerciseType type, int index, int stage,
        CancellationToken ct)
    {
        if (attempt.BySupervisor || !User.IsStudent() || type.EaseLadder.Count == 0 || stage != type.EaseLadder[0]) return;
        var prog = await play.ProgressForAsync(pos, attempt.Day, index, ct);
        prog.ImprintedAt ??= attempt.Day;
    }

    /// <summary>A test attempt together with individual results.</summary>
    [HttpGet("{attemptId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttemptDetail>> Get(int planId, int positionId, int attemptId, CancellationToken ct = default)
    {
        var a = await LoadAttempt(planId, positionId, attemptId, ct);
        if (a is null) return NotFound();
        // Only rows that carry an atom: a set-mode wrong mention has none, and `?? 0` would report it as an
        // answer to the first entry. The mentions themselves belong to the child's result screen
        // (SubmitResponse), not to this per-item view.
        return new AttemptDetail(a.Id, a.StudyPlanId, positionId, a.Day, a.StageValue, a.StartedAt, a.CompletedAt,
            a.TotalItems, a.CorrectItems, a.ScorePercent, a.Passed,
            a.Results.Where(r => r.ItemIndex is not null).OrderBy(r => r.ItemIndex)
                .Select(r => new ItemResultDto(r.ItemIndex!.Value, r.GivenAnswer, r.WasCorrect, r.HintsUsed)).ToList(),
            a.CorrectedItems, a.PassedAfterCorrection);
    }


    /// <summary>
    /// Concludes the attempt and returns the result (incl. solutions). In class-test mode the answers were
    /// already graded step by step via <see cref="Answer"/>; here only aggregation happens. If exceptionally a
    /// <paramref name="dto"/> with answers is passed (bulk submission), these are still graded server-side.
    /// </summary>
    [HttpPost("{attemptId:int}/submit")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmitResponse>> Submit(int planId, int positionId, int attemptId, SubmitDto dto, CancellationToken ct = default)
    {
        var attempt = await LoadAttempt(planId, positionId, attemptId, ct);
        if (attempt is null) return NotFound();
        if (attempt.CompletedAt is not null) return this.ProblemWithCode(ApiErrors.TestAlreadySubmitted, "The test has already been submitted.");
        var plan = (await GetPlan(planId, ct))!;
        // Anti-cheat: the child must not complete and score a plan that has since been deactivated or expired
        // through an open test attempt either (the supervisor stays exempt).
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, attempt.Day) is not { } played) return NotFound();
        if (IsStale(pos, attempt)) return StaleAttempt();

        var items = await play.ItemsOfAsync(pos, attempt.Day, ct: ct);
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var typed = type.IsTypedStage(attempt.StageValue);

        var setMode = typed && type.GradesAsSet(PositionPlayService.ConfigOf(played));

        // Bulk submission (legacy/fallback): only GRADE the answers passed in (recording follows once below).
        // In the class-test flow the list is empty - the results already stand from the step-wise /answer calls.
        if (dto.Answers is { Count: > 0 } bulk)
        {
            if (setMode)
            {
                // A set in one go: the answers are walked in the order they were given, each crediting the first
                // entry still open. Same rule as the step-wise path - the index they carry is meaningless here.
                // Capped at the number of cards: every answer beyond that could only ever be a wrong mention,
                // and each one writes a row. The step-wise path is bounded by the cursor; this one is bounded
                // by nothing but the request body, so a client could turn one submission into a hundred
                // thousand rows.
                var credited = CreditedEntries(attempt);
                foreach (var answer in bulk.Take(attempt.Order.Count))
                    await CreditSetAnswerAsync(attempt, items, credited, answer.GivenAnswer, ct);
            }
            else
            {
                // Indexed assignment, not ToDictionary: a duplicate itemIndex in the body is a client mistake
                // worth a 400 at most, and ToDictionary answered it with an unhandled 500. The last mention
                // wins, as everywhere else answers are folded by index.
                var answers = new Dictionary<int, AnswerDto>();
                foreach (var a in bulk) answers[a.ItemIndex] = a with { GivenAnswer = AnswerGrader.Joined(a.GivenAnswer, a.GivenParts) };
                foreach (var result in attempt.Results)
                {
                    // The item may have been removed/reordered since the test started (item CRUD); skip indexes that
                    // no longer exist instead of running out of range or grading the wrong word. A row without an
                    // index is skipped too: it can only be a wrong mention from a set-mode answer (the exercise's
                    // `Ordered` flag can be flipped mid-attempt), and it belongs to no entry.
                    if (result.ItemIndex is not { } index || index < 0 || index >= items.Count) continue;
                    if (!answers.TryGetValue(index, out var answer)) continue;
                    await IntroduceAnsweredAsync(pos, attempt, [index], ct);
                    var item = type.CardForStage(items[index], result.StageValue);
                    result.GivenAnswer = answer.GivenAnswer;
                    result.WasCorrect = type.IsTypedStage(result.StageValue)
                        ? grader.GradeTyped(answer.GivenAnswer, item,
                            FieldPartsOf(played, type, items, item, result.StageValue), accentLenient: false).Correct
                        : answer.WasKnown ?? false;
                    result.ErrorKind = type.IsTypedStage(result.StageValue)
                        ? await classifier.ClassifyAsync(type, PositionPlayService.ConfigOf(played),
                            PositionPlayService.AtStage(type, items, result.StageValue), item, result.StageValue,
                            answer.GivenAnswer, result.WasCorrect, FieldPartsOf(played, type, items, item, result.StageValue), ct)
                        : null;
                    if (result.WasCorrect) await ImprintAnsweredAsync(pos, attempt, type, index, result.StageValue, ct);
                }
            }
        }

        // Only rows that carry an item which still exists (not deleted mid-test) count - for result cards,
        // recording AND the score. A row WITHOUT an item is a wrong mention (set mode): it must not become
        // "entry 0" here, or it would score against the first entry and depress the percentage twice.
        var scorable = attempt.Results
            .Where(r => r.ItemIndex is { } i && i >= 0 && i < items.Count)
            .OrderBy(r => r.ItemIndex)
            .ToList();
        var wrongMentions = attempt.Results
            .Where(r => r.ItemIndex is null && !string.IsNullOrWhiteSpace(r.GivenAnswer))
            .Select(r => r.GivenAnswer!)
            .ToList();

        // Build the result cards and write the cross-plan item progress/history exactly ONCE per completed
        // attempt (not per intermediate answer) - idempotency against abort/repeat.
        var outcomes = new List<ItemOutcome>(scorable.Count);
        foreach (var r in scorable)
        {
            // Non-null by the filter above - the coalescing that used to stand here would have hidden a wrong
            // mention as an answer to entry 0.
            var index = r.ItemIndex!.Value;
            // B-597: the result shows the question as it was asked, and its neighbours in the same language.
            var staged = PositionPlayService.AtStage(type, items, r.StageValue);
            var item = staged[index];
            // B-625: a card of several fields shows its verdict per field; a spelling label would name no field.
            var fieldParts = PositionPlayService.FieldParts(PositionPlayService.ConfigOf(played), staged, item, type, r.StageValue);
            var misspelled = !r.WasCorrect && type.IsTypedStage(r.StageValue) && fieldParts is null
                && grader.IsMisspelled(r.GivenAnswer, item, staged);
            var knowledge = await itemProgress.RecordAsync(plan.ChildId, PositionPlayService.PlayedExerciseId(pos, attempt.Day), item, r.WasCorrect, r.StageValue,
                type.IsTypedStage(r.StageValue) ? r.GivenAnswer : null, ItemReviewSource.Test, positionId, attempt.Day, countsForMastery: true,
                accentSlip: false, r.ErrorKind, ct: ct);
            // B-625: per field, recomputed from the stored joined text - the same grade the answer got.
            var fields = grader.GradeTyped(r.GivenAnswer, item, fieldParts, accentLenient: false).Fields;
            outcomes.Add(new ItemOutcome(index, item.Prompt, item.Answer, r.GivenAnswer, r.WasCorrect, item.GapIndex, misspelled, knowledge,
                fields));
        }

        var passPercent = PositionProgressService.TestPassPercent(pos);
        // The score is computed over the questions actually asked (still existing), not over the frozen start
        // count: an item deleted mid-test must not secretly lower the reachable score.
        attempt.TotalItems = scorable.Count;
        attempt.CorrectItems = scorable.Count(r => r.WasCorrect);
        attempt.ScorePercent = attempt.TotalItems == 0 ? 0
            : (int)Math.Round(100.0 * attempt.CorrectItems / attempt.TotalItems);
        attempt.Passed = attempt.ScorePercent >= passPercent;
        attempt.CompletedAt = time.GetUtcNow().UtcDateTime;
        // B-849, B-702: promotion and descent in the same save as the completion; the rules live in MoveBuildPath.
        PositionPlayService.MoveBuildPath(pos, attempt, learningDay.Today);

        // One completion per attempt (B-702): two submits of the same attempt at once both passed the check above, and
        // the second would count the attempt again towards a descent. The conditional update decides which one completes;
        // the transaction holds it together with the rest of the completion.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var completedAt = attempt.CompletedAt;
        if (await Attempts.Where(t => t.Id == attempt.Id && t.CompletedAt == null)
                .ExecuteUpdateAsync(u => u.SetProperty(t => t.CompletedAt, completedAt), ct) == 0)
            return this.ProblemWithCode(ApiErrors.TestAlreadySubmitted, "The test has already been submitted.");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        // B-1154: every credit the evaluations below book belongs to this attempt - stamped at the save.
        ledgerRun.Test(attempt.Id, plan.ChildId);
        // A test in the view as child (B-1442) books nothing: these evaluations save on their own.
        var chestEarned = false;
        if (!attempt.Impersonated)
        {
            // Book the position's goal points (idempotent) BEFORE the gamification, so that coin-based missions
            // already see the fresh credit.
            await progress.EvaluateAndAwardAsync(plan, attempt.Day, ct);
            // Also evaluate metric-based missions/awards (e.g. "tests passed") on test completion.
            await gamification.EvaluateAndAwardAsync(plan.ChildId, attempt.Day, ct);
            // The daily reward box: same occasion as the goal reward above, once the daily goals of all the child's active
            // plans are met (B-535, B-606) - not just those of the plan played here. Its result names the attempt that earned it.
            chestEarned = await dailyBox.EvaluateAndAwardAsync(plan.ChildId, attempt.Day, ct);
        }
        // An attempt completes once, so its loot is frozen here, after the evaluations - by a bulk update, because an
        // evaluator that lost a race clears the change tracker, which would detach the attempt.
        var (streakBefore, streakAfter) = await loot.StreaksAsync(plan.ChildId, attempt.Day, ct);
        await db.TestAttempts.Where(a => a.Id == attempt.Id).ExecuteUpdateAsync(u => u
            .SetProperty(a => a.LootStreakBefore, streakBefore)
            .SetProperty(a => a.LootStreakAfter, streakAfter)
            .SetProperty(a => a.LootChestEarned, chestEarned), ct);
        attempt.LootStreakBefore = streakBefore;
        attempt.LootStreakAfter = streakAfter;
        attempt.LootChestEarned = chestEarned;

        // The same count Start uses for the cap (B-522) - this attempt's own row was inserted at Start and is
        // completed by now, so it counts as used (1st of 2 -> remaining 1, 2nd -> 0). A supervisor attempt is
        // exempt from the cap, so the field is constant filler there.
        var attemptsRemaining = await progress.TestAttemptsLeftAsync(positionId, attempt.Day, attempt.BySupervisor, ct);

        // The wrong mentions ride along only where they exist: in set mode the outcomes above name what the
        // child FORGOT, and without this list what it actually typed would silently disappear.
        return new SubmitResponse(attempt.Id, attempt.StageValue, attempt.TotalItems, attempt.CorrectItems,
            attempt.ScorePercent, attempt.Passed, passPercent, outcomes, attemptsRemaining,
            wrongMentions.Count > 0 ? wrongMentions : null, await loot.OfTestAsync(attempt, plan.ChildId, ct));
    }
}
