using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The day planner (B-734): makes each child's daily plan once per learning day from 6 a.m. and freezes it. The sink every
/// trigger passes - the timer, the child's login, the child's day view and the supervisor's list all call
/// <see cref="EnsureTodayAsync"/>, so there is one way a plan comes into being. The decisions are
/// <see cref="DailyPlanRules"/>; this class only gathers their inputs and stores the result. In <c>Shadow</c> mode a plan
/// has no effect anywhere: nothing here books points or touches the child's app.
/// </summary>
public class DailyPlanner(PuglingDbContext db, LearningDay learningDay, DutyCalendar calendar, PositionProgressService progress,
    PositionPlayService play, DailyEvaluationService evaluations, TimeProvider time, ILogger<DailyPlanner> logger,
    ClassTestPrepService classTestPrep)
{
    private const int SqliteUniqueViolation = 2067;

    /// <summary>The local hour from which today's plan is made (B-644, decision 9): the plan stands before school.</summary>
    public const int ReadyHour = 6;

    /// <summary>
    /// Today's plan of the child: the stored one, or composed and stored now when the planner is on, it is 6 a.m. or later
    /// and today owes a duty (never on a Sunday or in a pause, B-734 acceptance 9). <c>null</c> when no plan is due. Idempotent
    /// and safe to race: a second caller that loses the unique index reads the winner's plan.
    /// </summary>
    public virtual Task<DailyPlan?> EnsureTodayAsync(int childId, CancellationToken ct) => ComposeTodayAsync(childId, true, ct);

    /// <summary>
    /// The supervisor switched the child's planner to enforced (B-1039, decision 1): the switch counts today. A shadow plan made
    /// earlier today is replaced by an enforced one, and before 6 a.m. today's plan is made at once - otherwise the day would be
    /// judged by tasks without having any, owe nothing and keep the chest shut until tomorrow. The caller saved the mode first.
    /// </summary>
    public async Task<DailyPlan?> SwitchedToEnforcedAsync(int childId, CancellationToken ct)
    {
        var today = learningDay.Today;
        var shadow = await db.DailyPlans.Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.ChildId == childId && p.Day == today && p.Mode != PlannerMode.Enforced, ct);
        if (shadow is not null)
        {
            // A shadow plan carries no penalty and no effect, so nothing else points at it: its tasks go with it.
            db.DailyTasks.RemoveRange(shadow.Tasks);
            db.DailyPlans.Remove(shadow);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
        return await ComposeTodayAsync(childId, false, ct);
    }

    // Composes and stores today's plan unless one is stored; waitForReadyHour holds it back before 6 a.m. (B-644, decision 9).
    private async Task<DailyPlan?> ComposeTodayAsync(int childId, bool waitForReadyHour, CancellationToken ct)
    {
        var today = learningDay.Today;
        var existing = await LoadAsync(childId, today, ct);
        if (existing is not null) return existing;

        var child = await db.Children.AsNoTracking().FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is not
            {
                PlannerMode: not PlannerMode.Off, DailyTasksMin: { } tasksMin, DailyTasksMax: { } tasksMax,
                DailyNewWordsMin: { } wordsMin, DailyNewWordsMax: { } wordsMax
            })
            return null;
        if (waitForReadyHour && learningDay.LocalNow.Hour < ReadyHour) return null;
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        if (!dutyDays.IsDutyDay(today)) return null;

        return await SaveOrLoadAsync(await BuildPlanAsync(childId, child.PlannerMode, today, dutyDays,
            new PlannerLimits(tasksMin, tasksMax, wordsMin, wordsMax), ct), ct);
    }

    /// <summary>
    /// The plan the planner would make for the next duty day after today, from what is known now - never stored (B-6200). It is a
    /// draft that follows the newest homework by being recomposed on every read; the stored plan of that day is made at its first
    /// access from 6 a.m. and frozen, so "draft until the day begins, frozen after" needs no flag on the plan and no row that the
    /// penalty, the evaluation or the queue would have to learn to skip. <c>null</c> when the planner is off or no duty day
    /// falls within the next week. A task left open today shows as carried over: it is what tomorrow would ask if today ended now (before today's plan is made there is nothing to carry). Reading it may write the evaluation rows of closed days, as composing a plan does - idempotent.
    /// </summary>
    public async Task<DailyPlan?> PreviewNextDutyDayAsync(int childId, CancellationToken ct)
    {
        var child = await db.Children.AsNoTracking().FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is not
            {
                PlannerMode: not PlannerMode.Off, DailyTasksMin: { } tasksMin, DailyTasksMax: { } tasksMax,
                DailyNewWordsMin: { } wordsMin, DailyNewWordsMax: { } wordsMax
            })
            return null;
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var today = learningDay.Today;
        DateOnly? next = null;
        for (var d = today.AddDays(1); d <= today.AddDays(7) && next is null; d = d.AddDays(1))
            if (dutyDays.IsDutyDay(d)) next = d;
        if (next is not { } day) return null;
        var draft = await BuildPlanAsync(childId, child.PlannerMode, day, dutyDays, new PlannerLimits(tasksMin, tasksMax, wordsMin, wordsMax), ct);
        // The stored path loads the subject with each task; the draft reads like it, or the same day would show two names.
        var ids = draft.Tasks.Select(t => t.SubjectId).OfType<int>().Distinct().ToList();
        var names = await db.Subjects.AsNoTracking().Where(sub => ids.Contains(sub.Id)).ToDictionaryAsync(sub => sub.Id, ct);
        foreach (var task in draft.Tasks)
            if (task.SubjectId is { } sid && names.TryGetValue(sid, out var subject)) task.Subject = subject;
        return draft;
    }

    // Composes (without storing) the plan of one child and day; the one path of the stored plan and of the draft.
    private async Task<DailyPlan> BuildPlanAsync(int childId, PlannerMode mode, DateOnly day, ChildDutyDays dutyDays,
        PlannerLimits limits, CancellationToken ct)
    {
        var candidates = await CandidatesAsync(childId, day, dutyDays, ct);
        var result = DailyPlanRules.Compose(candidates, limits, await TempoAsync(childId, day, ct));
        return new DailyPlan
        {
            ChildId = childId,
            Day = day,
            Mode = mode,
            NewWordsBudget = result.NewWordsBudget,
            Warnings = [.. result.Warnings],
            BonusPositionId = result.Bonus?.Candidate.PositionId,
            BonusExerciseTitle = result.Bonus?.Candidate.ExerciseTitle,
            BonusReason = result.Bonus?.Reason,
            CreatedAt = time.GetUtcNow().UtcDateTime,
            Tasks = [.. result.Tasks.Select(t => new DailyTask
            {
                PlanPositionId = t.Candidate.PositionId, ExerciseId = t.Candidate.ExerciseId,
                ExerciseTitle = t.Candidate.ExerciseTitle, SubjectId = t.Candidate.SubjectId, Order = t.Order,
                DueReviews = t.Candidate.DueReviews, NewWords = t.NewWords, Stage = t.Stage, Reason = t.Reason,
                HomeworkId = t.Candidate.HomeworkId,
            })],
        };
    }

    /// <summary>
    /// The child's reason (<see cref="DailyPlanRules.ChildReason"/>) of each task in force for the child on <paramref name="day"/>, per
    /// position (B-1206): only an enforced plan's tasks bind the child (a shadow plan does not, B-734), and a struck task owes nothing
    /// (B-1203). Two tasks of a day on one position are not prevented by a constraint; the first by rank wins, never an exception.
    /// </summary>
    public async Task<Dictionary<int, string>> TaskReasonsAsync(int childId, DateOnly day, CancellationToken ct) =>
        (await db.DailyTasks.AsNoTracking()
            .Where(t => t.DailyPlan!.ChildId == childId && t.DailyPlan.Day == day && t.DailyPlan.Mode == PlannerMode.Enforced
                && t.StruckAt == null && t.PlanPositionId != null)
            .Select(t => new { Position = t.PlanPositionId!.Value, t.Order, t.Reason })
            .ToListAsync(ct))
        .GroupBy(t => t.Position).ToDictionary(g => g.Key, g => DailyPlanRules.ChildReason(g.MinBy(t => t.Order)!.Reason));

    /// <summary>
    /// <see cref="EnsureTodayAsync"/> for the request paths (the child's login and day view, the supervisor's list): a failure is
    /// logged and swallowed. A plan that cannot be made must never cost the child the app or hide the supervisor's stored plans;
    /// the timer or the next access tries again.
    /// </summary>
    public async Task TryEnsureTodayAsync(int childId, CancellationToken ct)
    {
        try
        {
            await EnsureTodayAsync(childId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Tagesplan für Kind {ChildId} ließ sich nicht anlegen; der nächste Zugriff versucht es erneut.", childId);
        }
    }

    /// <summary>
    /// Evaluates the child's closed days ahead of the first plan: the evaluation the planner reads its tempo from covers up to
    /// four weeks the first time, which would otherwise land on the child's next login. Called when the supervisor switches the
    /// planner on; a failure is logged and swallowed - the switch is already saved, and the first plan evaluates on its own.
    /// </summary>
    public async Task WarmUpAsync(int childId, CancellationToken ct)
    {
        try
        {
            await evaluations.EnsureClosedDaysAsync(childId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Auswertung für Kind {ChildId} ließ sich beim Einschalten des Planers nicht vorbereiten.", childId);
        }
    }

    /// <summary>
    /// Stores a composed plan, or - when another caller stored the plan of that child and day first - drops it and returns
    /// the stored one. The unique index decides the race, not a check before the insert.
    /// </summary>
    public async Task<DailyPlan> SaveOrLoadAsync(DailyPlan plan, CancellationToken ct)
    {
        db.DailyPlans.Add(plan);
        try
        {
            await db.SaveChangesAsync(ct);
            return plan;
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
        {
            // Only a lost race lands here; any other failure (a position deleted meanwhile) is no plan to read back.
            db.ChangeTracker.Clear();
            return await LoadAsync(plan.ChildId, plan.Day, ct)
                ?? throw new InvalidOperationException($"Tagesplan für Kind {plan.ChildId} am {plan.Day} ließ sich nicht speichern.");
        }
        catch
        {
            // Any other failure leaves the plan unsaved. TryEnsureTodayAsync swallows it on the child's paths, so the plan and
            // its tasks must not stay queued: the request's next SaveChanges would insert them again and fail the child's write.
            // A copy: detaching a task fixes up the plan's navigation and would change the list mid-loop.
            foreach (var task in plan.Tasks.ToList()) db.Entry(task).State = EntityState.Detached;
            db.Entry(plan).State = EntityState.Detached;
            throw;
        }
    }

    /// <summary>The stored plans of the child from <paramref name="from"/> to <paramref name="to"/>, newest first.</summary>
    public Task<List<DailyPlan>> ListAsync(int childId, DateOnly from, DateOnly to, CancellationToken ct) =>
        db.DailyPlans.AsNoTracking().Include(p => p.Tasks).ThenInclude(t => t.Subject)
            .Include(p => p.Tasks).ThenInclude(t => t.AddedByAdult)
            .Where(p => p.ChildId == childId && p.Day >= from && p.Day <= to)
            .OrderByDescending(p => p.Day)
            .ToListAsync(ct);

    /// <summary>
    /// Duty days from <paramref name="from"/> to <paramref name="to"/> on which the planner was on and still no plan exists - the
    /// server did not run that day (B-644, decision 19). Such a day costs nothing; the supervisor is told about it. Only closed
    /// days count: today's plan is made by any access, so a running server can never have missed it. A day before the planner
    /// was switched on never counts.
    /// </summary>
    public async Task<List<DateOnly>> MissingDaysAsync(int childId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var since = await db.Children.AsNoTracking().Where(c => c.Id == childId && c.PlannerMode != PlannerMode.Off)
            .Select(c => c.PlannerSince).FirstOrDefaultAsync(ct);
        if (since is not { } start) return [];
        var last = learningDay.Today.AddDays(-1);
        if (to < last) last = to;
        var first = from > start ? from : start;
        if (first > last) return [];

        var planned = (await db.DailyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.Day >= first && p.Day <= last)
            .Select(p => p.Day).ToListAsync(ct)).ToHashSet();
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var missing = new List<DateOnly>();
        for (var d = last; d >= first; d = d.AddDays(-1))
            if (dutyDays.IsDutyDay(d) && !planned.Contains(d)) missing.Add(d);
        return missing;
    }

    /// <summary>
    /// The positions the planner would weigh today, with what it reads about each, and the price of a missed task (B-1204): the one
    /// entrance a supervisor's added task takes its dose from, so there is no second way to count due reviews and new words.
    /// </summary>
    public async Task<(IReadOnlyList<PlannerCandidate> Candidates, int PenaltyCoins)> TodayCandidatesAsync(int childId,
        CancellationToken ct)
    {
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        return (await CandidatesAsync(childId, learningDay.Today, dutyDays, ct), dutyDays.TaskPenaltyCoins);
    }

    private Task<DailyPlan?> LoadAsync(int childId, DateOnly day, CancellationToken ct) =>
        db.DailyPlans.AsNoTracking().Include(p => p.Tasks).ThenInclude(t => t.Subject)
            .Include(p => p.Tasks).ThenInclude(t => t.AddedByAdult)
            .FirstOrDefaultAsync(p => p.ChildId == childId && p.Day == day, ct);

    // The positions of the child's active, running plans, each with what the rules read about it on the planned day.
    private async Task<List<PlannerCandidate>> CandidatesAsync(int childId, DateOnly day, ChildDutyDays dutyDays,
        CancellationToken ct)
    {
        var lastLearningDay = LastDutyDayBefore(day, dutyDays);
        var exams = await ExamsAsync(childId, day, ct);
        var lessonSubjects = await LessonSubjectsAsync(childId, day, ct);
        var weakness = await WeaknessAsync(childId, day, ct);
        var homeworks = await HomeworksAsync(childId, day, dutyDays, ct);
        // Tasks of the last learning day left open come back first (B-1037), in either mode: the shadow plan shows what would apply.
        // Unstamped is only the candidate: a goal met on a path that books no stamp (a round never closed) is judged below.
        var missed = lastLearningDay is { } md
            ? (await db.DailyTasks.AsNoTracking()
                .Where(t => t.DailyPlan!.ChildId == childId && t.DailyPlan.Day == md && t.DoneAt == null && t.StruckAt == null
                    && t.PlanPositionId != null)
                .Select(t => t.PlanPositionId!.Value).ToListAsync(ct)).ToHashSet()
            : [];
        var plans = await db.StudyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.Active && p.StartDate <= day && (p.EndDate == null || p.EndDate >= day))
            .OrderBy(p => p.StartDate).ThenBy(p => p.Id)
            .ToListAsync(ct);
        var candidates = new List<PlannerCandidate>();
        // Per candidate: its pool and how many of its words it introduced itself - the inputs of the exam count per exercise below.
        var pools = new Dictionary<int, (int Pool, int Introduced)>();
        var order = 0;
        var carriedHomework = new HashSet<int>();
        foreach (var plan in plans)
        {
            // Only a duty becomes a task: a free position stays free, also one whose duty ended (DutyUntil) or has not begun, and a
            // remediation that ended has left the plan's day (B-636; answer to B-1033, B-1036 criterion 9).
            foreach (var pos in (await progress.LoadPositionsAsync(plan.Id, ct)).Where(p => progress.IsObligationOn(p, day)))
            {
                order++;
                if (PositionPlayService.PlayedExercise(pos, day) is not { } played || play.TypeOf(played) is not { } type)
                    continue;
                // The first position of the child's plans that plays the homework's confirmed unit carries it (B-5213); a position
                // two homeworks name carries the nearer due day, and a homework is carried once (the first position by order).
                var pool = play.PoolSize(pos, day, (await play.ItemsOfAsync(pos, day, ct: ct)).Count);
                var introduced = await db.PositionItemProgress.AsNoTracking()
                    .Where(p => p.PlanPositionId == pos.Id && p.ExerciseId == played.Id && p.ItemIndex < pool
                        && p.IntroducedAt != null)
                    .Select(p => p.DueOn).ToListAsync(ct);
                var due = pos.UseLeitner ? introduced.Count(d => d is null || d <= day) : 0;
                // New words exist only where a type introduces its cards (vocabulary); an unplayed cloze task is no new word.
                var newAvailable = PositionPlayService.IntroductionStage(type) is null ? 0 : pool - introduced.Count;
                var answers = lastLearningDay is { } y
                    ? await db.ItemReviewEvents.AsNoTracking()
                        // Practice and tests only: the tower game counts every miss but only the first hit per word and
                        // day, so its rows would read as a failure the child did not have.
                        .Where(e => e.PlanPositionId == pos.Id && e.ExerciseId == played.Id && e.Day == y && e.BoxBefore != null
                            && e.Source != ItemReviewSource.Game)
                        .GroupBy(e => e.WasCorrect).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct)
                    : [];
                var failedTest = lastLearningDay is { } yt && await db.TestAttempts.AsNoTracking()
                    .AnyAsync(t => t.PlanPositionId == pos.Id && t.Day == yt && t.CompletedAt != null && t.Graded
                        && !t.BySupervisor && !(t.PassedAfterCorrection ?? t.Passed), ct);
                // Only a position with something to play carries it: a cold one is dropped by the rules, which would leave the homework
                // without a task although a later position of the unit could play it.
                var homework = (introduced.Count > 0 || newAvailable > 0)
                    ? homeworks.Where(h => h.UnitId == played.SeriesUnitId && !carriedHomework.Contains(h.Id))
                        .OrderBy(h => h.DueOn).ThenBy(h => h.Id).FirstOrDefault()
                    : null;
                if (homework is not null) carriedHomework.Add(homework.Id);
                var stage = PositionPlayService.StageForDay(pos, plan, day, type);
                var subjectId = plan.SubjectId ?? played.SeriesUnit?.Series?.SubjectId;
                // A test that names this exercise sets the pace; one without material only orders the position by its date (B-1034).
                var named = exams.Where(e => e.Names(played.Id, subjectId)).Select(e => (DateOnly?)e.On).Min();
                var wholeSubject = exams.Where(e => e.WholeSubject(subjectId)).Select(e => (DateOnly?)e.On).Min();
                var examDate = named ?? wholeSubject;
                candidates.Add(new PlannerCandidate(pos.Id, played.Id, played.Title, subjectId, order, due, newAvailable,
                    answers.Where(a => !a.Key).Sum(a => a.Count), answers.Where(a => a.Key).Sum(a => a.Count), failedTest,
                    stage, EasierStage(type, stage), examDate, examDate is { } ed ? LearningDaysUntil(day, ed, dutyDays) : 0,
                    subjectId is { } sid && lessonSubjects.Contains(sid), subjectId is { } wid ? weakness.GetValueOrDefault(wid) : 0, named is not null,
                    missed.Contains(pos.Id) && !await progress.IsTaskMetAsync(pos, plan, lastLearningDay!.Value, ct),
                    Introduced: introduced.Count, PrepBundle: exams.Any(e => e.InWindow && e.Names(played.Id, subjectId)),
                    HomeworkId: homework?.Id, HomeworkDueOn: homework?.DueOn));
                pools[pos.Id] = (pool, introduced.Count);
            }
        }
        return await CountExamWordsOncePerExerciseAsync(childId, candidates, pools, ct);
    }

    /// <summary>
    /// A class test needs each word of an exercise once, however many positions play it (B-1040): two positions of one exercise -
    /// Friedrich's day and week position - would otherwise each count the whole pool. A word the child met at any of its positions
    /// of the exercise, in any plan, is not new. The rest goes to one position that can still introduce words: the one with the
    /// largest pool (a word only a larger pool holds is still new), then the one that introduced the most (it carries the
    /// learning), then the plan's order; the others of the exercise add nothing to the need. A position with a larger pool and
    /// nothing left to introduce has met every word of it, so the carrier's pool covers all that is new. All positions of one
    /// exercise share its tests, so the carrier is pressed exactly when the others are.
    /// </summary>
    private async Task<List<PlannerCandidate>> CountExamWordsOncePerExerciseAsync(int childId, List<PlannerCandidate> candidates,
        Dictionary<int, (int Pool, int Introduced)> pools, CancellationToken ct)
    {
        var result = new List<PlannerCandidate>(candidates.Count);
        foreach (var group in candidates.GroupBy(c => c.ExerciseId))
        {
            var carrier = group.Where(c => c.NewAvailable > 0)
                .OrderByDescending(c => pools[c.PositionId].Pool).ThenByDescending(c => pools[c.PositionId].Introduced)
                .ThenBy(c => c.Order).ThenBy(c => c.PositionId).FirstOrDefault();
            // Nothing left to introduce (or a type without new words), or no test presses the exercise: no query, no need.
            if (carrier is not { ExamDate: not null, ExamPresses: true })
            {
                result.AddRange(group.Select(c => c with { ExamNewAvailable = 0 }));
                continue;
            }
            var pool = pools[carrier.PositionId].Pool;
            var exerciseId = group.Key;
            var known = await db.PositionItemProgress.AsNoTracking()
                .Where(p => p.ExerciseId == exerciseId && p.IntroducedAt != null && p.ItemIndex < pool
                    && p.PlanPosition!.StudyPlan!.ChildId == childId)
                .Select(p => p.ItemIndex).Distinct().CountAsync(ct);
            foreach (var c in group)
                result.Add(c with { ExamNewAvailable = c.PositionId == carrier.PositionId ? Math.Max(0, pool - known) : 0 });
        }
        // The rules read the plan's order from the candidates' own fields; the list order is kept for the reader only.
        return [.. result.OrderBy(c => c.Order).ThenBy(c => c.PositionId)];
    }

    /// <summary>
    /// An upcoming class test with the exercises its bundle covers (B-751): none = the whole subject. <c>InWindow</c>: the planned
    /// day is in its preparation window (B-752), so its bundle goes before every other task (B-1449).
    /// </summary>
    private sealed record Exam(DateOnly On, int? SubjectId, HashSet<int> Exercises, bool InWindow)
    {
        /// <summary>
        /// The bundle names the exercise <i>for this plan's subject</i> (B-1700): the other readers of a bundle compare the
        /// subjects, so the same exercise as a duty in another subject's plan is not prepared for this test. A test or a plan
        /// without a subject names by exercise alone.
        /// </summary>
        public bool Names(int exerciseId, int? planSubjectId) =>
            Exercises.Contains(exerciseId) && (SubjectId is null || planSubjectId is null || SubjectId == planSubjectId);

        public bool WholeSubject(int? subjectId) => Exercises.Count == 0 && SubjectId is not null && SubjectId == subjectId;
    }

    // The child's class tests not yet written, from the planned day on. A test on the planned day itself still counts: the day is
    // its last chance. Several per subject are all read, so a near partial test pulls its exercises before the later one.
    private async Task<List<Exam>> ExamsAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var tests = await db.Klassenarbeiten.AsNoTracking()
            .Where(k => k.ChildId == childId && k.Status == KlassenarbeitStatus.Planned && k.ScheduledDate >= day)
            .ToListAsync(ct);
        var exams = new List<Exam>(tests.Count);
        foreach (var t in tests)
            exams.Add(new Exam(t.ScheduledDate, t.SubjectId, [.. await ClassTestBundle.ExerciseIdsAsync(db, [t.Id], ct)],
                classTestPrep.InWindow(t, day)));
        return exams;
    }

    // Learning days from the planned day up to the day before the test, at least 1: the test day itself learns nothing new.
    private static int LearningDaysUntil(DateOnly day, DateOnly exam, ChildDutyDays dutyDays)
    {
        var days = 0;
        for (var d = day; d < exam; d = d.AddDays(1))
            if (dutyDays.IsDutyDay(d)) days++;
        return Math.Max(1, days);
    }

    /// <summary>An open school homework with a confirmed unit whose window covers the planned day.</summary>
    private sealed record HomeworkStuff(int Id, int UnitId, DateOnly DueOn);

    // The homeworks not handed in (open or given back) with a confirmed unit, from the last duty day before the due day up to the
    // due day itself (B-5213): the task stands the day before and the penalty falls only on the due day, so the child may work ahead.
    private async Task<List<HomeworkStuff>> HomeworksAsync(int childId, DateOnly day, ChildDutyDays dutyDays, CancellationToken ct)
    {
        var rows = await db.Homeworks.AsNoTracking()
            .Where(h => h.ChildId == childId && h.StoffSeriesUnitId != null && h.DueOn >= day && h.DueOn <= day.AddDays(14)
                && (h.Status == HomeworkStatus.Open || h.Status == HomeworkStatus.Rework))
            .Select(h => new { h.Id, Unit = h.StoffSeriesUnitId!.Value, h.DueOn }).ToListAsync(ct);
        return [.. rows.Where(h => day >= (LastDutyDayBefore(h.DueOn, dutyDays) ?? h.DueOn))
            .Select(h => new HomeworkStuff(h.Id, h.Unit, h.DueOn))];
    }

    // Subjects with a timetable lesson on the planned day or the day after (the day before a lesson is its preparation).
    private async Task<HashSet<int>> LessonSubjectsAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var weekdays = new[] { day.DayOfWeek, day.AddDays(1).DayOfWeek };
        return [.. await db.TimetableEntries.AsNoTracking()
            .Where(t => t.ChildId == childId && weekdays.Contains(t.DayOfWeek)).Select(t => t.SubjectId).Distinct().ToListAsync(ct)];
    }

    // The subject's share of wrong answers over the last 28 days before the planned day (B-733 evaluation rows); no answers = 0 (no signal).
    private async Task<Dictionary<int, double>> WeaknessAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var from = day.AddDays(-28);
        var rows = await db.DailyEvaluations.AsNoTracking()
            .Where(d => d.ChildId == childId && d.SubjectId != null && d.Day >= from && d.Day < day)
            .GroupBy(d => d.SubjectId!.Value)
            .Select(g => new { Subject = g.Key, Right = g.Sum(d => d.CorrectAnswers), Wrong = g.Sum(d => d.WrongAnswers) })
            .ToListAsync(ct);
        return rows.Where(x => x.Right + x.Wrong > 0).ToDictionary(x => x.Subject, x => x.Wrong / (double)(x.Right + x.Wrong));
    }

    // The next rung down the type's ease ladder; a stage off the ladder or at its end has no easier form.
    private static int? EasierStage(IExerciseType type, int stage)
    {
        var ladder = type.EaseLadder;
        for (var i = 0; i < ladder.Count - 1; i++)
            if (ladder[i] == stage) return ladder[i + 1];
        return null;
    }

    // "Yesterday" for rule 2 is the last day that owed a duty: what failed on Saturday comes back on Monday.
    private static DateOnly? LastDutyDayBefore(DateOnly day, ChildDutyDays dutyDays)
    {
        for (var d = day.AddDays(-1); d >= day.AddDays(-14); d = d.AddDays(-1))
            if (dutyDays.IsDutyDay(d)) return d;
        return null;
    }

    // Consolidated words per learning day over the last seven closed days, all subjects (B-733); null without a learning day.
    private async Task<double?> TempoAsync(int childId, DateOnly today, CancellationToken ct)
    {
        await evaluations.EnsureClosedDaysAsync(childId, ct);
        var from = today.AddDays(-7);
        var days = await db.DailyEvaluations.AsNoTracking()
            .Where(d => d.ChildId == childId && d.Day >= from && d.Day < today)
            .GroupBy(d => d.Day)
            .Select(g => new
            {
                Active = g.Sum(d => d.CorrectAnswers + d.WrongAnswers + d.NewWords + d.PracticedSeconds) > 0,
                Consolidated = g.Sum(d => d.ConsolidatedWords),
            })
            .ToListAsync(ct);
        var learningDays = days.Count(d => d.Active);
        return learningDays == 0 ? null : (double)days.Sum(d => d.Consolidated) / learningDays;
    }
}
