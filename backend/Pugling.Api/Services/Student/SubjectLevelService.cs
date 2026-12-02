using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// Evaluates and stores the grade level of a child per vocabulary subject (B-741). The measure is the share of
/// mastered words in the material of the child's active plans (<see cref="ChildLearnProgressService"/>), converted by
/// the one grading key (<see cref="GradeKey"/>).
/// <para>
/// <b>Once per learning day, lazily.</b> There is no scheduler; the evaluation runs on the first access of the day
/// (child login, the child reading its levels, and - B-742 decision 3 - the supervisor reading them). So a level can
/// sink while the child stays away, if its material grew or its words fell back; without any read nothing moves.
/// Once a daily planner exists (B-644), the call moves there.
/// </para>
/// <para>
/// A rise applies at once and without limit; a lowering through the learning state moves at most one step and at most
/// once per <see cref="LoweringIntervalDays"/> days, so one bad day does not topple the level. The best level never
/// gets worse. Nothing here books to the ledger - the level is honour, not coins (B-682 decision 9).
/// </para>
/// </summary>
public class SubjectLevelService(PuglingDbContext db, ChildLearnProgressService progress, IOptions<GradingOptions> grading)
{
    /// <summary>Days that must pass after a lowering before the next one.</summary>
    public const int LoweringIntervalDays = 7;

    // SQLITE_CONSTRAINT_UNIQUE (extended result code).
    private const int SqliteUniqueViolation = 2067;

    /// <summary>
    /// Evaluates every measured subject of the child for <paramref name="day"/>, creating missing rows. Idempotent per
    /// day: a row already evaluated on that day stays as it is.
    /// </summary>
    public async Task EvaluateAsync(int childId, DateOnly day, CancellationToken ct) =>
        await EvaluateAndMeasureAsync(childId, day, ct);

    // Evaluates and hands back the measures it used, so a read shows the levels and the words to the next level from
    // one and the same snapshot instead of computing the rollup twice.
    private async Task<Dictionary<int, (int Mastered, int Total)>> EvaluateAndMeasureAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var measures = await progress.ActiveSubjectMeasuresAsync(childId, ct);
        if (measures.Count == 0) return measures;

