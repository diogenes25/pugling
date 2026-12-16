using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// Practicing a single study plan position (new model): the child plays the content of ONE exercise,
/// progress runs per content atom via <see cref="PositionItemProgress"/>. Content comes from the
/// exercise config (<see cref="ExerciseContentProvider"/>), grading is type-neutral against the item solution.
/// Replaces the former plan-wide practice session.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/study-plans/{planId:int}/positions/{positionId:int}/practice-sessions")]
[Tags("Student – Position Practice")]
[Produces("application/json")]
[Authorize]
[ServiceFilter(typeof(PlanOwnershipFilter))]
public class PositionPracticeController(PuglingDbContext db, PositionPlayService play, ScoringService scoring,
    PositionProgressService progress, GamificationService gamification, AnswerGrader grader,
    ItemProgressService itemProgress, MediaSelector selector, ILogger<PositionPracticeController> logger,
    TimeProvider time, LearningDay learningDay, DailyBoxService dailyBox, AnswerErrorClassifier classifier,
    LedgerRunScope ledgerRun, LootService loot)
    : ControllerBase
{
    /// <summary>Upper bound of the seconds creditable per heartbeat (anti time cheat).</summary>
    private const int MaxHeartbeatSeconds = 120;

    // Not static (B-114 follow-up): Testable needs `progress`, and PlanPosition/StudyPlan are only
    // reliably present when the caller loaded them - see `GetSession`'s Includes and `Start`'s assignment.
    // `withAttempts` is false only for the heartbeat (B-522 review): it fires every few seconds, and the count costs a
    // query pair the child's screen never reads from that answer.
    private async Task<SessionResponse> MapAsync(PracticeSession s, bool withAttempts, CancellationToken ct) =>
        new(s.Id, s.StudyPlanId, s.PlanPositionId ?? 0, s.Day, s.StartedAt, s.EndedAt, s.ActiveSeconds,
            s.Reviews.Count, s.Mode, s.Cursor, s.Order.Count,
            s.PlanPosition is { } pos && pos.StudyPlan is { } plan && progress.IsTestable(pos, plan, s.Day),
            withAttempts ? await TestAttemptsLeftAsync(s, ct) : null,
            withAttempts ? await RemediationOfAsync(s, ct) : null);

    // B-635: the round count and the done tasks of a remediation position - its learn rounds up to this one, and the
    // tasks of the pool typed freely right. Skipped by the heartbeat like the attempts count.
    private async Task<RemediationState?> RemediationOfAsync(PracticeSession s, CancellationToken ct)
    {
        if (s.PlanPosition is not { Remediation: true } pos || s.Mode != PlayMode.Lern) return null;
        // Through Rounds: the view counts its own rounds, as the child counts the child's.
        var round = await Rounds.CountAsync(
            x => x.PlanPositionId == pos.Id && x.Mode == PlayMode.Lern && x.Id <= s.Id, ct);
        var total = play.PoolSize(pos, s.Day, (await play.ItemsOfAsync(pos, s.Day, ct: ct)).Count);
        var exerciseId = PositionPlayService.PlayedExerciseId(pos, s.Day);
        var done = await db.PositionItemProgress.CountAsync(p => p.PlanPositionId == pos.Id && p.ExerciseId == exerciseId
            && p.RemediationDoneAt != null && p.ItemIndex < total, ct);
        return new RemediationState(round, done, total);
    }

    // The same exemption as the exam start (PositionTestsController.Start): the cap binds every token with the student
    // role, so a token carrying both roles sees the count the start will enforce, not the supervisor's maximum.
    private async Task<int> TestAttemptsLeftAsync(PracticeSession s, CancellationToken ct) =>
        s.PlanPositionId is { } positionId
            ? await progress.TestAttemptsLeftAsync(positionId, s.Day, forSupervisor: !User.IsStudent(), ct)
            : 0;

    // No default for `ct`: it would make the call site look correct while the client's cancellation fizzles
    // out - neither CA2016 nor the guard sees an omitted optional argument.
    private Task<StudyPlan?> GetPlan(int planId, CancellationToken ct) =>
        db.StudyPlans.FirstOrDefaultAsync(p => p.Id == planId, ct);

    // The plan comes along because the imagery needs the child (the selection hangs on its profile).
    // B-661: the series comes along for the keyboard language of the cards.
    private Task<PlanPosition?> GetPosition(int planId, int positionId, CancellationToken ct) =>
        db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.SeriesUnit).ThenInclude(u => u!.Series)
            // B-848: the played prerequisite, with its series for the keyboard language like the target.
            .Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites!).ThenInclude(e => e.SeriesUnit)
            .ThenInclude(u => u!.Series)
            .Include(p => p.StudyPlan)
            .FirstOrDefaultAsync(p => p.Id == positionId && p.StudyPlanId == planId, ct);

    // B-881: the father's level change has overtaken the round; its frozen order names another exercise's cards.
    private ActionResult OvertakenRound() =>
        this.ProblemWithCode(ApiErrors.NotFound, "This round belongs to a level the position no longer plays.");

    // B-1442: the rounds this caller may drive. Under a "view as child" token only this supervisor's own impersonated
    // rounds - never the child's, which it would otherwise resume and move, nor another supervisor's view; every other
    // caller sees the child's rounds (the model's query filter hides the impersonated ones).
    private IQueryable<PracticeSession> Rounds => User.IsImpersonating()
        ? db.PracticeSessions.IgnoreQueryFilters().OwnViewRounds(User.AccountId())
        : db.PracticeSessions;

    private Task<PracticeSession?> GetSession(int planId, int positionId, int sessionId, CancellationToken ct) =>
        Rounds.Include(s => s.Reviews)
            .Include(s => s.PlanPosition!).ThenInclude(p => p.Exercise).ThenInclude(e => e!.Prerequisites)
            .Include(s => s.PlanPosition!).ThenInclude(p => p.StudyPlan)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.StudyPlanId == planId && s.PlanPositionId == positionId, ct);

    /// <summary>Starts a practice session for the position. Day only for backdating (father); otherwise today.</summary>
    [HttpPost]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SessionResponse>> Start(int planId, int positionId, StartPracticeDto dto, CancellationToken ct = default)
    {
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null) return NotFound();
        var today = learningDay.Today;
        // B-3600: an undefined numeric mode would fall into the non-learn branch; Info shows every solution of the pool at any time
        // (including never-introduced cards), so it is the supervisor's preview only - the child plays Lern, or Frei once the round is done.
        if (!Enum.IsDefined(dto.Mode)) return this.ProblemWithCode(ApiErrors.ValidationError, "Unknown play mode.");
        if (dto.Mode == PlayMode.Info && User.IsStudent()) return Forbid();
        if (dto.Day is { } d && d != today && !User.IsSupervisor())
            return Forbid(); // catching up on other days is for the supervisor only (anti-cheat).
        // Anti-cheat: the child may only play its active, running plan - no cherry-picking easy or expired
        // plans for comfortable points. The supervisor may play any time (preview/catch-up).
        if (User.IsStudent() && await GetPlan(planId, ct) is { } plan && !PositionPlayService.PlanPlayableForChild(plan, today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");

        var day = dto.Day ?? today;
        // B-635: an open remediation round of the day is continued, not replaced. A new round would bring a task the child
        // just made easier back as free text - quitting after seeing the solution and starting over would finish it.
        if (pos.Remediation && dto.Mode == PlayMode.Lern && await OpenRemediationRoundAsync(pos, day, ct) is { } open)
            return Ok(await MapAsync(open, withAttempts: true, ct));
        // Assigned directly (not reloaded via GetSession) so MapAsync() can compute Testable right away - pos
        // already carries Exercise + StudyPlan from GetPosition above.
        var session = new PracticeSession
        {
            StudyPlanId = planId,
            PlanPositionId = positionId,
            Day = day,
            BuildLevel = PositionPlayService.ExaminedBuildLevel(pos, day),
            Mode = dto.Mode,
            PlanPosition = pos,
            StartedAt = time.GetUtcNow().UtcDateTime,
            Impersonated = User.IsImpersonating(),
            ImpersonatorAccountId = User.IsImpersonating() ? User.AccountId() : null,
        };
        // Freeze the order ONCE (per the position's strategy) so that it does not shift during the run and
        // cursor (learn) and batch (info/offline) use the same stable sequence.
        // Info = free practice: the whole scope-filtered pool (no Leitner due date), so that already learned
        // words can be repeated too. Learn = only the cards due today.
        // A remediation round (B-635) is the list of tasks still open, in order; free practice stays as it is.
        if (pos.Remediation && dto.Mode == PlayMode.Lern)
        {
            session.Order = [.. await play.RemediationRoundAsync(pos, day, ct)];
            // B-636: nothing open any more although no answer finished it (the pool shrank) - the end is stamped here, or a
            // duty "until done" would cost its penalty every day with nothing left to play.
            if (session.Order.Count == 0 && !session.Impersonated) await progress.StampFinishedRemediationAsync(pos, day, ct);
        }
        else
        {
            var due = await play.DueItemIndicesAsync(pos, day, pos.OrderStrategy, dueOnly: dto.Mode == PlayMode.Lern, ct);
            if (dto.Mode == PlayMode.Frei)
            {
                // B-821, anti-cheat: the solutions are shown for the whole pool, so the child gets them only once the round is
                // played (nothing due) and never on a remediation position (B-635 keeps the solution from a quit-and-retry).
                if (User.IsStudent() && (pos.Remediation || (await play.DueItemIndicesAsync(pos, day, pos.OrderStrategy, dueOnly: true, ct)).Count > 0))
                    return this.ProblemWithCode(ApiErrors.FreePracticeUnavailable, "Free practice opens once today's round is played.");
                // Only the cards it can show with their solution; none, no free practice.
                due = await FreelyShowableAsync(pos, day, due, ct);
                if (due.Count == 0) return this.ProblemWithCode(ApiErrors.FreePracticeUnavailable, "This exercise has no free practice.");
            }
            session.Order = [.. await IntroductionsFirstAsync(pos, day, dto.Mode, due, ct)];
        }
        db.PracticeSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { planId, positionId, sessionId = session.Id }, await MapAsync(session, withAttempts: true, ct));
    }

    // B-635: the latest learn round of this remediation position on the day that still has cards to play.
    // B-881: a round the father's level change has overtaken is not continued - a fresh round on the new level starts.
    private async Task<PracticeSession?> OpenRemediationRoundAsync(PlanPosition pos, DateOnly day, CancellationToken ct)
    {
        var candidate = await Rounds.AsNoTracking()
            .Where(s => s.PlanPositionId == pos.Id && s.StudyPlanId == pos.StudyPlanId && s.Mode == PlayMode.Lern && s.Day == day)
            .OrderByDescending(s => s.Id).FirstOrDefaultAsync(ct);
        return candidate is not null && candidate.Cursor < candidate.Order.Count
            && !PositionPlayService.IsOvertaken(pos, candidate.BuildLevel, day)
            ? await GetSession(pos.StudyPlanId, pos.Id, candidate.Id, ct)
            : null;
    }

    /// <summary>
    /// The frozen order with the introductions (B-419) in front, then the self-assessed rungs of the ladder (B-476),
    /// otherwise as the strategy sorted it (stable). Show first, then ask - and neither kind of review is ever a hit,
    /// so one between two asked cards would break the child's combo in a round that mixes them.
    /// </summary>
    private async Task<IReadOnlyList<int>> IntroductionsFirstAsync(PlanPosition pos, DateOnly day, PlayMode mode,
        IReadOnlyList<int> order, CancellationToken ct)
    {
        if (PositionPlayService.PlayedExercise(pos, day) is not { } played || pos.StudyPlan is null || play.TypeOf(played) is not { } type)
            return order;
        var dayStage = PositionPlayService.StageForDay(pos, pos.StudyPlan, day, type);
        var introduced = await play.IntroducedCardsAsync(pos, day, ct);
        var items = await play.ItemsOfAsync(pos, day, ct: ct);
        return [.. order.OrderBy(i =>
        {
            var card = CardOf(introduced, i);
            // The order comes from the same item list; an index beyond it is skipped by the cursor anyway.
            if (i >= items.Count) return 2;
            if (PositionPlayService.IsIntroduction(type, items[i], dayStage, mode, PositionPlayService.Known(type, card, items[i]))) return 0;
            var stage = PositionPlayService.CardStage(type, pos, dayStage, mode, card, day, items[i]);
            return IsSelfClaimRung(type, dayStage, stage) ? 1 : 2;
        })];
    }

    // B-821: the cards free practice can show with their solution (see PositionPlayService.FreelyShowable); a never-introduced card keeps its first solution for the learn round.
    private async Task<IReadOnlyList<int>> FreelyShowableAsync(PlanPosition pos, DateOnly day, IReadOnlyList<int> order, CancellationToken ct)
    {
        if (PositionPlayService.PlayedExercise(pos, day) is not { } played || pos.StudyPlan is null || play.TypeOf(played) is not { } type)
            return [];
        var dayStage = PositionPlayService.StageForDay(pos, pos.StudyPlan, day, type);
        var introduced = await play.IntroducedCardsAsync(pos, day, ct);
        var items = await play.ItemsOfAsync(pos, day, ct: ct);
        return [.. order.Where(i => i < items.Count && introduced.ContainsKey(i) && PositionPlayService.FreelyShowable(type, pos, dayStage, CardOf(introduced, i), day, items[i]))];
    }

    private static CardProgress? CardOf(Dictionary<int, CardProgress> introduced, int index) =>
        introduced.TryGetValue(index, out var card) ? card : null;

    // A card the ladder lowered to self-assessment (B-476): the child only claims to know it, nothing is checked.
    // A learn card (B-598) is neither: it is shown with its solution and is no graded hit.
    private static bool IsSelfClaimRung(IExerciseType type, int dayStage, int stage) =>
        stage != dayStage && !type.IsTypedStage(stage) && !type.IsDisplayOnlyStage(stage) && !type.IsLearnCardStage(stage);

    /// <summary>Is this position a teacher assignment (B-1761)? Those pay no points of any kind.</summary>
    private Task<bool> IsAssignmentPositionAsync(int positionId, CancellationToken ct) =>
        db.AssignmentPositions.AsNoTracking().AnyAsync(a => a.PlanPositionId == positionId, ct);

    /// <summary>The position's point settings for <see cref="ScoringService"/>; the label names plan and exercise in the ledger.</summary>
    private static ScoringService.ScoreConfig ScoreConfigOf(StudyPlan plan, PlanPosition pos, DateOnly day) =>
        new($"{plan.Title} · {PositionPlayService.PlayedExercise(pos, day)!.Title}", pos.NewContentPoints, pos.ComboThreshold, pos.ComboBonusPoints,
            pos.SpeedThresholdSeconds, pos.SpeedBonusPoints, pos.TimeSlots);

    /// <summary>
    /// B-598: is the card at <paramref name="position"/> of the frozen order a learn card coming back? A learn card given
    /// up, recalled wrong or answered with help is appended again (see Review, B-643: as often as it takes), so any later
    /// occurrence of an index is such a repeat.
    /// </summary>
    private static bool IsRepeat(PracticeSession session, int position) =>
        position >= 0 && position < session.Order.Count && session.Order.IndexOf(session.Order[position]) < position;

    /// <summary>
    /// The stage the card at <paramref name="position"/> of the round is played at: its own (B-419, B-476), or the learn
    /// card again where it is the repeat of one (B-598, decision 7) - the word was not learnt yet, so it is learnt again.
    /// </summary>
    private static int StageAt(IExerciseType type, PlanPosition pos, int dayStage, PracticeSession session,
        Dictionary<int, CardProgress> introduced, IReadOnlyList<ContentItem> items, int position, bool ignoreEased = false)
    {
        var index = session.Order[position];
        // B-635: a card the child made easier keeps that stage for this place in the round; a remediation task starts at
        // the free-text rung of the ladder whatever the day says. Read from the session, never from the client.
        // `ignoreEased` asks for the card's own stage before any easing - a learn card eased in its recall (B-643).
        // A negative entry counts uncovered steps (B-1561) and leaves the stage alone.
        if (!ignoreEased && session.EasedStages?.TryGetValue(position, out var eased) == true && eased >= 0) return eased;
        if (IsRemediationRound(pos, session, type)) return type.EaseLadder[0];
        if (IsRepeat(session, position) && type.IntroductionStage is { } learn && type.IsLearnCardStage(learn))
            return type.CardCeiling(items[index], learn);
        return PositionPlayService.CardStage(type, pos, dayStage, session.Mode, CardOf(introduced, index), session.Day,
            items[index]);
    }

    // B-635: a learn round on a remediation position of a type that can be made easier.
    private static bool IsRemediationRound(PlanPosition pos, PracticeSession session, IExerciseType type) =>
        pos.Remediation && session.Mode == PlayMode.Lern && type.SupportsRemediation && type.EaseLadder.Count > 0;

    /// <summary>
    /// B-643: the stage a card can be made easier from, or <c>null</c> when it cannot - a remediation task at its stage, or a
    /// learn card in its recall: not eased yet, the recall is the ladder's free-text rung. B-1561: and every card of a learn
    /// round on any other type with a ladder (cloze, rule tasks, translation) at its own stage - whether that stage has an easier form is
    /// <see cref="PositionPlayService.EasierStage"/>'s to say. Shared by the card's flag and the "easier" call, so the
    /// button the child sees and the call it makes cannot disagree.
    /// </summary>
    private static int? EaseFrom(PlanPosition pos, PracticeSession session, IExerciseType type, int baseStage, int stage)
    {
        if (IsRemediationRound(pos, session, type)) return stage;
        if (session.Mode != PlayMode.Lern || type.EaseLadder.Count == 0) return null;
        if (type.IsLearnCardStage(baseStage)) return type.IsLearnCardStage(stage) ? type.EaseLadder[0] : stage;
        // A type with a learn card (vocabulary) keeps its ladder for that card; its checked cards have no easier form.
        return type.IntroductionStage is { } learn && type.IsLearnCardStage(learn) ? null : stage;
    }

    /// <summary>
    /// B-1561: may the child give up this card and be shown its solution? Every checked card of a learn round that is asked
    /// for one atom - not the learn card (it has its own way out, B-686), not a set-graded list (a miss names no entry),
    /// and not info mode, whose review returns no outcome. Shared by the card's flag and Review, so the button the child
    /// sees and the answer the server accepts cannot disagree.
    /// </summary>
    private static bool CanGiveUp(IExerciseType type, string configJson, PracticeSession session, int stage) =>
        session.Mode == PlayMode.Lern && type.IsTypedStage(stage) && !type.IsLearnCardStage(stage)
        && !type.GradesAsSet(configJson);

    /// <summary>
    /// B-1561: the solution is the last rung of the help ladder, so it opens only after the easier rungs the card offers: no
    /// step of the worked solution left to uncover, and - where the card can be made easier - made easier once. A repeat of
    /// a card given up before is open at once: the child has seen the solution, which is the failed attempt the ladder
    /// otherwise asks for. The hint (the first rung) is checked in Review, where the card's progress row says whether it was
    /// taken. Shared by the card's flag and Review, so the button the child sees and the answer the server accepts agree.
    /// </summary>
    private static bool GiveUpOpen(PracticeSession session, int position, bool canEase, bool canShowStep) =>
        IsRepeat(session, position)
        || (!canShowStep && (!canEase || session.EasedStages?.ContainsKey(position) == true));

    /// <summary>
    /// B-1561: the steps of the worked solution this card may uncover and how many it has - <c>null</c> steps where the
    /// card has none to give: outside a learn round, on a card that is not asked, or for a type without steps. Shared by
    /// the card and the "step" call, so the button the child sees and the call it makes cannot disagree. A card made
    /// easier has none either: its place holds the eased stage, and a step count written over it would undo the easing.
    /// </summary>
    private static (IReadOnlyList<string>? Steps, int Shown) HelpStepsOf(IExerciseType type, PracticeSession session,
        ContentItem item, int stage, int position)
    {
        if (session.Mode != PlayMode.Lern || !type.IsTypedStage(stage) || type.IsLearnCardStage(stage)
            || type.HelpSteps(item) is not { } steps) return (null, 0);
        if (session.EasedStages?.TryGetValue(position, out var entry) != true) return (steps, 0);
        return entry < 0 ? (steps, Math.Min(-entry, steps.Count)) : (null, 0);
    }

    /// <summary>
    /// B-1561: has the child uncovered steps of the worked solution at this place? Such a card is not made easier as well:
    /// the eased stage would take the place that counts the steps, and the steps would be covered again.
    /// </summary>
    private static bool StepsShownAt(PracticeSession session, int position) =>
        session.EasedStages?.TryGetValue(position, out var entry) == true && entry < 0;

    /// <summary>A practice session of the position.</summary>
    [HttpGet("{sessionId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SessionResponse>> Get(int planId, int positionId, int sessionId, CancellationToken ct = default) =>
        await GetSession(planId, positionId, sessionId, ct) is { } s ? await MapAsync(s, withAttempts: true, ct) : NotFound();

    /// <summary>
    /// "The next card is visible now" (B-530): the server stamps the moment with its own clock, so the fast-answer
    /// bonus measures from the visible card rather than from the previous answer - reading the feedback sheet is not
    /// answer time. The client says only <i>when</i>, never <i>how long</i>. One stamp per card: once a stamp is
    /// later than the latest answer, further calls change nothing, and before the first answer of a session there is
    /// nothing to stamp (the first card earns no speed bonus). The 1-second floor still applies to the measurement.
    /// The supervisor does not stamp: a preview pays nothing, and his call must not shape the child's measurement.
    /// The stamp is bound to the card the client names: a report for any card but the session's current one changes
    /// nothing (still 204 - the child has nothing to fix).
    /// </summary>
    [HttpPost("{sessionId:int}/shown")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Shown(int planId, int positionId, int sessionId, CardShownDto dto, CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        if (!User.IsStudent() || session.EndedAt is not null || session.Reviews.Count == 0) return NoContent();
        // The client fires this without waiting. Overtaken by the answer to the same card, it would land after that
        // answer and become the base of the NEXT card, measuring its answer time too short.
        if (session.Cursor >= session.Order.Count || session.Order[session.Cursor] != dto.ItemIndex) return NoContent();

        var lastAnswer = session.Reviews.Max(r => r.At);
        if (session.CardShownAt is { } stamped && stamped > lastAnswer) return NoContent();
        session.CardShownAt = time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Adds (active) practice seconds (anti time cheat: capped per heartbeat). The answer leaves
    /// <c>TestAttemptsLeft</c> null: the heartbeat fires every few seconds and skips that count.
    /// </summary>
    [HttpPost("{sessionId:int}/heartbeat")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SessionResponse>> Heartbeat(int planId, int positionId, int sessionId, HeartbeatDto dto, CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        if (dto.Active && dto.Seconds > 0)
        {
            // The credited time can never exceed the wall-clock time since the round began: the daily minimum (B-5212) costs coins,
            // and a script looping beats of 120 s would otherwise buy half an hour in a second. Never lowers a stored value.
            var elapsed = (int)Math.Max(0, (time.GetUtcNow().UtcDateTime - session.StartedAt).TotalSeconds);
            session.ActiveSeconds = Math.Max(session.ActiveSeconds,
                Math.Min(session.ActiveSeconds + Math.Clamp(dto.Seconds, 0, MaxHeartbeatSeconds), elapsed));
        }
        await db.SaveChangesAsync(ct);
        return await MapAsync(session, withAttempts: false, ct);
    }

    /// <summary>
    /// Builds a practice card from a content atom. Typed stages withhold the solution
    /// (the server grades, never the frontend); display/self-assessment and the listening stage reveal
    /// it by design, or supply the audio source.
    /// </summary>
    private static PracticeCard BuildCard(PlanPosition pos, IExerciseType type, int dayStage, PracticeSession session,
        Dictionary<int, CardProgress> introduced, IReadOnlyList<ContentItem> items, int position) =>
        BuildCardWithHint(pos, type, dayStage, session, introduced, items, position).Card;

    /// <summary>
    /// The card together with the hint it withholds (B-223): <c>HasHint</c> and the hint endpoint read the one facet, so the
    /// button the child sees and the text the request returns cannot disagree.
    /// </summary>
    private static (PracticeCard Card, string? Hint) BuildCardWithHint(PlanPosition pos, IExerciseType type, int dayStage,
        PracticeSession session, Dictionary<int, CardProgress> introduced, IReadOnlyList<ContentItem> items, int position)
    {
        var exercise = PositionPlayService.PlayedExercise(pos, session.Day)!;
        var index = session.Order[position];
        var card = CardOf(introduced, index);
        var introduction = PositionPlayService.IsIntroduction(type, items[index], dayStage, session.Mode,
            PositionPlayService.Known(type, card, items[index]));
        var stage = StageAt(type, pos, dayStage, session, introduced, items, position);
        // B-643: a learn card eased in its recall stays a learn card - in its own form (the learnt word written), only the
        // answer area follows the easier stage.
        var baseStage = StageAt(type, pos, dayStage, session, introduced, items, position, ignoreEased: true);
        var learnCard = type.IsLearnCardStage(baseStage);
        var eased = stage != baseStage;
        // B-597: the card in the form its stage asks it - the same form Review grades.
        var staged = PositionPlayService.AtStage(type, items, learnCard ? baseStage : stage);
        var item = staged[index];
        var f = PositionPlayService.CardFacets(PositionPlayService.ConfigOf(exercise), staged, item, type, stage,
            type.IsTypedStage(stage), session.Id);
        var canEase = !StepsShownAt(session, position) && EaseFrom(pos, session, type, baseStage, stage) is { } from
            && PositionPlayService.EasierStage(type, PositionPlayService.ConfigOf(exercise), staged, item, from) is not null;
        var (helpSteps, stepsShown) = HelpStepsOf(type, session, item, stage, position);
        return (new PracticeCard(index, stage, type.Key, f.Prompt,
            f.Hint is not null, f.AnswerLength, f.Reveal, f.Choices, f.AudioUrl, f.ImageUrl, f.ImageAlt, f.GapIndex, f.Passage,
            f.AnyOrder, f.RevealAlternatives, f.Decoding, type.IsDisplayOnlyStage(stage), f.AnswerPattern, f.LetterTiles,
            introduction, f.CueBox,
            // B-252: never on the listening stage - there hearing the word IS the task, and its text stands in only when
            // no recording came.
            type.AudioReplacesPrompt(stage) ? null : item.SpeechLang,
            f.DictationSpokenAnswer, f.DictationLang,
            // B-598: the learn card reads its learnt word aloud while it shows it (decision 10) - the word is the reveal.
            // An eased recall asks for the word: reading it aloud there would be the answer.
            learnCard, learnCard && !eased ? item.DictationLang : null, learnCard && !eased ? item.DictationAudioUrl : null,
            canEase, session.EasedStages?.ContainsKey(position) == true, PositionPlayService.KeyboardLangOf(exercise),
            SolvedGapsOf(pos, type, session, introduced, items, index, f.GapIndex), f.SetAnswer, f.AnswerFields, f.AnswerPatterns,
            // B-1551: the worked solution only where the card shows its result anyway - never on a card that asks for it.
            type.IsDisplayOnlyStage(stage) ? item.Steps : null,
            CanGiveUp(type, PositionPlayService.ConfigOf(exercise), session, stage)
                && GiveUpOpen(session, position, canEase, helpSteps is not null && stepsShown < helpSteps.Count),
            f.WordTiles,
            stepsShown > 0 ? [.. helpSteps!.Take(stepsShown)] : null, helpSteps is not null && stepsShown < helpSteps.Count),
            f.Hint);
    }

    // The other gaps of the text a remediation already ticked off, filled with their words - a round resumes at the first
    // open gap, and the solved ones before it must not look skipped.
    private static List<SolvedGap>? SolvedGapsOf(PlanPosition pos, IExerciseType type, PracticeSession session,
        Dictionary<int, CardProgress> introduced, IReadOnlyList<ContentItem> items, int index, int? gapIndex)
    {
        if (gapIndex is null || !IsRemediationRound(pos, session, type)) return null;
        return [.. introduced.Where(e => e.Value.RemediationDone && e.Key != index && e.Key < items.Count)
            .Select(e => items[e.Key])
            .Where(i => i.GapIndex is not null && i.GapIndex != gapIndex)
            .OrderBy(i => i.GapIndex)
            .Select(i => new SolvedGap(i.GapIndex!.Value, i.Answer))];
    }

    /// <summary>
    /// The entries already named in a set-graded exercise within the round's period – the progress rows
    /// stamped on that day. There is no session state for this and none is needed: in set mode a review only
    /// ever touches a row on a hit (see <see cref="Review"/>), so a stamp from that day means "this entry was
    /// named".
    ///
    /// Two windows, not one span: the session's day <b>and</b> the current one. Normally they are the same;
    /// they part when a round runs past midnight of the learning day or when the supervisor backdates one
    /// (<c>StartPracticeDto.Day</c>) – the stamp then carries the wall clock while the round belongs to
    /// another day. Covering both is the safe direction, because a missed stamp does not merely lose a
    /// detail: every remaining card would accept the same answer again. A single span across both days would
    /// be worse than two windows – a round backdated by a week would swallow every entry practised in
    /// between and reject answers that are right.
    ///
    /// Compared as UTC ranges rather than by casting the column to a date: the cast does not translate, and
    /// EF rejects the query instead of grading it – correct, but only at runtime.
    ///
    /// Consequence, deliberate: a <b>second round on the same day</b> has every entry named already, so each
    /// answer is a wrong mention – on the day, nothing counts twice, and a repeat is a wrong mention no matter
    /// which round it arrives in. Reporting it as "not correct" rather than as its own third state is the price;
    /// there are only right and wrong, and a milder practice rule than the exam's would teach a rule that does
    /// not hold in the exam. It stays invisible on a Leitner position (a credited entry is no longer due and
    /// never enters the next round's order) and reachable only through the API otherwise, because the child's
    /// app offers no practice button for a testable position without Leitner.
    /// </summary>
    private async Task<HashSet<int>> NamedInRoundAsync(PlanPosition pos, DateOnly day, CancellationToken ct)
    {
        // Bounds as UTC instants of the learning day (B-730); the next day's start, not +24 h - a day can last 23 or 25.
        var dayFrom = learningDay.StartUtc(day);
        var dayTo = learningDay.StartUtc(day.AddDays(1));
        var today = learningDay.Today;
        var todayFrom = learningDay.StartUtc(today);
        var todayTo = learningDay.StartUtc(today.AddDays(1));
        var exerciseId = PositionPlayService.PlayedExerciseId(pos, day);
        return [.. await db.PositionItemProgress.AsNoTracking()
            .Where(p => p.PlanPositionId == pos.Id && p.ExerciseId == exerciseId
                && ((p.LastReviewedAt >= dayFrom && p.LastReviewedAt < dayTo)
                    || (p.LastReviewedAt >= todayFrom && p.LastReviewedAt < todayTo)))
            .Select(p => p.ItemIndex)
            .ToListAsync(ct)];
    }

    /// <summary>
    /// Returns all cards of the session in the order frozen at start – for the info mode
    /// (free practice, frontend iterates) and as an offline fallback of the learn mode (answers are buffered
    /// and sent later via <see cref="Review"/> on reconnect). The learn mode otherwise uses <see cref="Next"/>.
    /// </summary>
    [HttpGet("{sessionId:int}/cards")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PracticeCard>>> Cards(int planId, int positionId, int sessionId, CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var plan = (await GetPlan(planId, ct))!;
        // Anti-cheat: even with a session still open, the child must not keep practicing a plan that has since
        // been deactivated or expired (the supervisor stays exempt for preview/catch-up).
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan?.ChildId, ct);
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var stage = PositionPlayService.StageForDay(pos, plan, session.Day, type);
        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);

        // The frozen order; skip items removed since the start (item CRUD). By position: a learn card coming back (B-598)
        // stands twice in the order and is played as the repeat the second time.
        return Enumerable.Range(0, session.Order.Count)
            .Where(p => session.Order[p] >= 0 && session.Order[p] < items.Count)
            .Select(p => BuildCard(pos, type, stage, session, introduced, items, p)).ToList();
    }

    /// <summary>
    /// "Different image" for a card. Deliberately addressed here and not at the child: which carrier
    /// holds the pick – the exercise-local override or the store vocabulary – only follows from the
    /// specificity cascade that only the server knows. The client only has the card in front of it.
    ///
    /// The rejected image never comes up again for this carrier. If there is no alternative, everything
    /// stays unchanged (<c>409 media_no_alternative</c>) instead of leaving the card without an image.
    ///
    /// The endpoint <b>hands out an image</b> and therefore carries the same guards as the playback
    /// itself: only the playable plan, only cards of this session, and only where the card actually shows an
    /// image. Without the last guard it would be the hole in the anti-cheat rule – on a typed
    /// stage it would deliver image <i>and</i> alt text and thereby the meaning of exactly the word that is
    /// supposed to be typed (<see cref="PositionPlayService.CardFacets"/> deliberately withholds both there).
    /// </summary>
    [HttpPost("{sessionId:int}/cards/{itemIndex:int}/image/reshuffle")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SelectedMediaResponse>> ReshuffleImage(int planId, int positionId,
        int sessionId, int itemIndex, CancellationToken ct)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var pos = await GetPosition(planId, positionId, ct);
        if (pos?.StudyPlan is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();
        if (User.IsStudent()
            && !PositionPlayService.PlanPlayableForChild(pos.StudyPlan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");

        // Cards of this session only: the order frozen at the start is exactly the set that is served (and it
        // lies within the position's pool). A free index could otherwise enumerate the motifs of the whole
        // exercise - including those of cards this session never shows.
        if (!session.Order.Contains(itemIndex)) return NotFound();

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan.ChildId, ct);
        if (items.FirstOrDefault(i => i.Index == itemIndex) is not
            { ItemId: { } itemId, VocabularyId: { } vocabId } item)
            return NotFound();
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");

        // Only the image the card actually shows can be re-chosen - and the stage comes from the schedule as
        // everywhere else, never from the client.
        // An introduction (B-419) is shown at the display stage and therefore does show its image.
        var dayStage = PositionPlayService.StageForDay(pos, pos.StudyPlan, session.Day, type);
        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);
        // The card the round shows at the cursor - a learn card coming back (B-598) shows its image like the first time.
        var stage = session.Cursor < session.Order.Count && session.Order[session.Cursor] == itemIndex
            ? StageAt(type, pos, dayStage, session, introduced, items, session.Cursor)
            : PositionPlayService.CardStage(type, pos, dayStage, session.Mode, CardOf(introduced, itemIndex), session.Day, item);
        if (PositionPlayService.CardFacets(PositionPlayService.ConfigOf(played), items,
                type.CardForStage(item, stage), type, stage, type.IsTypedStage(stage), seed: 0).ImageUrl is null)
            return this.ProblemWithCode(ApiErrors.MediaNotOnCard, "This card does not show an image.");

        var picked = await selector.ReshuffleForItemAsync(pos.StudyPlan.ChildId, itemId, vocabId, ct: ct);
        if (picked is null)
            return this.ProblemWithCode(ApiErrors.MediaNoAlternative, "There is no other image available for this card.");

        return new SelectedMediaResponse(picked.MediaAssetId, picked.Url, picked.Alt);
    }

    /// <summary>
    /// Returns the current card at the session's cursor position (learn mode, one-at-a-time). Items removed
    /// since the start are skipped. If the cursor is at the end, <see cref="NextResponse.Done"/> is returned.
    /// </summary>
    [HttpGet("{sessionId:int}/next")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NextResponse>> Next(int planId, int positionId, int sessionId, CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var plan = (await GetPlan(planId, ct))!;
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan?.ChildId, ct);
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var stage = PositionPlayService.StageForDay(pos, plan, session.Day, type);

        var cursor = PositionPlayService.SkipRemoved(session.Order, session.Cursor, items.Count);
        if (cursor != session.Cursor) { session.Cursor = cursor; await db.SaveChangesAsync(ct); }
        if (cursor >= session.Order.Count) return new NextResponse(null, true, cursor, session.Order.Count);

        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);
        var card = BuildCard(pos, type, stage, session, introduced, items, cursor);
        return new NextResponse(card, false, cursor, session.Order.Count);
    }

    /// <summary>
    /// Hands out the hint of a card of this round (B-223). The card no longer carries it (<c>HasHint</c> only), so the
    /// server sees every request: the child's stamps <see cref="PositionItemProgress.HintedOn"/> with the round's day, and a
    /// right answer to the card that day pays half its base coins without the speed bonus. The supervisor reads the text
    /// without a stamp (preview, the same wall as the introduction, B-433); in the view as child the stamp is computed and
    /// dropped by the <see cref="ImpersonationWall"/>.
    /// </summary>
    /// <remarks>
    /// For the child only rounds of today (<c>403</c> otherwise). Only cards of this round, and only where the card itself shows a hint - the card is built exactly as the round
    /// serves it, so a stage without a hint (writing turn, cue box) has none to give. <c>404</c> otherwise. The stamp does
    /// not ask for the round's mode: decision 2 counts the child's first request of the day, so a hint read in free practice
    /// (Info, Frei) costs the learn round of the same day as well - otherwise Info would be the free way to every hint.
    /// </remarks>
    [HttpPost("{sessionId:int}/cards/{itemIndex:int}/hint")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HintResponse>> Hint(int planId, int positionId, int sessionId, int itemIndex,
        CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        // Anti-cheat: the stamp carries the round's day, so a hint fetched through an older round would mark that day and
        // leave today's answer at full pay. Other days are the supervisor's.
        if (User.IsStudent() && session.Day != learningDay.Today) return Forbid();
        var plan = (await GetPlan(planId, ct))!;
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan?.ChildId, ct);
        // The card's place in the round as Review finds it: the cursor when it shows this card, otherwise its first place.
        var position = session.Cursor < session.Order.Count && session.Order[session.Cursor] == itemIndex
            ? session.Cursor : session.Order.IndexOf(itemIndex);
        if (position < 0 || itemIndex >= items.Count)
            return this.ProblemWithCode(ApiErrors.NotFound, "The card is not part of this practice round.");
        var dayStage = PositionPlayService.StageForDay(pos, plan, session.Day, type);
        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);
        if (BuildCardWithHint(pos, type, dayStage, session, introduced, items, position).Hint is not { } hint)
            return this.ProblemWithCode(ApiErrors.NotFound, "This card has no hint.");

        if (User.IsStudent()) await play.StampHintAsync(pos, session.Day, itemIndex, ct);
        return new HintResponse(hint);
    }

    /// <summary>
    /// Makes the round's current card easier (B-635): one rung down its type's ease ladder - free text, letter boxes,
    /// scrambled letters, choice - skipping a rung the card cannot take, and never back up. Free of charge (decision 4);
    /// its only cost is that the task stays open - outside a remediation (B-1561), that the card pays nothing and its box
    /// stays where it is. The stage is kept on the session for this place of the round, so the
    /// answer is graded as what was shown whatever the client sends. Returns the card at its new stage.
    /// </summary>
    /// <remarks>
    /// Only the current card: an index elsewhere in the round would let a client ease a card it has not reached and then
    /// keep the free form for the one it is on. <c>409 cannot_ease</c> when the card is not current, is at its easiest
    /// form already, or its type or round offers no easier form (info mode, a type without a ladder, the word pool).
    /// </remarks>
    [HttpPost("{sessionId:int}/easier")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PracticeCard>> Easier(int planId, int positionId, int sessionId, EaseCardDto dto,
        CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var plan = (await GetPlan(planId, ct))!;
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var position = session.Cursor;
        if (position >= session.Order.Count || session.Order[position] != dto.ItemIndex)
            return this.ProblemWithCode(ApiErrors.CannotEase, "Only the current card of the round can be made easier.");

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan?.ChildId, ct);
        if (dto.ItemIndex < 0 || dto.ItemIndex >= items.Count) return NotFound();
        var dayStage = PositionPlayService.StageForDay(pos, plan, session.Day, type);
        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);
        var stage = StageAt(type, pos, dayStage, session, introduced, items, position);
        var baseStage = StageAt(type, pos, dayStage, session, introduced, items, position, ignoreEased: true);
        // A remediation task, a learn card's recall (B-643), or a card of a learn round on a type with a ladder (B-1561).
        if (StepsShownAt(session, position) || EaseFrom(pos, session, type, baseStage, stage) is not { } from)
            return this.ProblemWithCode(ApiErrors.CannotEase, "This card cannot be made easier in this round.");
        var staged = PositionPlayService.AtStage(type, items, type.IsLearnCardStage(baseStage) ? baseStage : stage);
        if (PositionPlayService.EasierStage(type, PositionPlayService.ConfigOf(played), staged, staged[dto.ItemIndex],
                from) is not { } easier)
            return this.ProblemWithCode(ApiErrors.CannotEase, "This card is at its easiest form already.");

        session.EasedStages = new Dictionary<int, int>(session.EasedStages ?? []) { [position] = easier };
        await db.SaveChangesAsync(ct);
        return BuildCard(pos, type, dayStage, session, introduced, items, position);
    }

    /// <summary>
    /// Uncovers the next step of the worked solution on the round's current card (B-1561): one step per call, never the
    /// step that states the result. Free of charge like "easier", and at the same cost: the card then pays nothing and
    /// its box stays where it is. The count is kept on the session for this place of the round. Returns the card with
    /// the steps uncovered so far.
    /// </summary>
    /// <remarks>
    /// <c>409 cannot_ease</c> when the card is not the current one or has no further step to show (no worked solution, all
    /// steps shown, info mode, a card that is not asked).
    /// </remarks>
    [HttpPost("{sessionId:int}/step")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PracticeCard>> Step(int planId, int positionId, int sessionId, EaseCardDto dto,
        CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var plan = (await GetPlan(planId, ct))!;
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var position = session.Cursor;
        if (position >= session.Order.Count || session.Order[position] != dto.ItemIndex)
            return this.ProblemWithCode(ApiErrors.CannotEase, "Only the current card of the round can show a step.");

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan?.ChildId, ct);
        if (dto.ItemIndex < 0 || dto.ItemIndex >= items.Count) return NotFound();
        var dayStage = PositionPlayService.StageForDay(pos, plan, session.Day, type);
        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);
        var stage = StageAt(type, pos, dayStage, session, introduced, items, position);
        var (steps, shown) = HelpStepsOf(type, session, PositionPlayService.AtStage(type, items, stage)[dto.ItemIndex], stage, position);
        if (steps is null || shown >= steps.Count)
            return this.ProblemWithCode(ApiErrors.CannotEase, "This card has no further step to show.");

        session.EasedStages = new Dictionary<int, int>(session.EasedStages ?? []) { [position] = -(shown + 1) };
        await db.SaveChangesAsync(ct);
        return BuildCard(pos, type, dayStage, session, introduced, items, position);
    }

    /// <summary>
    /// Accepts the answer to a practice card, grades it server-side against the item solution
    /// and logs the review. For Leitner positions the atom moves the box up/down; correct answers earn points
    /// (+ combo/speed bonus) on every position, with or without a duty or a box (B-657). Anti-farming: only a
    /// due card is scored and at most once per day; non-typed self-assessment does not count with
    /// <see cref="PlanPosition.RequireTypedTest"/>. A card the vocabulary ladder lowered to self-assessment
    /// (B-476) pays only a token coin for "known", which moves its box once a day - also under RequireTypedTest - so
    /// it can reach the checked rungs. A learn card pays the new-content points for the first recall from memory. The server cursor then advances one card
    /// and returns the next one right away. In <see cref="PlayMode.Info"/> no feedback flows (204).
    /// </summary>
    [HttpPost("{sessionId:int}/review")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewOutcome>> Review(int planId, int positionId, int sessionId, ReviewDto dto, CancellationToken ct = default)
    {
        // B-625: the fields of a card with several parts are graded and stored as one joined text.
        dto = dto with { GivenAnswer = AnswerGrader.Joined(dto.GivenAnswer, dto.GivenParts) };
        // B-1601: the first answer to a card creates its progress row. Two at once both add one, and the unique index lets
        // one through; the loser is worked out again from the stored state, as if it had come right after the winner - the
        // same as an answer sent twice in a row (no second pay: the card was reviewed today). Once: a retry that loses again is a 500.
        if (await ReviewOnceAsync(planId, positionId, sessionId, dto, ct) is { } answered) return answered;
        db.ChangeTracker.Clear();
        return await ReviewOnceAsync(planId, positionId, sessionId, dto, ct)
            ?? throw new InvalidOperationException("Antwort verlor das Einfügen zweimal in Folge.", lostSave);
    }

    /// <summary>
    /// Server cursor after an answer: onto the card just answered (a valid one), one further, then past removed ones - but only
    /// unless the answer is for a card the cursor has already passed (B-1660: sent twice, a second tab) - that one would skip
    /// the next card of the round. An answer ahead of the cursor (an offline batch) still moves it on, as before.
    /// </summary>
    private static void AdvanceCursor(PracticeSession session, int position, int itemCount)
    {
        var cursor = PositionPlayService.SkipRemoved(session.Order, session.Cursor, itemCount);
        var passed = position >= 0 && position < cursor;
        if (!passed && cursor < session.Order.Count) cursor++;
        session.Cursor = PositionPlayService.SkipRemoved(session.Order, cursor, itemCount);
    }

    /// <summary>
    /// One attempt at <see cref="Review"/>: <c>null</c> when its save lost a concurrent insert (<see cref="TrySaveAnswerAsync"/>)
    /// and nothing was written.
    /// </summary>
    private async Task<ActionResult<ReviewOutcome>?> ReviewOnceAsync(int planId, int positionId, int sessionId, ReviewDto dto,
        CancellationToken ct)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var plan = (await GetPlan(planId, ct))!;
        // Anti-cheat: even with a session still open, the child must not keep practicing a plan that has since
        // been deactivated or expired (the supervisor stays exempt for preview/catch-up).
        if (User.IsStudent() && !PositionPlayService.PlanPlayableForChild(plan, learningDay.Today))
            return this.ProblemWithCode(ApiErrors.PlanInactive, "This study plan is not currently active. Ask your parent.");
        var pos = await GetPosition(planId, positionId, ct);
        if (pos is null || PositionPlayService.PlayedExercise(pos, session.Day) is not { } played) return NotFound();
        if (PositionPlayService.IsOvertaken(pos, session.BuildLevel, session.Day)) return OvertakenRound();

        // Info and free mode: practice without any learning feedback - record nothing, score nothing.
        if (session.Mode is PlayMode.Info or PlayMode.Frei) return NoContent();
        // B-1154: the review points, combo, speed and the missions this answer books belong to the round.
        ledgerRun.Practice(session.Id, plan.ChildId);

        var items = await play.ItemsOfAsync(pos, session.Day, pos.StudyPlan?.ChildId, ct);
        if (dto.ItemIndex < 0 || dto.ItemIndex >= play.PoolSize(pos, session.Day, items.Count))
            return this.ProblemWithCode(ApiErrors.NotFound, "The content does not belong to this position.");
        // Under a daily dose (B-04) only the cards of this round can be reviewed: any other index would introduce a
        // content the day has no room for, and the dose would be a suggestion.
        if (await play.DoseInForceAsync(pos, session.Day, ct) is not null && !session.Order.Contains(dto.ItemIndex))
            return this.ProblemWithCode(ApiErrors.NotFound, "The content is not part of this practice round.");

        // Enforce the stage server-side (not selectable by the client) and grade type-agnostically.
        if (play.TypeOf(played) is not { } type)
            return this.ProblemWithCode(ApiErrors.UnknownExerciseType, "The exercise has an unknown type.");
        var dayStage = PositionPlayService.StageForDay(pos, plan, session.Day, type);
        // The card's own stage, not the day's (B-419, B-476): a card is graded as what it was shown as - an
        // introduction earns nothing, a choice rung is checked as a choice - so the client cannot pick its form.
        var introduced = await play.IntroducedCardsAsync(pos, session.Day, ct);
        // The card at the cursor when the answer is for it; otherwise (an offline batch) its first place in the round.
        var position = session.Cursor < session.Order.Count && session.Order[session.Cursor] == dto.ItemIndex
            ? session.Cursor : session.Order.IndexOf(dto.ItemIndex);
        // B-635: a remediation round is played card by card - an answer for a card the round has not reached (the batch
        // path) would let a task be typed while another one's solution is on the screen.
        if (IsRemediationRound(pos, session, type) && position != session.Cursor)
            return this.ProblemWithCode(ApiErrors.NotFound, "The content is not the current card of this remediation round.");
        var stage = position >= 0
            ? StageAt(type, pos, dayStage, session, introduced, items, position)
            : PositionPlayService.CardStage(type, pos, dayStage, session.Mode, CardOf(introduced, dto.ItemIndex),
                session.Day, items[dto.ItemIndex]);
        // B-643: a learn card eased in its recall is answered as the learn card it is - in its own form, graded at the eased
        // stage, and never imprinting. Before the B-598 guard below, which would turn it back into a plain learn card.
        if (position >= 0 && session.EasedStages?.ContainsKey(position) == true
            && StageAt(type, pos, dayStage, session, introduced, items, position, ignoreEased: true) is var learnBase
            && type.IsLearnCardStage(learnBase))
        {
            var learnStaged = PositionPlayService.AtStage(type, items, learnBase);
            return await LearnCardReviewAsync(plan, pos, session, type, dayStage, introduced, items, learnStaged,
                learnStaged[dto.ItemIndex], dto, position, easedStage: stage, ct);
        }
        // B-598: a learn card answered after its word was introduced meanwhile - by its own first answer (sent twice) or by
        // another round in a second tab - is still the learn card this round showed; graded as its rung, a recall made
        // seconds after seeing the solution would count. The learn card's history row written after this round started tells
        // it - strictly after: a round started in the same instant as a previous round's answer (a frozen clock) is a new round.
        if (!type.IsLearnCardStage(stage) && type.IntroductionStage is { } learn && type.IsLearnCardStage(learn)
            && items[dto.ItemIndex].ItemId is { } learntItem
            && await db.ItemReviewEvents.AnyAsync(e => e.ChildId == plan.ChildId && e.PlanPositionId == pos.Id
                && e.ItemId == learntItem && e.StageValue == learn && e.At > session.StartedAt, ct))
            stage = type.CardCeiling(items[dto.ItemIndex], learn);
        // B-597: graded in the form the card was shown in - on a writing stage the learnt word, never the German one.
        var staged = PositionPlayService.AtStage(type, items, stage);
        var item = staged[dto.ItemIndex];
        if (type.IsLearnCardStage(stage))
            return await LearnCardReviewAsync(plan, pos, session, type, dayStage, introduced, items, staged, item, dto,
                position, easedStage: null, ct);
        var typed = type.IsTypedStage(stage);
        var displayOnly = type.IsDisplayOnlyStage(stage);
        var selfClaimRung = IsSelfClaimRung(type, dayStage, stage);
        // B-1561: giving up a checked card is a miss with nothing written - whatever text came along is dropped, so a
        // client cannot turn "show me the solution" into a graded answer. Anywhere else the flag is not read.
        var gaveUp = dto.GaveUp && CanGiveUp(type, PositionPlayService.ConfigOf(played), session, stage);
        if (gaveUp) dto = dto with { GivenAnswer = null };
        // B-635: a card the child made easier is answered with help - it shows right or wrong and the solution, and it
        // neither pays nor finishes the task.
        var eased = position >= 0 && session.EasedStages?.ContainsKey(position) == true;

        // A set-graded exercise (an unordered list) is not answered card by card: any entry not yet named today
        // counts, and the ANSWER decides which entry it credits - not the card it arrived on. A miss credits
        // nothing, because there is no atom to attribute it to: naming one of a dozen open entries as "the"
        // solution would be arbitrary, and demoting it would punish an entry the child never claimed.
        var setMode = typed && type.GradesAsSet(PositionPlayService.ConfigOf(played));
        int? creditedIndex = dto.ItemIndex;
        if (setMode)
        {
            var named = await NamedInRoundAsync(pos, session.Day, ct);
            creditedIndex = PositionPlayService.MatchOpenEntry(staged,
                session.Order.Where(i => !named.Contains(i)), dto.GivenAnswer, grader);
        }

        var fieldParts = typed && !setMode
            ? PositionPlayService.FieldParts(PositionPlayService.ConfigOf(played), staged, item, type, stage)
            : null;
        var grade = typed && !setMode ? grader.GradeTyped(dto.GivenAnswer, item, fieldParts, pos.AccentLenient) : null;
        var wasCorrect = setMode ? creditedIndex is not null
            : grade?.Correct ?? dto.WasKnown ?? false;
        // B-422: a wrong typed answer that is the right word misspelled is named, not forgiven - the review stays wrong,
        // as in the test (B-524). Set mode has no asked atom to measure against; the siblings keep a neighbouring word
        // from passing as a slip. Only on a miss: the distance runs over every atom of the exercise.
        // B-625: a card of several fields shows its verdict per field; a spelling label would name no field.
        var misspelled = typed && !setMode && !wasCorrect && grade?.Fields is null && grader.IsMisspelled(dto.GivenAnswer, item, staged);
        // B-624: right but for its diacritics counts half in practice on a lenient position - the box holds, nothing is
        // paid, the combo carries on. A grade, not a claim: only a typed answer the server checked can be a slip.
        // Not on a card of several fields: there accents count per field (B-1460), and the whole-entry fold would let one
        // form with a wrong accent outscore the same form spelled right.
        var accentSlip = typed && !setMode && !wasCorrect && pos.AccentLenient && grade?.Fields is null
            && grader.IsAccentSlip(dto.GivenAnswer, item);
        // B-625 decision 3: at least half of the parts hit counts half the same way - box holds, nothing paid, combo carries on.
        var partlyRight = grade?.AtLeastHalf == true;
        var half = accentSlip || partlyRight;

        // Outside set mode the credited atom is always the card's own, so `prog` is never null there.
        var prog = creditedIndex is { } credited ? await play.ProgressForAsync(pos, session.Day, credited, ct) : null;
        // B-1561: the solution comes after the help before it (decision of 2026-12-16): the hint the card has, and the easier
        // form or the steps it offers - else 409. Only the child's own round: the supervisor's catch-up has no hint stamp.
        if (gaveUp && User.IsStudent() && position >= 0 && position < session.Order.Count
            && BuildCardWithHint(pos, type, dayStage, session, introduced, items, position) is var asked
            && (!asked.Card.CanGiveUp || (asked.Hint is not null && !IsRepeat(session, position) && prog?.HintedOn != session.Day)))
            return this.ProblemWithCode(ApiErrors.GiveUpTooEarly, "Take the hint and make the card easier before the solution.");
        // B-433: a review with no answer at all on an atom introduced today and never checked is no verdict. The card
        // the child was served was an introduction that asked for nothing; the atom was introduced elsewhere since
        // (a second tab), so the server now sees an asked card. Judging the empty "next" as wrong would be unfair and
        // invisible to the child. Narrow on purpose: a word introduced today sits in box 1 anyway, so nothing is lost by
        // not demoting it. Read before the first-contact stamp below, which would make every new atom look like this.
        var noVerdict = !setMode && !displayOnly && !gaveUp && dto.WasKnown is null && string.IsNullOrEmpty(dto.GivenAnswer)
            && type.IntroductionStageFor(item) is not null
            && prog is { ReviewCount: 0 } && prog.IntroducedAt == session.Day;
        // B-1560: a typed answer on the day the worked solution introduced the task is no recall yet - the child has just
        // read the result. It climbs the box, but pays nothing (as the mixed round refuses a card seen today). Read before
        // the first-contact stamp below, like `noVerdict`; a task whose first contact is the typed card is not affected.
        // Only tasks introduced by a display-only stage (the worked solution), not by a learn card. On a position without a box nothing
        // is stamped either, so such a task pays nothing for the rest of that day - the intended reading of "no pay on the introduction day".
        var typedAfterIntroduction = typed && !displayOnly && !setMode && type.IntroductionStageFor(item) is { } introStage
            && type.IsDisplayOnlyStage(introStage) && prog is { ReviewCount: 0 } && prog.IntroducedAt == session.Day;
        // First contact counts as the introduction - otherwise IntroducedAt/DueOn would stand still for purely
        // practice-based learning (due dates, the "new/old" scope). Only the child's own encounter introduces the
        // position's atom (B-433): what the supervisor sees in a preview or catch-up round the child has not seen -
        // the same wall as in the test (PositionTestsController, daily dose and IntroduceAnsweredAsync). The wall
        // covers PositionItemProgress only: a graded supervisor review still writes the child's plan-wide
        // ItemProgress/history - by decision the catch-up the supervisor records for the child (B-542; trying an
        // exercise without side effects is the preview) - and a Leitner review without an introduction stage moves
        // box and DueOn while IntroducedAt stays null, so the daily dose keeps counting the atom as new.
        if (User.IsStudent() && prog is not null && prog.IntroducedAt is null)
        {
            prog.IntroducedAt = session.Day;
            prog.DueOn ??= session.Day;
        }

        var due = prog is null || prog.DueOn is null || prog.DueOn <= session.Day;
        var alreadyScoredToday = prog?.LastReviewedAt is { } last && learningDay.DayOf(last) == session.Day;
        // A free display stage (B-96) counts as practiced (session/heartbeat/missions still see it) but never
        // as a graded hit: no points, no Leitner movement - "Kennenlernen" must not be the cheapest way to coins.
        // A self-assessed rung of the ladder (B-476) is a claim, not a check: it is no graded hit and pays only the
        // token coin (B-657, below). It still moves the box, or the card would never reach the rungs where it is checked.
        var scored = prog is not null && (typed || !pos.RequireTypedTest) && due && !alreadyScoredToday && !displayOnly
            && !selfClaimRung && !noVerdict && !eased && !typedAfterIntroduction;
        // B-1561: a right answer given with help pays half (see below) - on a card that is due and was not paid today, outside a
        // remediation round, whose bonus pays for the task.
        var paysHalf = eased && typed && !setMode && !displayOnly && wasCorrect && !half && prog is not null && due
            && !alreadyScoredToday && !noVerdict && !IsRemediationRound(pos, session, type);
        var climbs = (selfClaimRung || typedAfterIntroduction) && pos.UseLeitner && prog is not null && due && !alreadyScoredToday && !noVerdict;

        // Combo/answer time BEFORE adding the new review (EF fixup would otherwise count it in).
        var prevStreak = 0;
        foreach (var r in session.Reviews.OrderByDescending(r => r.At).ThenByDescending(r => r.Id))
        {
            // An accent slip neither breaks the streak nor extends it (B-624, risk 1): skipped, not counted.
            if (r.AccentSlip) continue;
            if (r.WasCorrect) prevStreak++; else break;
        }
        // B-779: the right answers so far, counted BEFORE the new event joins the round - the mini chest hangs on this count.
        var hitsBefore = session.Reviews.Count(r => r.WasCorrect);
        // Answer time and timestamp come from the SAME clock (TimeProvider): the gap between two answers is the
        // basis of the fast-answer bonus including its anti-farming lower bound of one second. A rule in the
        // second range cannot be tested against the wall clock - a test would have to push two requests through
        // within one second and becomes a flake under load that looks like a points regression
        // (docs/testplan.md, stage 3). With the shared, replaceable clock the measured time is an input instead
        // of a hope.
        var lastAt = session.Reviews.Count > 0 ? session.Reviews.Max(r => r.At) : (DateTime?)null;
        var now = time.GetUtcNow().UtcDateTime;
        // B-530: from the moment this card became visible, if the client reported it after the previous answer;
        // without such a stamp the old rule (since the previous answer) holds - never more generous.
        var measuredFrom = lastAt is { } la && session.CardShownAt is { } shownAt && shownAt > la ? shownAt : lastAt;
        double? elapsedSeconds = measuredFrom is { } from ? (now - from).TotalSeconds : null;

        // In set mode the progress row IS the "already named" marker (see NamedInRoundAsync), so a hit stamps
        // it even on a position without Leitner (where ApplyReview below never runs) - otherwise the same
        // answer would be accepted again on the very next card. Stamped from the same clock as the review
        // below, not a second reading of it.
        if (setMode && wasCorrect && prog is not null) prog.LastReviewedAt = now;

        // Correctness and timestamp only: from them come the combo streak, the answer time and the metric
        // CorrectReviews. Which atom it was is recorded by the ItemReviewEvent below through the stable ItemId -
        // here it would be an index-addressed second truth without a reader.
        db.ReviewEvents.Add(new ReviewEvent
        {
            PracticeSessionId = sessionId,
            WasCorrect = wasCorrect && scored,
            // Only a graded slip is half; an unscored one (not due, already reviewed today) is a plain miss for the streak,
            // as an unscored hit is no hit.
            AccentSlip = half && scored,
            At = now,
        });

        // Also write the cross-plan item progress + answer history (vocabulary items with a stable ItemId only).
        // Deliberately with the actual correctness (not anti-farming damped) - this is a reporting layer, not
        // the points source; it is persisted through the SaveChanges below.
        // In set mode the credited entry is the subject of the record - and a miss is recorded for NOBODY:
        // booking it against the card's own entry would claim the child got that particular one wrong, which is
        // exactly the false attribution this story removes.
        // A display-only stage (B-96) never carries a verdict at all - `wasCorrect` here would just be the
        // ungated `dto.WasKnown` claim, and the history must not show a "correctly answered" Kennenlernen card
        // when there was no judgment to make.
        // A review without a verdict (B-433) leaves no history entry: the introduction it answers was recorded already.
        KnowledgeJump? knowledge = null;
        if (creditedIndex is { } recorded && !noVerdict)
        {
            // B-732: why a typed miss was wrong, against the card as asked - a self-assessment has no text to classify.
            var errorKind = typed && !displayOnly
                ? await classifier.ClassifyAsync(type, PositionPlayService.ConfigOf(played), staged, staged[recorded], stage, dto.GivenAnswer,
                    wasCorrect, fieldParts, ct)
                : null;
            knowledge = await itemProgress.RecordAsync(plan.ChildId, PositionPlayService.PlayedExerciseId(pos, session.Day), staged[recorded], wasCorrect && !displayOnly,
                stage, typed ? dto.GivenAnswer : null, ItemReviewSource.Practice, positionId, session.Day, countsForMastery: scored,
                accentSlip: accentSlip && scored, errorKind, ct: ct, partlyRight: partlyRight && scored);
        }

        // Points only for graded cards (anti-farming), the box only on Leitner positions. Otherwise 0.
        int awarded = 0, comboBonus = 0, speedBonus = 0, combo = 0;
        // B-657: every exercise pays - with or without a duty (reverses B-538's decision 4), with or without a card box.
        // `scored` already implies a credited atom; the null check is the compiler's proof, not a second rule.
        if (scored && prog is not null && half)
        {
            // B-624 decision 3: half - the box holds and the card comes back at its next due date, no coins (not even the
            // new-content points, which wait for the first right answer), the combo stays where it was.
            combo = prevStreak;
            if (pos.UseLeitner) play.ApplyAccentSlip(pos, prog, session.Day, now);
        }
        else if (paysHalf && prog is not null)
        {
            // B-1561 (decision of 2026-12-16): a card solved with the easier form or the steps pays half the base, as with the
            // hint, and no speed bonus - nothing for the new-content points, which wait for the first free right answer. The
            // box stays where it is and the stamp keeps the card from paying twice today; no combo and no mini chest.
            var cfg = ScoreConfigOf(plan, pos, session.Day);
            var score = scoring.ScoreReview(cfg, isNew: false, prog.Box, prog.Box, wasCorrect: true, combo: 0, hinted: true,
                learningDay.LocalNow, elapsedSeconds);
            if (!await IsAssignmentPositionAsync(pos.Id, ct))
            {
                awarded = score.BasePoints;
                foreach (var c in score.Contributions)
                    db.ChildPointsEntries.Add(new ChildPointsEntry { ChildId = plan.ChildId, Kind = c.Kind, Amount = c.Amount, Reason = c.Reason, CreatedAt = now });
            }
            prog.LastReviewedAt = now;
        }
        else if (scored && prog is not null)
        {
            combo = wasCorrect ? prevStreak + 1 : 0;
            var preBox = prog.Box;
            // B-535: the first graded hit pays the new-content points, once - a wrong first try leaves them for later.
            var isNew = wasCorrect && prog.NewBonusPaidAt is null;
            if (isNew) prog.NewBonusPaidAt = now;
            // The shared clock, not the wall one: ApplyReview stamps LastReviewedAt, which in set mode is the
            // "already named" marker read back above. A second reading would put the stamp outside the window
            // a frozen test clock defines, and then every remaining card would accept the same answer again.
            if (pos.UseLeitner) play.ApplyReview(pos, prog, wasCorrect, verified: typed, session.Day, now);
            // Without a box the stamp alone bounds the pay: a hit scores once per word and day (`alreadyScoredToday`),
            // as the box does on a Leitner position. A miss leaves no stamp - the word may still be got right today.
            else if (wasCorrect) prog.LastReviewedAt = now;

            var cfg = ScoreConfigOf(plan, pos, session.Day);
            // B-223: the hint requested for this card on the round's day halves the pay; one from another day costs nothing.
            var score = scoring.ScoreReview(cfg, isNew, preBox, prog.Box, wasCorrect, combo,
                hinted: prog.HintedOn == session.Day, learningDay.LocalNow, elapsedSeconds);
            // B-1761: a teacher-assigned position pays nothing - the assignment is a duty without coins, so no repetition,
            // combo or speed row either (the position's own points are already 0, but the repetition base is not configurable).
            var pointFree = await IsAssignmentPositionAsync(pos.Id, ct);
            if (!pointFree)
            {
                var contributions = score.Contributions.ToList();
                awarded = score.BasePoints;
                // B-779: every tenth right answer of the round pays a mini chest instead of its fixed base (same expected value);
                // shown at the round's end, so the answer itself reports nothing.
                if (wasCorrect && MiniChest.Falls(hitsBefore + 1) && score.BasePoints > 0)
                {
                    var chest = MiniChest.Draw(sessionId, hitsBefore + 1, score.BasePoints);
                    contributions.RemoveAll(c => c.Kind == PointKind.Base);
                    contributions.Add(new ScoringService.Contribution(PointKind.MiniChest, chest.Coins,
                        $"[{cfg.Label}] Mini-Kiste ({chest.Rarity})"));
                    if (chest.Gems > 0)
                        contributions.Add(new ScoringService.Contribution(PointKind.MiniChestGems, chest.Gems, $"[{cfg.Label}] Mini-Kiste (Epic): 1 Gem"));
                    awarded = 0;
                }
                foreach (var c in contributions)
                    db.ChildPointsEntries.Add(new ChildPointsEntry { ChildId = plan.ChildId, Kind = c.Kind, Amount = c.Amount, Reason = c.Reason, CreatedAt = now });
                comboBonus = score.ComboBonus;
                speedBonus = score.SpeedBonus;
            }

            if (!pointFree && score.Total > 0)
                // The CREDITED entry, not the card it arrived on: in set mode those differ, and the card index is
                // the one value the booking has nothing to do with.
                logger.LogInformation(
                    "Positions-Wiederholung gewertet: Kind {ChildId} Plan {PlanId} Position {PositionId} Item {ItemIndex} " +
                    "→ +{Total} Punkte (Basis {Base}, Combo ×{Combo} +{ComboBonus}, Speed +{SpeedBonus})",
                    plan.ChildId, planId, positionId, prog.ItemIndex, score.Total, score.BasePoints, combo,
                    score.ComboBonus, score.SpeedBonus);
        }
        else if (climbs && prog is not null)
        {
            // The claim moves the box like a review, but it is not one for the score: ReviewCount counts graded reviews
            // only. The new-content points hang on NewBonusPaidAt (B-535), which a claim never sets.
            var reviewCount = prog.ReviewCount;
            play.ApplyReview(pos, prog, wasCorrect, verified: typedAfterIntroduction, session.Day, now);
            prog.ReviewCount = reviewCount;
            // B-657: "I knew it" pays a token coin. Bounded like a review: the claim climbs only when due and not yet
            // reviewed today, and ApplyReview has just stamped today. The combo does not grow on a claim. Like a checked
            // hit it pays on a supervisor's catch-up too (B-542: the catch-up records for the child) - unlike the learn
            // card, whose preview by the supervisor introduces nothing and so learns nothing to pay for.
            if (wasCorrect && !typedAfterIntroduction && !await IsAssignmentPositionAsync(pos.Id, ct))
            {
                var claim = ScoringService.ScoreClaim(ScoreConfigOf(plan, pos, session.Day));
                db.ChildPointsEntries.Add(new ChildPointsEntry { ChildId = plan.ChildId, Kind = claim.Kind, Amount = claim.Amount, Reason = claim.Reason, CreatedAt = now });
                awarded = claim.Amount;
            }
        }

        // B-1561: the solution is on the screen now, so the card pays nothing more today - on a position without a box
        // no miss leaves a stamp, and the repeat below would pay in full for copying it. And it comes back at the end of
        // the round, as often as it takes; only the card at the cursor grows the round (as the learn card, B-643). A
        // remediation round is the list of open tasks read again, so it needs no repeat. Nor does a type whose repeats are
        // learn cards (StageAt): the round would bring back a card of another form than the one given up, and its box
        // brings the word back anyway. The stamp goes on in a supervisor's catch-up too: a graded hit there stamps the
        // child's card as well (B-542), and without it the father's copied solution would pay the child in full.
        if (gaveUp && prog is not null) prog.LastReviewedAt = now;
        var repeatsAsLearnCard = type.IntroductionStage is { } learnStage && type.IsLearnCardStage(learnStage);
        // A given-up card counts only when it comes back right and without help: a miss or an eased answer on the repeat appends
        // it once more (decision of 2026-12-16; the round is not met before). Only appended places are repeats (IsRepeat).
        var returnedRight = (wasCorrect || half) && !eased;
        var repeats = (gaveUp || (position >= 0 && IsRepeat(session, position) && !returnedRight)) && position == session.Cursor
            && !IsRemediationRound(pos, session, type) && !repeatsAsLearnCard;
        if (repeats) session.Order = [.. session.Order, dto.ItemIndex];

        // B-635: a remediation task counts its solutions per stage, and it is done only by a free answer that was right -
        // the stage comes from the session (`eased`), never from what the client sent. Only the child's own answer counts,
        // as only its own encounter introduces (B-433).
        var taskDone = false;
        if (IsRemediationRound(pos, session, type) && User.IsStudent() && prog is not null && wasCorrect)
        {
            prog.SolvedByStage = new Dictionary<int, int>(prog.SolvedByStage ?? [])
            {
                [stage] = (prog.SolvedByStage?.GetValueOrDefault(stage) ?? 0) + 1,
            };
            if (!eased && prog.RemediationDoneAt is null)
            {
                prog.RemediationDoneAt = session.Day;
                taskDone = true;
            }
        }

        AdvanceCursor(session, position, items.Count);

        if (!await TrySaveAnswerAsync(ct)) return null;

        // B-636: the task just done may be the last one - only then does the remediation finish and pay its bonus.
        var completionBonus = taskDone ? await progress.CompleteRemediationIfDoneAsync(pos, plan, session.Day, ct) : 0;

        // Missions read the child's stored state, which a round in the view as child does not change (B-1442).
        if (scored && !session.Impersonated)
            await gamification.EvaluateAndAwardAsync(plan.ChildId, session.Day, ct);

        // The atom just reviewed is introduced now; the set was read before, and the next card may be that atom when a
        // client answered a card other than the cursor's (offline batch).
        if (prog?.IntroducedAt is { } introducedAt) introduced[prog.ItemIndex] = new CardProgress(prog.Box, introducedAt, prog.ImprintedAt,
            prog.RemediationDoneAt != null);
        var done = session.Cursor >= session.Order.Count;
        var next = done ? null : BuildCard(pos, type, dayStage, session, introduced, items, session.Cursor);
        // Without a credited atom there is no solution to name and no box that moved (set mode, wrong answer):
        // the feedback stays empty instead of pointing at the card's own entry, which would both be arbitrary
        // and give away an entry that is still to be asked for.
        return new ReviewOutcome(wasCorrect, creditedIndex is { } shown ? staged[shown].Answer : null,
            awarded, prog?.Box ?? 0, prog?.DueOn, combo, comboBonus, speedBonus, next, done, misspelled,
            creditedIndex is { } explained ? staged[explained].Explanation : null, RepeatsAtEnd: repeats, TaskDone: taskDone,
            CompletionBonus: completionBonus, AccentSlip: accentSlip, Knowledge: knowledge, FieldResults: grade?.Fields,
            PartlyRight: partlyRight,
            // B-1551: how to get there, after a checked miss - free, unlike the hint; a right answer needs no worked solution.
            Steps: typed && !wasCorrect && creditedIndex is { } missed ? staged[missed].Steps : null);
    }

    /// <summary>The save error of the last lost attempt, the inner exception when the retry loses too.</summary>
    private DbUpdateException? lostSave;

    /// <summary>
    /// Saves an answer and says whether it landed (B-1601). <c>false</c> only for a lost race on a unique, primary or
    /// foreign key - the parallel answer stored the card's first progress row first, or the round was removed meanwhile -
    /// and then nothing of this answer is in the database: the caller clears the tracker and works the answer out again.
    /// Any other save error propagates (<see cref="SaveRace"/>).
    /// </summary>
    private async Task<bool> TrySaveAnswerAsync(CancellationToken ct)
    {
        // Kept for the second loss: a lasting foreign-key fault loses both attempts, and its constraint must reach the log.
        lostSave = await SaveRace.TrySaveAsync(db, ct);
        return lostSave is null;
    }

    /// <summary>
    /// The answer to a learn card (B-598): <see cref="ReviewDto.GivenAnswer"/> from recalling it, or <see
    /// cref="ReviewDto.GaveUp"/> when the child gave up (B-686), and - only from an older client, the card no longer
    /// asks it - <see cref="ReviewDto.WasKnown"/> from uncovering it. Neither counts as a graded hit nor moves a box
    /// (decision 2: the solution lay on the device) - only the first right recall from memory pays the new-content
    /// points, once per word (B-657); the word counts as introduced, and the recall (plus a sent WasKnown) goes into
    /// the learning history as rows that count for no mastery - a recall given up keeps no answer, a wrong one keeps
    /// what was written (decisions 6, 8). B-643: a right free recall imprints the word; given up, wrong or answered in
    /// an easier form (<paramref name="easedStage"/>), the card comes back at the end of the round, as often as it
    /// takes.
    /// </summary>
    /// <remarks>
    /// Only the card at the cursor is appended: an answer for an index outside the round, or a learn card answered again
    /// after the round moved on, would otherwise grow the round with a card it never served.
    /// </remarks>
    private async Task<ActionResult<ReviewOutcome>?> LearnCardReviewAsync(StudyPlan plan, PlanPosition pos,
        PracticeSession session, IExerciseType type, int dayStage, Dictionary<int, CardProgress> introduced,
        IReadOnlyList<ContentItem> items, IReadOnlyList<ContentItem> staged, ContentItem item, ReviewDto dto,
        int position, int? easedStage, CancellationToken ct)
    {
        var index = dto.ItemIndex;
        var atCursor = position == session.Cursor;
        // B-625: an eased recall is graded in the form it was shown in - one field per part where the eased stage asks so,
        // from the same staged list the card was built from (the learn card's own form).
        var fieldParts = easedStage is { } eased && PositionPlayService.PlayedExercise(pos, session.Day) is { } shown
            ? PositionPlayService.FieldParts(PositionPlayService.ConfigOf(shown), staged, item, type, eased)
            : null;
        var recalled = !string.IsNullOrWhiteSpace(dto.GivenAnswer)
            && grader.GradeTyped(dto.GivenAnswer, item, fieldParts, accentLenient: false).Correct;
        // B-643, risk 4: a recall counts only for the card the round stands on. An answer for a place the round has passed
        // is a late copy (sent twice, second tab). And the repeat right after the word's own eased answer counts only once
        // the client reported it visible (B-530): before that the same eased answer sent twice would land on it and imprint
        // a word whose learn card the child never saw again.
        var lastAnswerAt = session.Reviews.Count > 0 ? session.Reviews.Max(r => r.At) : (DateTime?)null;
        var echoOfEased = atCursor && position > 0 && session.Order[position - 1] == index
            && session.EasedStages?.ContainsKey(position - 1) == true
            && !(session.CardShownAt is { } shownAt && lastAnswerAt is { } la && shownAt > la);
        var recallCounts = recalled && easedStage is null && position >= session.Cursor && !echoOfEased;
        var prog = await play.ProgressForAsync(pos, session.Day, index, ct);
        // Only the child's own encounter introduces (B-433), as in every other review.
        if (User.IsStudent() && prog.IntroducedAt is null)
        {
            prog.IntroducedAt = session.Day;
            prog.DueOn ??= session.Day;
        }
        var now = time.GetUtcNow().UtcDateTime;
        // B-657: the first time a new word is written from memory is where it is learnt - it pays the new-content points
        // the first checked hit would pay, once per word (NewBonusPaidAt; a later ladder hit then pays repetition only).
        var awarded = 0;
        if (User.IsStudent() && recallCounts && prog.ImprintedAt is null && prog.NewBonusPaidAt is null)
        {
            var learnt = scoring.ScoreNewWordRecall(ScoreConfigOf(plan, pos, session.Day), learningDay.LocalNow);
            // A position may set its new-content points to 0, and a time slot may round them down to 0: no empty row.
            // A teacher-assigned position (B-1761) pays nothing at all.
            if (await IsAssignmentPositionAsync(pos.Id, ct)) learnt = learnt with { Amount = 0 };
            if (learnt.Amount > 0)
                db.ChildPointsEntries.Add(new ChildPointsEntry { ChildId = plan.ChildId, Kind = learnt.Kind, Amount = learnt.Amount, Reason = learnt.Reason, CreatedAt = now });
            prog.NewBonusPaidAt = now;
            awarded = learnt.Amount;
        }
        // B-643: imprinted only by the free recall, right and without help - the stage comes from the session, so an eased
        // card sent as free text imprints nothing. Only the child's own answer counts (B-433).
        if (User.IsStudent() && recallCounts) prog.ImprintedAt ??= session.Day;

        // A review without a hit: the round counts as played, and the combo does not grow on a card that pays nothing.
        db.ReviewEvents.Add(new ReviewEvent { PracticeSessionId = session.Id, WasCorrect = false, At = now });
        // An answer carrying no result at all is no verdict (B-433) - it introduces the word and leaves neither a history
        // row nor a repeat. B-686: the card no longer asks whether the word was known (answered "yes" by reflex, read by
        // nothing), so giving up says so explicitly with GaveUp; WasKnown only still arrives from an older client.
        var verdict = dto.GaveUp || dto.WasKnown is not null || !string.IsNullOrWhiteSpace(dto.GivenAnswer);
        if (dto.WasKnown is { } wasKnown)
        {
            await itemProgress.RecordAsync(plan.ChildId, PositionPlayService.PlayedExerciseId(pos, session.Day), item, wasKnown,
                (int)TestStage.SelfAssess, null, ItemReviewSource.Practice, pos.Id, session.Day, countsForMastery: false, accentSlip: false,
                errorKind: null, ct: ct);
        }
        // The recall's row carries the form it was answered in: an eased recall is no recall from memory.
        KnowledgeJump? knowledge = null;
        if (verdict)
        {
            // B-732: the recall is written - given up is a word not known; an eased form may be a pick. An older client's bare
            // "known" claim carries no text and no kind.
            var errorKind = (dto.GaveUp || !string.IsNullOrWhiteSpace(dto.GivenAnswer))
                && PositionPlayService.PlayedExercise(pos, session.Day) is { } played
                ? await classifier.ClassifyAsync(type, PositionPlayService.ConfigOf(played), staged, item, easedStage ?? (int)TestStage.LearnCard,
                    dto.GivenAnswer, recalled, fieldParts, ct)
                : null;
            knowledge = await itemProgress.RecordAsync(plan.ChildId, PositionPlayService.PlayedExerciseId(pos, session.Day), item, recalled, easedStage ?? (int)TestStage.LearnCard,
                string.IsNullOrWhiteSpace(dto.GivenAnswer) ? null : dto.GivenAnswer, ItemReviewSource.Practice, pos.Id,
                session.Day, countsForMastery: false, accentSlip: false, errorKind, ct: ct);
        }

        // B-643 (decisions 4 and 8): given up, wrong or answered with help, the word comes back at the end of the round as a
        // whole learn card - as often as it takes; the ✕ is the way out. Only the card at the cursor grows the round.
        var repeats = verdict && !recallCounts && atCursor;
        if (repeats) session.Order = [.. session.Order, index];

        AdvanceCursor(session, position, items.Count);
        if (!await TrySaveAnswerAsync(ct)) return null;

        if (prog.IntroducedAt is { } introducedAt) introduced[index] = new CardProgress(prog.Box, introducedAt, prog.ImprintedAt,
            prog.RemediationDoneAt != null);
        var done = session.Cursor >= session.Order.Count;
        var next = done ? null : BuildCard(pos, type, dayStage, session, introduced, items, session.Cursor);
        var misspelled = !recalled && !string.IsNullOrWhiteSpace(dto.GivenAnswer)
            && grader.IsMisspelled(dto.GivenAnswer, item, staged);
        return new ReviewOutcome(recalled, item.Answer, awarded, prog.Box, prog.DueOn, 0, 0, 0, next, done, misspelled,
            item.Explanation, repeats, Knowledge: knowledge);
    }

    /// <summary>
    /// Ends the session and evaluates time-based missions. A round that was in flight when the plan expired
    /// or was switched off can still be closed; only the goal points are withheld then. The answer carries the round's
    /// loot (B-1154); closing again books nothing new and reports the same loot.
    /// </summary>
    [HttpPost("{sessionId:int}/end")]
    [AdmitsImpersonation]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SessionResponse>> End(int planId, int positionId, int sessionId, CancellationToken ct = default)
    {
        var session = await GetSession(planId, positionId, sessionId, ct);
        if (session is null) return NotFound();
        var plan = (await GetPlan(planId, ct))!;
        // Anti-cheat: the booking below does NOT check `Active` itself, so a plan deactivated or expired
        // mid-round could otherwise still be driven to the points of the running period.
        // Closing the round is not the danger and stays allowed on purpose: rejecting the write would leave the
        // session open forever (the frontend closes it from an effect cleanup and swallows the error), and an
        // open session is worth no less to the child than a closed one - the goal rule reads cursor and order,
        // not EndedAt.
        // A round in the view as child (B-1442) books nothing either: the evaluations below save on their own.
        var payable = !session.Impersonated
            && (!User.IsStudent() || PositionPlayService.PlanPlayableForChild(plan, learningDay.Today));
        // B-1154: every credit this close books belongs to the round - stamped at the save.
        ledgerRun.Practice(session.Id, plan.ChildId);

        // The first close keeps its time: a second one (the cleanup after the loot screen's own call) changes nothing.
        session.EndedAt ??= time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        var chestEarned = false;
        if (payable)
        {
            // The position's goal points (idempotent): this mainly covers pure content/reading exercises whose goal
            // is met by a round played far enough. BEFORE the gamification, so that missions see the credit.
            await progress.EvaluateAndAwardAsync(plan, session.Day, ct);
            await gamification.EvaluateAndAwardAsync(plan.ChildId, session.Day, ct);
            // The daily reward box: same occasion as the goal reward above, once the daily goals of all the child's active
            // plans are met (B-535, B-606) - not just those of the plan played here. Its result names the round that earned it.
            chestEarned = await dailyBox.EvaluateAndAwardAsync(plan.ChildId, session.Day, ct);
        }
        // The streak is recomputed at every close, after the evaluations: a resumed round may complete the day later. The
        // chest is the one loot fact kept on the round (a second close must not lose it to the box's idempotency); it is
        // written by a bulk update because an evaluator that lost a race clears the change tracker, which would detach the session.
        var streak = await loot.StreaksAsync(plan.ChildId, session.Day, ct);
        await db.PracticeSessions.Where(s => s.Id == session.Id).ExecuteUpdateAsync(u => u
            .SetProperty(s => s.LootChestEarned, s => s.LootChestEarned || chestEarned), ct);
        session.LootChestEarned |= chestEarned;
        return await MapAsync(session, withAttempts: true, ct)
            with
        { Loot = await loot.OfPracticeAsync(session, plan.ChildId, session.LootChestEarned, streak, ct) };
    }
}
