using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// Position CRUD of the new study plan model: the father assembles a study plan from <b>global</b>
/// catalog exercises. Each <see cref="PlanPosition"/> refers to an <see cref="Exercise"/>
/// (the content stays there – no copy) and carries its own overrides (stage/count/scope),
/// goals (cadence + threshold), points and Leitner settings. The positions are played via
/// the <see cref="PositionPracticeController"/> or <see cref="PositionTestsController"/>.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Supervisor + "/study-plans/{planId:int}/positions")]
[Tags("Supervisor – Plan Positions")]
[Produces("application/json")]
[Authorize(Roles = Roles.Supervisor)]
[ServiceFilter(typeof(PlanOwnershipFilter))]
public class PlanPositionsController(PuglingDbContext db, ExercisePermissionService perms, ExerciseTypeRegistry types,
    TimeProvider time, LearningDay learningDay, PositionProgressService progress, PositionPlayService play,
    ClassTestPrepService prep) : ControllerBase
{
    /// <summary>
    /// Why the position cannot be linked to class test <paramref name="testId"/> (B-1694), or <c>null</c>: the test must belong
    /// to the plan's child - the plan's ownership filter then covers it too - and, where both carry a subject, to the plan's.
    /// A foreign test answers like an unknown one, so the link does not reveal which tests exist.
    /// </summary>
    private async Task<string?> SourceTestProblemAsync(int planId, int testId, CancellationToken ct)
    {
        var plan = await db.StudyPlans.AsNoTracking().Where(p => p.Id == planId)
            .Select(p => new { p.ChildId, p.SubjectId }).FirstAsync(ct);
        var test = await db.Klassenarbeiten.AsNoTracking().Where(k => k.Id == testId)
            .Select(k => new { k.ChildId, k.SubjectId }).FirstOrDefaultAsync(ct);
        if (test is null || test.ChildId != plan.ChildId)
            return $"sourceKlassenarbeitId {testId} is not a class test of this plan's child.";
        return test.SubjectId is { } testSubject && plan.SubjectId is { } planSubject && testSubject != planSubject
            ? $"Class test {testId} is in another subject than this plan; a position prepares a test of its own subject."
            : null;
    }

    /// <summary>
    /// Lets a linked position take its end from the test right away (B-1694): the one rule for that end is the preparation
    /// reconcile, and the response must show what the child will owe - not wait for the child's next login.
    /// </summary>
    private async Task ReconcileLinkedAsync(PlanPosition pos, CancellationToken ct)
    {
        if (pos.SourceKlassenarbeitId is null) return;
        var childId = await db.StudyPlans.Where(p => p.Id == pos.StudyPlanId).Select(p => p.ChildId).FirstAsync(ct);
        await prep.ReconcileAsync(childId, learningDay.Today, ct);
    }

    /// <summary>
    /// A vocabulary list below <see cref="VocabularyLimits.MinWords"/> words, assigned without the adult's explicit
    /// <c>AllowShortList</c>, as a message - or <c>null</c>. Checked on assigning, not on creating: "create first, fill later"
    /// is a wanted path, and only the adult knows whether a short list is the whole unit.
    /// </summary>
    private async Task<string?> ShortListProblemAsync(Exercise exercise, bool? allowShortList, CancellationToken ct)
    {
        if (allowShortList == true || ExerciseTypeRegistry.MinWordsToAssign(types.ByKey(exercise.Type)) is not int minWords)
            return null;
        var words = await db.ExerciseItems.CountAsync(i => i.ExerciseId == exercise.Id, ct);
        return words >= minWords ? null
            : $"This vocabulary exercise has only {words} words; a study plan takes at least {minWords}. "
              + "If the list is the whole unit, assign it with allowShortList = true.";
    }

    /// <summary>
    /// Is the exercise <b>not yet filled</b>? Applies only to types that carry their content as an item table
    /// (<see cref="StoreResolution.ItemTable"/>, currently vocabulary): there, "no item" is an unfinished
    /// data state. For all other types the question would be misframed – an essay *never* has items,
    /// a math drill generates its tasks from rules. That's why this doesn't check for "checkable content"
    /// (that may legitimately be 0), but for the one form of emptiness that nobody intended.
    /// </summary>
    // No default for `ct`: it would make the call site look correct while the client's cancellation fizzles out.
    private async Task<bool> IsUnfilledAsync(Exercise exercise, CancellationToken ct) =>
        types.ByKey(exercise.Type)?.StoreResolution == StoreResolution.ItemTable
        && !await db.ExerciseItems.AnyAsync(i => i.ExerciseId == exercise.Id, ct);

    // The supervisor reads the position as it plays today (B-849): a level raised today shows from tomorrow.
    private async Task<PositionResponse> MapAsync(PlanPosition p, CancellationToken ct)
    {
        var today = learningDay.Today;
        return Map(p, today, await play.EnforcedTaskNewWordsAsync([p.Id], today, ct), await SchoolStuffUnitIdsAsync(p.StudyPlanId, today, ct));
    }

    /// <summary>How far back a confirmed homework still counts as "the school's current material" (B-5207 decision 1).</summary>
    private const int SchoolStuffDays = 28;

    /// <summary>
    /// The units the plan's child was set homework on lately (B-5207): only a confirmed assignment (<c>StoffSeriesUnitId</c>)
    /// counts - a suggestion read from the text never does - and only one due no earlier than <see cref="SchoolStuffDays"/> days
    /// ago; one still due later is the school's current material too.
    /// One query per read of a plan.
    /// </summary>
    private async Task<IReadOnlySet<int>> SchoolStuffUnitIdsAsync(int planId, DateOnly today, CancellationToken ct)
    {
        var since = today.AddDays(-SchoolStuffDays);
        var ids = await db.Homeworks.AsNoTracking()
            .Where(h => h.StoffSeriesUnitId != null && h.DueOn >= since
                && h.ChildId == db.StudyPlans.Where(sp => sp.Id == planId).Select(sp => sp.ChildId).FirstOrDefault())
            .Select(h => h.StoffSeriesUnitId!.Value).Distinct().ToListAsync(ct);
        return ids.ToHashSet();
    }

    // `tasks`: today's enforced task per position (B-1038), whose new words the play applies instead of the position's dose.
    private PositionResponse Map(PlanPosition p, DateOnly today, IReadOnlyDictionary<int, int> tasks, IReadOnlySet<int> stuffUnits)
    {
        var task = tasks.TryGetValue(p.Id, out var n) ? n : (int?)null;
        var dose = PositionPlayService.DoseInForce(p, types, today, task);
        return new(p.Id, p.StudyPlanId, p.ExerciseId, p.Exercise?.Title ?? "", p.Exercise?.Type.ToString() ?? "",
            p.Order, p.Stage, p.ItemCount, p.Scope, p.Cadence, p.OrderStrategy, p.GoalThreshold, p.RequireTypedTest,
            p.UseLeitner, p.MaxBox, p.BoxIntervalDays, p.StageSchedule, p.PointsGoalMet, p.PenaltyCoins, p.NewContentPoints,
            p.ComboThreshold, p.ComboBonusPoints, p.SpeedThresholdSeconds, p.SpeedBonusPoints, p.TimeSlots,
            p.NewItemsPerDay, dose ?? 0,
            // B-848: judged on the exercise the position plays, whose type a prerequisite may not share.
            types.ByKey(PositionPlayService.PlayedExercise(p, today)?.Type ?? "") is { } type
                ? PositionPlayService.LearningCheckOf(p, type, today) : null,
            p.ForgivingDemotion, p.Remediation, p.CompletionBonus, p.CompletedOn, p.CurrentBuildLevel,
            PositionPlayService.BuildPathOf(p, today), p.AccentLenient, task is not null ? dose : null,
            p.SourceKlassenarbeitId, p.DutyUntil,
            // B-882: only while the raise still waits - after its day the level simply plays.
            p.BuildLevelEffectiveOn is { } waits && waits > today ? waits : null,
            p.TowerLevelsPerTest,
            p.Exercise?.SeriesUnit?.Series?.Name, p.Exercise?.SeriesUnit?.Label, p.Exercise?.BookPages,
            p.Exercise is { SeriesUnitId: var unitId } && stuffUnits.Contains(unitId));
    }

    /// <summary>All positions of the study plan in their order.</summary>
    [HttpGet]
    public async Task<IEnumerable<PositionResponse>> List(int planId, CancellationToken ct = default)
    {
        var positions = await db.PlanPositions.AsNoTracking()
            .Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites)
            .Include(p => p.Exercise).ThenInclude(e => e!.SeriesUnit).ThenInclude(u => u!.Series)
            .Where(p => p.StudyPlanId == planId)
            .OrderBy(p => p.Order).ThenBy(p => p.Id)
            .ToListAsync(ct);
        var today = learningDay.Today;
        var tasks = await play.EnforcedTaskNewWordsAsync([.. positions.Select(p => p.Id)], today, ct);
        var stuffUnits = await SchoolStuffUnitIdsAsync(planId, today, ct);
        return positions.Select(p => Map(p, today, tasks, stuffUnits));
    }

    // No default for `ct` (as in IsUnfilledAsync): it would make the call site look correct while the
    // client's cancellation fizzles out.
    private Task<PlanPosition?> FindAsync(int planId, int positionId, CancellationToken ct) =>
        db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites)
            .Include(p => p.Exercise).ThenInclude(e => e!.SeriesUnit).ThenInclude(u => u!.Series)
            .FirstOrDefaultAsync(p => p.Id == positionId && p.StudyPlanId == planId, ct);

    /*
     * The goal threshold is a PERCENTAGE (see PlanPosition.GoalThreshold). Without this check, mistaking it for a
     * hit count is silent and works exactly backwards: "3" takes the teeth out of the duty instead of sharpening it
     * (every attempt above 3 % passes). `null` stays the way to say "default" - 0 would be a second spelling of it.
     */
    private static string? ThresholdProblem(int? goalThreshold) =>
        goalThreshold is null or (>= 1 and <= 100)
            ? null
            : "goalThreshold is a pass percentage and must be between 1 and 100 (omit it for the default of 80).";

    // B-852: a level picks words and types none, so it cannot stand in for a test that must be typed.
    private static string? TowerLevelsProblem(int? levels, bool requireTypedTest) => levels switch
    {
        null or 0 => null,
        < 0 or > 5 => "towerLevelsPerTest must be between 0 and 5 (0 = off).",
        _ when requireTypedTest => "towerLevelsPerTest cannot be combined with requireTypedTest: a tower level picks words, it types none.",
        _ => null,
    };

    /// <summary>Upper bound of a time-slot factor - beyond this it is a typo, not a setting.</summary>
    private const double MaxMultiplier = 10.0;

    // The rule moved to GoalPointsPolicy (B-192): the catalog search needs the same figure to pre-fill
    // the form with what will actually apply, and a rule that two callers derive separately is the kind
    // of duplicate this repo has paid for. Bound, fallback and their reasoning live there now.

    // The daily dose (B-04) is a count of contents; the upper bound only keeps a typo from reading as "no cap".
    private static string? DoseProblem(int? newItemsPerDay) =>
        newItemsPerDay is < 0 or > 200 ? "newItemsPerDay must be between 0 and 200 (0 = no cap)." : null;

    // Without the Leitner box every known content is due every day, so a dose would only delay the day the round
    // carries the whole pool - the two settings only work together.
    private static string? DoseNeedsLeitnerProblem(int newItemsPerDay, bool useLeitner) =>
        newItemsPerDay > 0 && !useLeitner ? "A daily dose (newItemsPerDay) needs the Leitner box (useLeitner: true); without the box, send newItemsPerDay: 0 in the same request." : null;

    // A set-graded exercise (an unordered list) accepts any entry not yet named - but only among the cards of the
    // round. A dose would freeze a few of them, and a right answer outside that hidden choice would count as wrong.
    private string? DoseOnSetProblem(Exercise exercise, int newItemsPerDay) =>
        newItemsPerDay > 0 && types.ByKey(exercise.Type)?.GradesAsSet(PositionPlayService.ConfigOf(exercise)) == true
            ? "A daily dose (newItemsPerDay) does not fit an exercise whose entries may be named in any order."
            : null;

    /// <summary>
    /// Upper bound on the number of windows per position: a day has 24 hours, and the column is deliberately
    /// unbounded (JSON) - without a limit a client could store an arbitrarily long list there.
    /// </summary>
    private const int MaxTimeSlots = 24;

    /*
     * Both checks catch the same failure mode as the percentage threshold above - the setting that looks valid
     * and does NOTHING: a slot with start >= end never applies, and a factor of 0 takes the points away from
     * every correct answer inside it.
     *
     * OVERLAP is deliberately not checked: it is explicitly allowed and the choice stays deterministic anyway
     * (the narrowest slot wins). Forbidding it would add a validation case to a place that has none on purpose.
     */
    private static string? TimeSlotProblem(List<ScoringTimeSlot>? slots)
    {
        if (slots is null) return null;
        if (slots.Count > MaxTimeSlots)
            return $"A position takes at most {MaxTimeSlots} time slots (got {slots.Count}).";
        foreach (var slot in slots)
        {
            if (slot.Start >= slot.End)
                return $"A time slot needs start < end (got {slot.Start:HH\\:mm}–{slot.End:HH\\:mm}); a slot ending before it starts never applies.";
            if (slot.Multiplier <= 0 || slot.Multiplier > MaxMultiplier)
                return $"A time slot multiplier must be above 0 and at most {MaxMultiplier:0.#} (got {slot.Multiplier:0.##}).";
        }
        return null;
    }

    // Remediation (B-635) plays a ladder of easier forms; a type without one would start as free text and stay there,
    // with an "easier" button that can never work. An exercise without tasks (a cloze without gaps) has an empty pool: no
    // answer can ever finish the remediation, and "until done" would charge its penalty forever (B-668). The pool cannot
    // shrink to empty later - a played exercise's list may not get shorter (B-328) - so this is the one entry.
    private static string? RemediationProblem(IExerciseType? type, Exercise exercise) =>
        type is null || !type.SupportsRemediation
            ? "Remediation needs an exercise type that can be made easier step by step (currently: cloze)."
            : type.ItemsOf(exercise.ConfigJson).Count == 0
                ? "Remediation needs an exercise with at least one task; this one has none."
                : null;

    // B-636: "daily, until done" ends with the last remediation task - on any other position nothing would ever end it, and
    // the duty would cost its penalty forever. The bonus range keeps a typo from paying a fortune.
    private const int MaxCompletionBonus = 1000;

    private static string? UntilDoneProblem(GoalCadence cadence, bool remediation, int? bonus) =>
        cadence == GoalCadence.UntilDone && !remediation
            ? "The cadence \"daily, until done\" needs remediation switched on; nothing else can ever finish it."
            : bonus is < 0 or > MaxCompletionBonus
                ? $"The completion bonus must be between 0 and {MaxCompletionBonus} (got {bonus})."
                : null;

    // B-848: a build level needs a prerequisite on that level (level 3, the target, needs any), and the three are all.
    // Judged only when a level is set now: a prerequisite the creator moves later must not lock the father out of the rest.
    private static string? BuildLevelProblem(Exercise exercise, int? level)
    {
        if (level is null) return null;
        if (level is < 1 or > Exercise.BuildLevelTarget)
            return $"currentBuildLevel must be between 1 and {Exercise.BuildLevelTarget} ({Exercise.BuildLevelTarget} = the exercise itself).";
        var prerequisites = exercise.Prerequisites ?? [];
        if (prerequisites.Count == 0)
            return "This exercise has no prerequisites, so it has no build path; omit currentBuildLevel.";
        return level < Exercise.BuildLevelTarget && !prerequisites.Any(e => e.BuildLevel == level)
            ? $"This exercise has no prerequisite on build level {level}."
            : null;
    }

    // B-848: the exercise a level plays - the target's prerequisite on it (lowest id, as PositionPlayService picks), or the
    // target itself. The checks that judge what the child plays (execute right, remediation) run on this one.
    private static Exercise PlayedAt(Exercise target, int? level) =>
        level is { } l && l < Exercise.BuildLevelTarget
            ? (target.Prerequisites ?? []).Where(e => e.BuildLevel == l).MinBy(e => e.Id) ?? target
            : target;

    private const string PrerequisiteNotExecutable =
        "The exercise on this build level is not publicly assignable; you need execute permission from its owner.";

    // B-848: the round frozen at its start and the open test hold item indices of the old level's exercise - switching
    // under them would grade the child's answers against another exercise. Today's only: an abandoned round of an earlier
    // day plays nothing any more.
    private async Task<bool> InPlayTodayAsync(int positionId, CancellationToken ct)
    {
        var today = learningDay.Today;
        if (await db.TestAttempts.AnyAsync(t => t.PlanPositionId == positionId && t.Day == today && t.CompletedAt == null
                && !t.BySupervisor, ct))
            return true;
        // Order is a JSON column; the cursor comparison runs in memory over today's few rounds.
        return (await db.PracticeSessions.AsNoTracking()
                .Where(s => s.PlanPositionId == positionId && s.Day == today && s.Mode == PlayMode.Lern && s.EndedAt == null)
                .Select(s => new { s.Cursor, s.Order })
                .ToListAsync(ct))
            .Any(s => s.Cursor < s.Order.Count);
    }

    // B-848, decision 3 (B-701 E6): until a duty can follow the level (B-702), a build path takes no daily or weekly duty -
    // the goal would be judged on whatever level the child happens to play.
    private static string? BuildLevelCadenceProblem(int? level, GoalCadence cadence) =>
        level is not null && cadence is GoalCadence.Daily or GoalCadence.Weekly
            ? "A position on a build path takes no daily or weekly duty yet; choose no duty or \"daily, until done\"."
            : null;

    // Why an invalid stage matters (it reveals the answer instead of breaking) and why the check is shared with
    // the creator's `DefaultStage`: see StageValidation. The schedule is checked step by step - one bad day would
    // be enough to hand out the solutions on that day.
    private string? StageProblem(Exercise exercise, int? stage, List<StageStep>? schedule) =>
        StageValidation.ProblemText(types.ByKey(exercise.Type),
            [stage, .. schedule?.Select(s => (int?)s.Stage) ?? []]);

    /// <summary>A single position.</summary>
    [HttpGet("{positionId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PositionResponse>> Get(int planId, int positionId, CancellationToken ct = default)
    {
        var pos = await FindAsync(planId, positionId, ct);
        return pos is null ? NotFound() : await MapAsync(pos, ct);
    }

    /// <summary>Adds a position to the study plan for a catalog exercise.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PositionResponse>> Create(int planId, CreatePositionDto dto, CancellationToken ct)
    {
        if ((ThresholdProblem(dto.GoalThreshold) ?? TimeSlotProblem(dto.TimeSlots) ?? DoseProblem(dto.NewItemsPerDay)) is { } problem)
            return this.ProblemWithCode(ApiErrors.ValidationError, problem);

        // The exercise is read and the position stored under the write lock the exercise's delete takes (B-1602): a delete
        // between the two would leave the insert to the foreign key - a 500 instead of the 400 below. On SQLite the
        // transaction begins IMMEDIATE, so whichever comes second waits and then sees the first one's saved state.
        await using var exerciseLock = await db.Database.BeginTransactionAsync(ct);
        var exercise = await db.Exercises.Include(e => e.Prerequisites).Include(e => e.SeriesUnit).ThenInclude(u => u!.Series)
            .FirstOrDefaultAsync(e => e.Id == dto.ExerciseId, ct);
        if (exercise is null) return this.ProblemWithCode(ApiErrors.InvalidReference, $"Exercise {dto.ExerciseId} not found.");
        // Inside the lock as well: a class test's delete takes it too, so the link cannot point at a test deleted meanwhile.
        if (dto.SourceKlassenarbeitId is { } sourceTest && await SourceTestProblemAsync(planId, sourceTest, ct) is { } sourceProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, sourceProblem);
        // Execute gate: an exercise that is not publicly executable may only be assigned by someone holding an owner/write/execute right.
        if (!await perms.CanExecuteAsync(User, exercise, ct))
            return this.ProblemWithCode(ApiErrors.ExerciseNotExecutable, "This exercise is not publicly assignable; you need execute permission from its owner.");
        // An unfilled exercise has to be stopped here, not at creation: "create first, fill later" is a wanted
        // path (POST with empty refs, then /items or /refs-from-tags). Only assigning turns the gap into a
        // problem - the child would get an obligation it cannot play, and used to learn about it only in the
        // test as "no_checkable_content".
        if (await IsUnfilledAsync(exercise, ct))
            return this.ProblemWithCode(ApiErrors.ExerciseEmpty,
                "This exercise has no items yet. Add its content before assigning it to a study plan.");
        if (await ShortListProblemAsync(exercise, dto.AllowShortList, ct) is { } shortList)
            return this.ProblemWithCode(ApiErrors.VocabularyListTooShort, shortList);
        // Only checkable once the exercise (and thus its type) is known - unlike the threshold above.
        if (StageProblem(exercise, dto.Stage, dto.StageSchedule) is { } stageProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, stageProblem);
        if (TowerLevelsProblem(dto.TowerLevelsPerTest, dto.RequireTypedTest ?? exercise.DefaultRequireTypedTest) is { } towerProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, towerProblem);
        // The EFFECTIVE value (position override, otherwise the exercise's own default) - an unfulfillable
        // setting must not slip through just because the position itself left it unset (B-93).
        var effectiveRequireTypedTest = dto.RequireTypedTest ?? exercise.DefaultRequireTypedTest;
        var createType = types.ByKey(exercise.Type);
        if (RequireTypedTestValidation.ProblemText(createType, effectiveRequireTypedTest) is { } typedProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, typedProblem);
        if (createType is not null && RequireTypedTestValidation.UnreachableProblemText(createType, effectiveRequireTypedTest,
                dto.Stage ?? exercise.DefaultStage ?? createType.DefaultStage, dto.StageSchedule) is { } unreachableOnCreate)
            return this.ProblemWithCode(ApiErrors.TypedTestUnreachable, unreachableOnCreate);

        if ((DoseNeedsLeitnerProblem(dto.NewItemsPerDay ?? 0, dto.UseLeitner ?? exercise.DefaultUseLeitner)
                ?? DoseOnSetProblem(exercise, dto.NewItemsPerDay ?? 0)) is { } doseProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, doseProblem);
        if (dto.Remediation == true && RemediationProblem(createType, exercise) is { } remediationProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, remediationProblem);
        if (UntilDoneProblem(dto.Cadence ?? GoalCadence.None, dto.Remediation ?? false, dto.CompletionBonus) is { } untilDoneProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, untilDoneProblem);
        if ((BuildLevelProblem(exercise, dto.CurrentBuildLevel)
                ?? BuildLevelCadenceProblem(dto.CurrentBuildLevel, dto.Cadence ?? GoalCadence.None)) is { } buildProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, buildProblem);
        // The child plays the prerequisite: its execute gate and its fitness for remediation count, not only the target's.
        if (PlayedAt(exercise, dto.CurrentBuildLevel) is var createPlayed && createPlayed.Id != exercise.Id)
        {
            if (!await perms.CanExecuteAsync(User, createPlayed, ct))
                return this.ProblemWithCode(ApiErrors.ExerciseNotExecutable, PrerequisiteNotExecutable);
            if (dto.Remediation == true && RemediationProblem(types.ByKey(createPlayed.Type), createPlayed) is { } playedRemediation)
                return this.ProblemWithCode(ApiErrors.ValidationError, playedRemediation);
        }

        var order = dto.Order ?? ((await db.PlanPositions.Where(p => p.StudyPlanId == planId)
            .MaxAsync(p => (int?)p.Order, ct)) ?? -1) + 1;
        var sb = exercise.SuggestedBonus;

        var createdAt = time.GetUtcNow().UtcDateTime;
        var pos = new PlanPosition
        {
            // The same clock as the day logic that reads it (B-476: a word's ladder counts from the day its position
            // joined the plan); the entity's wall-clock default would put the two on different calendars under test.
            CreatedAt = createdAt,
            DutySince = learningDay.DayOf(createdAt),
            StudyPlanId = planId,
            ExerciseId = dto.ExerciseId,
            Order = order,
            Stage = dto.Stage,
            ItemCount = dto.ItemCount,
            Scope = dto.Scope ?? ItemScope.All,
            Cadence = dto.Cadence ?? GoalCadence.None,
            OrderStrategy = dto.OrderStrategy ?? PracticeOrder.WeakestFirst,
            GoalThreshold = dto.GoalThreshold,
            // Leitner/typed inherit their default from the exercise (hybrid principle) as long as the position says nothing.
            RequireTypedTest = dto.RequireTypedTest ?? exercise.DefaultRequireTypedTest,
            UseLeitner = dto.UseLeitner ?? exercise.DefaultUseLeitner,
            MaxBox = dto.MaxBox is > 0 ? dto.MaxBox.Value : 5,
            // How hard a miss resets is a statement about this obligation, not the material: no exercise default.
            ForgivingDemotion = dto.ForgivingDemotion ?? false,
            Remediation = dto.Remediation ?? false,
            // B-624 decision 4: lenient unless the father asks for strict accents.
            AccentLenient = dto.AccentLenient ?? true,
            CompletionBonus = dto.CompletionBonus ?? 0,
            TowerLevelsPerTest = dto.TowerLevelsPerTest ?? 0,
            // Empty means "method default" here as in the PATCH (B-547) - no third state next to "default" and "own".
            BoxIntervalDays = dto.BoxIntervalDays is { Count: > 0 } intervals ? intervals : null,
            StageSchedule = dto.StageSchedule is { Count: > 0 } schedule ? schedule : null,
            // Points/bonus: position override → exercise suggestion → model default.
            //
            // The target reward takes the creator's recommendation (B-45), but only within bounds on BOTH
            // sides. A 0 must not win: an old exercise left at 0 would drag every newly created position
            // down to zero target points - a silent regression against the previous hard 20. And a figure
            // above `GoalPointsPolicy.MaxInherited` is a typo or an abuse, not a setting (see there). Like
            // `SuggestedBonus` below this is copied ONCE; a creator raising the recommendation later does
            // not move study plans that are already running.
            PointsGoalMet = dto.PointsGoalMet ?? GoalPointsPolicy.Effective(exercise.RewardPoints),
            // The penalty is opt-in per position (default 0 = reward only, the previous behavior).
            PenaltyCoins = dto.PenaltyCoins ?? 0,
            NewContentPoints = dto.NewContentPoints ?? sb?.NewContentPoints ?? 10,
            ComboThreshold = dto.ComboThreshold ?? sb?.ComboThreshold ?? 5,
            ComboBonusPoints = dto.ComboBonusPoints ?? sb?.ComboBonusPoints ?? 5,
            SpeedThresholdSeconds = dto.SpeedThresholdSeconds ?? sb?.SpeedThresholdSeconds ?? 0,
            SpeedBonusPoints = dto.SpeedBonusPoints ?? sb?.SpeedBonusPoints ?? 0,
            // No exercise suggestion behind it: a time of day is a statement about the family's day, not about
            // the teaching material. An empty list is stored as null, so "no window" has one spelling only.
            TimeSlots = dto.TimeSlots is { Count: > 0 } ? dto.TimeSlots : null,
            NewItemsPerDay = dto.NewItemsPerDay ?? 0,
            SourceKlassenarbeitId = dto.SourceKlassenarbeitId,
            SourceBoundBySupervisor = dto.SourceKlassenarbeitId is not null,
        };
        PositionPlayService.SetBuildLevel(pos, dto.CurrentBuildLevel, learningDay.Today);
        db.PlanPositions.Add(pos);
        await db.SaveChangesAsync(ct);
        await exerciseLock.CommitAsync(ct);
        await ReconcileLinkedAsync(pos, ct);

        pos.Exercise = exercise;
        return CreatedAtAction(nameof(Get), new { planId, positionId = pos.Id }, await MapAsync(pos, ct));
    }

    /// <summary>
    /// Turns the child's weak words into a daily review (B-584): builds a vocabulary exercise from exactly these store
    /// entries (author = caller, not executable for others) and adds it as a daily position. Only words the plan's child
    /// has learning state for (<c>400 invalid_reference</c>), 1 to 25 of one language pair (<c>400 validation_error</c>)
    /// and, if the plan has a subject, of that subject (<c>400 review_subject_mismatch</c>); <c>409
    /// review_already_in_plan</c> when a position of the plan already practises exactly these words.
    /// </summary>
    [HttpPost("from-words")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PositionResponse>> CreateFromWords(int planId, CreateReviewFromWordsDto dto,
        [FromServices] WeakWordReviewService reviews, CancellationToken ct = default)
    {
        var plan = await db.StudyPlans.FirstOrDefaultAsync(p => p.Id == planId, ct);
        if (plan is null) return NotFound();
        var outcome = await reviews.CreateAsync(plan, dto.VocabularyIds, User.AdultId(), ct);
        if (outcome.Error is { } error) return this.ProblemWithCode(error, outcome.Detail!);
        var pos = outcome.Position!;
        return CreatedAtAction(nameof(Get), new { planId, positionId = pos.Id }, await MapAsync(pos, ct));
    }

    /// <summary>Changes a position (partial). Only fields that are set are changed.</summary>
    [HttpPatch("{positionId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PositionResponse>> Update(int planId, int positionId, UpdatePositionDto dto, CancellationToken ct = default)
    {
        if ((ThresholdProblem(dto.GoalThreshold) ?? TimeSlotProblem(dto.TimeSlots) ?? DoseProblem(dto.NewItemsPerDay)) is { } problem)
            return this.ProblemWithCode(ApiErrors.ValidationError, problem);

        var pos = await FindAsync(planId, positionId, ct);
        if (pos is null) return NotFound();
        // FindAsync always Include()s Exercise; a position without it is a data state the schema forbids.
        // Fail loud (404, already declared on this action) instead of letting a dropped Include silently
        // skip the checks below (B-95) - `pos.Exercise is { }` used to make that skip look intentional.
        if (pos.Exercise is not { } exercise) return NotFound();
        // Judged only when the link CHANGES (as for B-552): the form sends it with every save, and a test whose subject moved
        // later must not lock the father out of the position's other settings.
        if (dto.SourceKlassenarbeitId is { } sourceTest && sourceTest != pos.SourceKlassenarbeitId
            && await SourceTestProblemAsync(planId, sourceTest, ct) is { } sourceProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, sourceProblem);
        // Same checks as in Create, and before the first assignment: a rejected PATCH must leave the position
        // untouched, not half-written. The exercise (and its type) never changes on a PATCH, so the type check
        // (ProblemText) only needs an explicit new `true`; whether the stages can still be graded is the next block's
        // question.
        if (StageProblem(exercise, dto.Stage, dto.StageSchedule) is { } stageProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, stageProblem);
        if (RequireTypedTestValidation.ProblemText(types.ByKey(exercise.Type), dto.RequireTypedTest) is { } typedProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, typedProblem);
        // Only when this PATCH changes one half of the pair (the father's form resends both with every save).
        if ((dto.TowerLevelsPerTest is not null || dto.RequireTypedTest is true)
            && TowerLevelsProblem(dto.TowerLevelsPerTest ?? pos.TowerLevelsPerTest, dto.RequireTypedTest ?? pos.RequireTypedTest) is { } towerProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, towerProblem);
        // Judged on the combination after the PATCH, but only when this PATCH changes one of its halves (B-552): an older
        // position holding an unreachable combination must stay editable in everything else (points, penalty ...). A
        // CHANGE, not a sent field: the father's form sends requireTypedTest and the stage with every save, so a check on
        // presence would lock him out of exactly those other settings.
        var touchesCheck = (dto.RequireTypedTest is { } typedSent && typedSent != pos.RequireTypedTest)
            || (dto.Stage is { } stageSent && stageSent != pos.Stage)
            || (dto.ClearStage && pos.Stage is not null)
            || dto.StageSchedule is not null;
        if (touchesCheck && types.ByKey(exercise.Type) is { } patchType)
        {
            var stageAfter = dto.ClearStage ? null : dto.Stage ?? pos.Stage;
            // An empty schedule puts it back to the default (B-547), so it counts as none here as well.
            var scheduleAfter = dto.StageSchedule is { } sent ? (sent.Count > 0 ? sent : null) : pos.StageSchedule;
            if (RequireTypedTestValidation.UnreachableProblemText(patchType, dto.RequireTypedTest ?? pos.RequireTypedTest,
                    stageAfter ?? exercise.DefaultStage ?? patchType.DefaultStage, scheduleAfter) is { } unreachableProblem)
                return this.ProblemWithCode(ApiErrors.TypedTestUnreachable, unreachableProblem);
        }

        // The set check only judges a dose being set now: a list the creator switched to any order after it was assigned
        // keeps its stored dose, which play ignores (PositionPlayService.DoseInForce) - blocking every other edit of the
        // position over it would lock the father out of a setting he did not touch (B-478).
        // Judged only when switched on now: a position keeps its setting through every other edit.
        if (dto.Remediation == true && !pos.Remediation && RemediationProblem(types.ByKey(exercise.Type), exercise) is { } remediationProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, remediationProblem);
        // Judged on the state after the patch: switching remediation off must take "until done" with it.
        if (UntilDoneProblem(dto.Cadence ?? pos.Cadence, dto.Remediation ?? pos.Remediation, dto.CompletionBonus) is { } untilDoneProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, untilDoneProblem);
        // Judged on the state after the patch: a level changed now (a CHANGE, not a sent field, as for B-552 above - the
        // creator may move a prerequisite later), and the cadence against the level the position keeps.
        // B-882: the same level sent while a raise waits for its day plays it at once (the father brings it forward).
        var raiseWaits = pos.BuildLevelEffectiveOn is { } waitsFor && waitsFor > learningDay.Today;
        var levelChanges = dto.CurrentBuildLevel is { } levelSent && (levelSent != pos.CurrentBuildLevel || raiseWaits);
        if (((levelChanges ? BuildLevelProblem(exercise, dto.CurrentBuildLevel) : null)
                ?? BuildLevelCadenceProblem(dto.CurrentBuildLevel ?? pos.CurrentBuildLevel, dto.Cadence ?? pos.Cadence))
            is { } buildProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, buildProblem);
        var playedAfter = PlayedAt(exercise, dto.CurrentBuildLevel ?? pos.CurrentBuildLevel);
        if (levelChanges && playedAfter.Id != exercise.Id && !await perms.CanExecuteAsync(User, playedAfter, ct))
            return this.ProblemWithCode(ApiErrors.ExerciseNotExecutable, PrerequisiteNotExecutable);
        // Remediation on the exercise played after the patch, when either of the two changes now.
        if ((dto.Remediation ?? pos.Remediation) && (levelChanges || (dto.Remediation == true && !pos.Remediation))
            && playedAfter.Id != exercise.Id
            && RemediationProblem(types.ByKey(playedAfter.Type), playedAfter) is { } playedRemediation)
            return this.ProblemWithCode(ApiErrors.ValidationError, playedRemediation);
        if (levelChanges && await InPlayTodayAsync(pos.Id, ct))
            return this.ProblemWithCode(ApiErrors.BuildLevelInPlay,
                "The child has a round or a test on this position open today; the level can change once it is finished.");
        if ((DoseNeedsLeitnerProblem(dto.NewItemsPerDay ?? pos.NewItemsPerDay, dto.UseLeitner ?? pos.UseLeitner)
                ?? (dto.NewItemsPerDay is { } dose && dose != pos.NewItemsPerDay ? DoseOnSetProblem(exercise, dose) : null))
            is { } doseProblem)
            return this.ProblemWithCode(ApiErrors.ValidationError, doseProblem);

        // B-659: freeing a duty keeps the days the child met it (the old cadence up to DutyUntil); a duty again clears that
        // span, or "after the span, no duty" would deny the new one. Before any setting is written: "met?" is judged by the
        // settings the period ran under. CloseDutyAsync acts only on the switch from a duty (Daily, Weekly, UntilDone): the
        // form sends cadence with every save, and saving a free position again must not move the span.
        if (dto.Cadence == GoalCadence.None)
        {
            var plan = await db.StudyPlans.AsNoTracking().FirstAsync(p => p.Id == planId, ct);
            await progress.CloseDutyAsync(pos, plan, learningDay.Today, ct);
        }
        // Only a real change of cadence clears the span (B-752): a preparation duty carries an end while it stays daily, and the
        // form sends the cadence with every save - a mere save must not turn it into a daily duty without end.
        else if (dto.Cadence is { } dutyAgain && dutyAgain != GoalCadence.None && dutyAgain != pos.Cadence)
        {
            pos.DutyUntil = null;
            pos.CadenceUntil = null;
        }

        if (dto.Order is not null) pos.Order = dto.Order.Value;
        if (dto.Stage is not null) pos.Stage = dto.Stage;
        // Value first, switch second (B-16): "back to the default" wins if a form sends both.
        if (dto.ClearStage) pos.Stage = null;
        if (dto.ItemCount is not null) pos.ItemCount = dto.ItemCount;
        if (dto.ClearItemCount) pos.ItemCount = null;
        if (dto.Scope is not null) pos.Scope = dto.Scope.Value;
        // B-613: a free position that becomes a duty counts from today; a mere save or Daily <-> Weekly keeps the date.
        // B-669: a finished "until done" remediation has no duty after its end either, so a switch to another cadence is a
        // new duty from today - otherwise the settlement would judge the dutiless days since the end by the new rule. The
        // days before the end leave the history with it (no penalty for unsettled ones), which only favours the child.
        if (dto.Cadence is { } cadence && cadence != GoalCadence.None
            && (pos.Cadence == GoalCadence.None
                || (pos is { Cadence: GoalCadence.UntilDone, CompletedOn: not null } && cadence != GoalCadence.UntilDone)))
            pos.DutySince = learningDay.Today;
        if (dto.Cadence is not null) pos.Cadence = dto.Cadence.Value;
        if (dto.OrderStrategy is not null) pos.OrderStrategy = dto.OrderStrategy.Value;
        if (dto.GoalThreshold is not null) pos.GoalThreshold = dto.GoalThreshold;
        if (dto.ClearGoalThreshold) pos.GoalThreshold = null;
        if (dto.RequireTypedTest is not null) pos.RequireTypedTest = dto.RequireTypedTest.Value;
        if (dto.TowerLevelsPerTest is not null) pos.TowerLevelsPerTest = dto.TowerLevelsPerTest.Value;
        if (dto.UseLeitner is not null) pos.UseLeitner = dto.UseLeitner.Value;
        if (dto.MaxBox is > 0) pos.MaxBox = dto.MaxBox.Value;
        if (dto.ForgivingDemotion is not null) pos.ForgivingDemotion = dto.ForgivingDemotion.Value;
        if (dto.Remediation is not null) pos.Remediation = dto.Remediation.Value;
        if (dto.AccentLenient is not null) pos.AccentLenient = dto.AccentLenient.Value;
        if (dto.CompletionBonus is not null) pos.CompletionBonus = dto.CompletionBonus.Value;
        // An empty list means "back to the method default" (B-547): no form sends these two, and storing an empty
        // schedule would be a third state next to "default" and "own" that play treats like the default anyway.
        if (dto.BoxIntervalDays is not null) pos.BoxIntervalDays = dto.BoxIntervalDays.Count > 0 ? dto.BoxIntervalDays : null;
        if (dto.StageSchedule is not null) pos.StageSchedule = dto.StageSchedule.Count > 0 ? dto.StageSchedule : null;
        if (dto.PointsGoalMet is not null) pos.PointsGoalMet = dto.PointsGoalMet.Value;
        if (dto.PenaltyCoins is not null) pos.PenaltyCoins = dto.PenaltyCoins.Value;
        if (dto.NewContentPoints is not null) pos.NewContentPoints = dto.NewContentPoints.Value;
        if (dto.ComboThreshold is not null) pos.ComboThreshold = dto.ComboThreshold.Value;
        if (dto.ComboBonusPoints is not null) pos.ComboBonusPoints = dto.ComboBonusPoints.Value;
        if (dto.SpeedThresholdSeconds is not null) pos.SpeedThresholdSeconds = dto.SpeedThresholdSeconds.Value;
        if (dto.SpeedBonusPoints is not null) pos.SpeedBonusPoints = dto.SpeedBonusPoints.Value;
        // Value first, switch second: if a form sends both, "clear" has to win (see UpdatePositionDto). An
        // explicitly sent empty list means "no windows" - reading it as "not specified" would make it a silent
        // no-op, which is the very failure the switch exists against.
        if (dto.TimeSlots is not null) pos.TimeSlots = dto.TimeSlots.Count > 0 ? dto.TimeSlots : null;
        if (dto.ClearTimeSlots) pos.TimeSlots = null;
        if (dto.NewItemsPerDay is not null) pos.NewItemsPerDay = dto.NewItemsPerDay.Value;
        // Value first, switch second (B-1694): "no link" wins if a form sends both.
        if (dto.SourceKlassenarbeitId is not null && dto.SourceKlassenarbeitId != pos.SourceKlassenarbeitId)
        {
            pos.SourceKlassenarbeitId = dto.SourceKlassenarbeitId;
            pos.SourceBoundBySupervisor = true;
        }
        if (dto.ClearSourceKlassenarbeit && pos.SourceKlassenarbeitId is not null)
        {
            pos.SourceKlassenarbeitId = null;
            pos.SourceBoundBySupervisor = false;
            // Unlinking ends nothing: the end the link set goes with it, so a running duty runs on without one. A past end
            // stays (nothing changes backwards), and a freed position keeps the span of its old duty (B-659).
            if (pos.Cadence != GoalCadence.None && pos.DutyUntil is { } end && end >= learningDay.Today)
            {
                pos.DutyUntil = null;
                pos.CadenceUntil = null;
            }
        }
        if (levelChanges)
        {
            // The father's level counts at once (B-849): it replaces a raise still waiting for the next learning day, and
            // the count towards a descent starts over (B-702).
            PositionPlayService.SetBuildLevel(pos, dto.CurrentBuildLevel, learningDay.Today);
        }
        // B-636: a remediation already finished when it becomes "until done" ends at once, or it never could.
        await progress.StampFinishedRemediationAsync(pos, learningDay.Today, ct);

        await db.SaveChangesAsync(ct);
        // Every save of a linked position: a cadence switch clears the span above, and the reconcile sets it anew.
        await ReconcileLinkedAsync(pos, ct);
        return await MapAsync(pos, ct);
    }

    /// <summary>
    /// Deletes a position (the associated <see cref="PositionItemProgress"/> disappears via cascade too).
    /// Not possible while test attempts already exist for the position – otherwise this learning history would be
    /// lost (the foreign key would otherwise only be set to <c>null</c>).
    /// </summary>
    [HttpDelete("{positionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int planId, int positionId, CancellationToken ct = default)
    {
        var pos = await FindAsync(planId, positionId, ct);
        if (pos is null) return NotFound();

        if (await db.TestAttempts.AnyAsync(t => t.PlanPositionId == positionId, ct)
            || await db.PracticeSessions.AnyAsync(s => s.PlanPositionId == positionId, ct))
            return this.ProblemWithCode(ApiErrors.PositionHasData, "This position already has practice/test data and cannot be deleted.");

        db.PlanPositions.Remove(pos);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