        var rows = await db.ChildSubjectLevels.Where(l => l.ChildId == childId).ToDictionaryAsync(l => l.SubjectId, ct);
        var changed = false;
        foreach (var (subjectId, (mastered, total)) in measures)
        {
            var measured = GradeKey.ShareToGrade(mastered, total, grading.Value.Thresholds);
            if (!rows.TryGetValue(subjectId, out var row))
            {
                db.ChildSubjectLevels.Add(new ChildSubjectLevel
                {
                    ChildId = childId,
                    SubjectId = subjectId,
                    Level = measured,
                    BestLevel = measured,
                    EvaluatedOn = day,
                });
                changed = true;
            }
            else if (row.EvaluatedOn < day)
            {
                Apply(row, measured, day);
                changed = true;
            }
        }
        if (changed)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
            {
                // Two first accesses of the same day raced to create the row and the other one won - from nearly the same
                // data (an answer committed in between may differ), which the next day's evaluation evens out anyway.
                // Detach ours so a later SaveChanges of the request does not trip over it again.
                foreach (var entry in db.ChangeTracker.Entries<ChildSubjectLevel>().ToList())
                    entry.State = EntityState.Detached;
            }
            catch (DbUpdateConcurrencyException)
            {
                // B-1401: a class test's grade set the row after we read it (EvaluatedOn is the token). Its level and anchor
                // win; the test already marked the day evaluated, so this access drops its evaluation instead of failing.
                foreach (var entry in db.ChangeTracker.Entries<ChildSubjectLevel>().ToList())
                    entry.State = EntityState.Detached;
            }
        }
        await SnapshotTestDayAsync(childId, day, measures.Keys.ToList(), ct);
        return measures;
    }

    /// <summary>
    /// B-744: writes the evaluated level of each measured subject onto the child's class tests of <paramref name="day"/>
    /// that have a subject and no snapshot yet. Runs on every access of the test day, not only the first, so a level that
    /// first comes into being later that day still fills it (AK 4); a subject without a measure leaves it empty instead
    /// of writing a stand-in value. One conditional UPDATE: of two racing requests the loser finds the column set and
    /// writes nothing, and no later day - nor a moved test date - ever replaces a snapshot. No ledger booking.
    /// </summary>
    private async Task SnapshotTestDayAsync(int childId, DateOnly day, List<int> measuredSubjectIds, CancellationToken ct)
    {
        // One filter for the probe and the write, so the two can never disagree about which test is due.
        var due = db.Klassenarbeiten
            .Where(k => k.ChildId == childId)
            .Where(k => k.ScheduledDate == day)
            .Where(k => k.PredictedLevel == null)
            .Where(k => k.SubjectId != null && measuredSubjectIds.Contains(k.SubjectId.Value))
            .Where(k => db.ChildSubjectLevels.Any(l => l.ChildId == childId && l.SubjectId == k.SubjectId));
        // A read first: an UPDATE takes SQLite's write lock even when it matches nothing, and nearly every access is on
        // a day without a due test.
        if (!await due.AnyAsync(ct)) return;
        await due
            .ExecuteUpdateAsync(s => s.SetProperty(
                k => k.PredictedLevel,
                k => db.ChildSubjectLevels.Where(l => l.ChildId == childId && l.SubjectId == k.SubjectId)
                    .Select(l => (int?)l.Level).FirstOrDefault()), ct);
    }

    /// <summary>
    /// Evaluates the day (if not done yet) and returns the child's levels, one per measured subject, sorted by subject
    /// name. A stored level whose subject has no measure any more (plan deactivated) is kept for its best value but not
    /// listed - without material there is no goal to show. <see cref="SubjectLevelResponse.WordsToNextLevel"/> is counted
    /// live from today's data against the bound of the next better grade (<see cref="GradeKey.MinPartForGrade"/>), so it
    /// drops with every mastered word while the level itself waits for the next day's evaluation.
    /// </summary>
    public async Task<List<SubjectLevelResponse>> ReadAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var measures = await EvaluateAndMeasureAsync(childId, day, ct);
        if (measures.Count == 0) return [];
        var subjectIds = measures.Keys.ToList();
        var rows = await db.ChildSubjectLevels.AsNoTracking()
            .Where(l => l.ChildId == childId && subjectIds.Contains(l.SubjectId))
            .ToListAsync(ct);
        var names = await db.Subjects.AsNoTracking().Where(s => subjectIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);

        var thresholds = grading.Value.Thresholds;
        return rows
            .Select(r =>
            {
                var (mastered, total) = measures[r.SubjectId];
                int? toNext = r.Level == GradeKey.BestGrade
                    ? null
                    : Math.Max(0, GradeKey.MinPartForGrade(r.Level - 1, total, thresholds) - mastered);
                DateOnly? countsFrom = toNext == 0 ? RiseCountsFrom(r, day) : null;
                return new SubjectLevelResponse(r.SubjectId, names.GetValueOrDefault(r.SubjectId, ""), r.Level, r.BestLevel, toNext, countsFrom);
            })
            .OrderBy(r => r.SubjectName, StringComparer.CurrentCulture).ThenBy(r => r.SubjectId)
            .ToList();
    }

    /// <summary>
    /// The first day on which <see cref="Apply"/> can lift a level whose next better grade is reached today. Without an
    /// anchor that is the next evaluation, tomorrow. With one the lift waits until the run of better evaluations is
    /// <see cref="LoweringIntervalDays"/> days old: counted from <see cref="ChildSubjectLevel.BetterSince"/>, or - if today's
    /// evaluation did not measure better yet, because the words were mastered after it - from tomorrow's, the next one.
    /// Assumes the measure stays better; a worse evaluation in between starts the run anew.
    /// </summary>
    private static DateOnly RiseCountsFrom(ChildSubjectLevel row, DateOnly day)
    {
        var tomorrow = day.AddDays(1);
        if (!row.ExamAnchored) return tomorrow;
        var runStart = row.BetterSince ?? tomorrow;
        var lift = runStart.AddDays(LoweringIntervalDays);
        return lift > tomorrow ? lift : tomorrow;
    }

    /// <summary>
    /// Moves a stored level towards the measured grade for <paramref name="day"/>: a better measure lifts it at once, a
    /// worse one lowers it by one step if the last lowering is at least <see cref="LoweringIntervalDays"/> days back.
    /// While a class test anchors the level (<see cref="ChildSubjectLevel.ExamAnchored"/>, B-745 decision 6), a better
    /// measure lifts it only once it held for <see cref="LoweringIntervalDays"/> days - the same pace as the lowering,
    /// counted from the first better evaluation; any evaluation that measures no better starts the count anew, days without
    /// an evaluation do not (the run is lazy). Then the anchor falls and the level takes the measure. Lowering ignores the
    /// anchor.
    /// </summary>
    internal static void Apply(ChildSubjectLevel row, int measured, DateOnly day)
    {
        if (measured < row.Level)
        {
            if (!row.ExamAnchored)
                row.Level = measured;
            else
            {
                row.BetterSince ??= day;
                if (day.DayNumber - row.BetterSince.Value.DayNumber >= LoweringIntervalDays)
                {
                    row.Level = measured;
                    row.ExamAnchored = false;
                    row.BetterSince = null;
                }
            }
        }
        else
        {
            // A measure that is not better breaks the run the anchor waits for.
            row.BetterSince = null;
            if (measured > row.Level
                && (row.LastLoweredOn is not { } last || day.DayNumber - last.DayNumber >= LoweringIntervalDays))
            {
                row.Level += 1;
                row.LastLoweredOn = day;
            }
        }
        row.BestLevel = Math.Min(row.BestLevel, row.Level);
        row.EvaluatedOn = day;
    }

    /// <summary>
    /// B-745: the level a class test sets from its snapshot and its grade. The grade is cut to a whole number (4.5 counts
    /// as 4, decision 7, like the grading key of B-740); a better one sets the level in full, a worse one at most one step
    /// below the snapshot (decision 1), so one test never topples the level by several steps.
    /// </summary>
    public static int LevelAfterExam(int predicted, decimal grade)
    {
        var graded = (int)decimal.Truncate(grade);
        return graded <= predicted ? graded : Math.Min(predicted + 1, GradeKey.WorstGrade);
    }

    /// <summary>
    /// B-745: sets the child's level in the test's subject to <see cref="LevelAfterExam"/> after the supervisor corrected
    /// or entered the grade. The caller invokes it only when a graded test is recorded, its grade changed, it just became
    /// written, or it moved to another subject (sending the same grade twice moves nothing; toggling the status away and
    /// back applies it again; the old subject's anchor falls through <see cref="ReleaseExamAnchorAsync"/>), and after
    /// saving the test, because "latest" is read from the database. As a pure function of snapshot and grade, a corrected
    /// grade replaces the effect of the old one instead of adding to it. A grade entered before the test day takes no
    /// effect until it changes again.
    /// <para>
    /// Without effect: a test without subject or grade, one whose day passed without a snapshot, one not marked written,
    /// and every test that is not the latest written one of its subject (by <see cref="Klassenarbeit.ScheduledDate"/>, then
    /// id) - a late correction of an old result must not override what came after it. A newer test marked written counts
    /// as latest even before its grade is entered. A cleared grade (<c>ClearGrade</c>) is never handed in, so the level
    /// does not go back (decision 8): the state before the test is not stored.
    /// </para>
    /// <para>
    /// A level below the snapshot anchors it (<see cref="Apply"/>); a level at or above the snapshot lifts the anchor. The
    /// best level never gets worse. The day counts as evaluated, so the same day's run does not move the result again. The
    /// test also starts the pace of the lowering (B-1400 decision 1): whether it lifted, lowered or kept the level, the
    /// learning state lowers it by one step no earlier than <see cref="LoweringIntervalDays"/> days after the test day -
    /// counted from <see cref="Klassenarbeit.ScheduledDate"/>, not from the day the grade was entered, so a late entry does
    /// not stretch the hold; a date moved past today counts as today. A lowering by the learning state after the test day,
    /// or an earlier test's later day, stays the start (B-1402); a correction never moves the pace back, so a late entry
    /// never shortens it. Nothing is booked to the ledger (decision 5).
    /// On the test day it may write the day's evaluation and snapshot itself, so call it inside the caller's transaction;
    /// the level change it makes is saved by the caller.
    /// </para>
    /// </summary>
    public async Task ApplyExamAsync(Klassenarbeit test, DateOnly today, CancellationToken ct)
    {
        // A grade entered on the test day before anybody opened the app would find no snapshot yet, and none would follow
        // later, because only a grade change applies it. So the day's run takes the snapshot first; it writes the column
        // past the change tracker, hence the re-read into the tracked test.
        if (test.PredictedLevel is null && test.SubjectId is not null && test.ScheduledDate == today)
        {
            await EvaluateAsync(test.ChildId, today, ct);
            var snapshot = await db.Klassenarbeiten.AsNoTracking().Where(k => k.Id == test.Id)
                .Select(k => k.PredictedLevel).FirstOrDefaultAsync(ct);
            var entry = db.Entry(test).Property(k => k.PredictedLevel);
            entry.OriginalValue = snapshot;
            entry.CurrentValue = snapshot;
        }
        if (test.SubjectId is not { } subjectId || test.PredictedLevel is not { } predicted || test.Grade is not { } grade) return;
        if (test.Status != KlassenarbeitStatus.Written) return;

        if (await LatestWrittenIdAsync(test.ChildId, subjectId, ct) != test.Id) return;

        var row = await db.ChildSubjectLevels.FirstOrDefaultAsync(l => l.ChildId == test.ChildId && l.SubjectId == subjectId, ct);
        if (row is null) return;

        var level = LevelAfterExam(predicted, grade);
        row.Level = level;
        row.BestLevel = Math.Min(row.BestLevel, level);
        row.ExamAnchored = level > predicted;
        // Capped at today: a test date moved into the future after the snapshot must not freeze the lowering until then.
        // The later day wins (B-1402): a lowering between test day and entry stays the start, so the pace never shortens.
        var testDay = test.ScheduledDate <= today ? test.ScheduledDate : today;
        if (row.LastLoweredOn is not { } last || last < testDay) row.LastLoweredOn = testDay;
        row.BetterSince = null;
        if (row.EvaluatedOn < today) row.EvaluatedOn = today;
    }

    /// <summary>
    /// Merge review, finding B: whether the stored test is the one whose grade the level of <paramref name="subjectId"/>
    /// follows - graded, snapshotted, written and the latest written test of that subject. Read before the caller saves a
    /// changed subject, because afterwards the test no longer belongs to it.
    /// </summary>
    public async Task<bool> GradeSetsLevelAsync(int testId, int subjectId, CancellationToken ct)
    {
        var stored = await db.Klassenarbeiten.AsNoTracking().Where(k => k.Id == testId)
            .Select(k => new { k.ChildId, k.SubjectId, k.Grade, k.PredictedLevel, k.Status }).FirstOrDefaultAsync(ct);
        if (stored is null || stored.SubjectId != subjectId || stored.Grade is null || stored.PredictedLevel is null
            || stored.Status != KlassenarbeitStatus.Written) return false;
        return await LatestWrittenIdAsync(stored.ChildId, subjectId, ct) == testId;
    }

    /// <summary>
    /// Merge review, finding B: a graded test moved to another subject no longer speaks for its old one, so the anchor it
    /// set there falls. The level itself stays where the test put it - like a cleared grade (decision 8), the state before
    /// the test is not stored - and so does the pace of the lowering (<see cref="ChildSubjectLevel.LastLoweredOn"/>): the
    /// test did happen, only its subject was wrong. Marks the day evaluated like <see cref="ApplyExamAsync"/>, so a daily run
    /// that read the anchored row before loses on <see cref="ChildSubjectLevel.EvaluatedOn"/> (B-1401) instead of writing
    /// its stale run start back. The caller saves.
    /// </summary>
    public async Task ReleaseExamAnchorAsync(int childId, int subjectId, DateOnly today, CancellationToken ct)
    {
        var row = await db.ChildSubjectLevels.FirstOrDefaultAsync(l => l.ChildId == childId && l.SubjectId == subjectId, ct);
        // A row whose anchor already fell keeps its day open, so today's evaluation of the old subject still runs.
        if (row is null || !row.ExamAnchored) return;
        row.ExamAnchored = false;
        row.BetterSince = null;
        if (row.EvaluatedOn < today) row.EvaluatedOn = today;
    }

    private Task<int> LatestWrittenIdAsync(int childId, int subjectId, CancellationToken ct) =>
        db.Klassenarbeiten.AsNoTracking()
            .Where(k => k.ChildId == childId && k.SubjectId == subjectId && k.Status == KlassenarbeitStatus.Written)
            .OrderByDescending(k => k.ScheduledDate).ThenByDescending(k => k.Id)
            .Select(k => k.Id)
            .FirstOrDefaultAsync(ct);
}
