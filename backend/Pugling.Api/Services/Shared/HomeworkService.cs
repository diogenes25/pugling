using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>Homework amounts from the configuration (section <c>Gamification:Homework</c>, B-760); a child may override both.</summary>
public class HomeworkOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "Gamification:Homework";

    /// <summary>Coins an accepted homework books when the child sets no own amount.</summary>
    public int Coins { get; set; } = 20;

    /// <summary>Coins a homework without a hand-in by its due day costs when the child sets no own amount.</summary>
    public int PenaltyCoins { get; set; } = 2;
}

/// <summary>
/// A child's homework (B-760): set, hand in, accept or give back, and the lazy penalty. Handed in by the due day means done
/// for the penalty - the penalty comes only without any hand-in by then, and the supervisor's acceptance brings the coins
/// (B-687 decision 2). Nothing here touches positions, so streak, daily box, missions and the bonus-training lock never see a
/// homework (decision 1).
/// </summary>
public class HomeworkService(PuglingDbContext db, TimeProvider time, LearningDay learningDay, DutyCalendar calendar,
    IOptions<HomeworkOptions> options, HomeworkPhotoStore photoStore, HomeworkStoffService stoff)
{
    /// <summary>
    /// At most this many photos per hand-in (B-761 decision 7). A hand-in is what the supervisor judges: every photo since his
    /// last review counts, so splitting the photos over several calls does not lift the bound, and a rework opens a fresh one.
    /// </summary>
    public const int MaxPhotosPerHandIn = 5;

    /// <summary>Days after the supervisor's acceptance until the photo files are deleted (B-761 decision 5).</summary>
    public const int PhotoRetentionDays = 30;

    /// <summary>Longest edge of a stored photo in pixels: handwriting stays readable, the file stays small.</summary>
    public const int PhotoLongestEdge = 2048;

    /// <summary>A photo as it comes back to the reader: the image bytes, or the error.</summary>
    public record PhotoRead(byte[]? Content, ApiError? Error = null, string? Detail = null);

    /// <summary>Upper bound of a homework's text - the length of its column.</summary>
    public const int MaxTextLength = 2000;

    /// <summary>Upper bound of a rework note: one line, the length of its column.</summary>
    public const int MaxNoteLength = 200;

    /// <summary>Result of a write: the homework as it is now, or the error with its detail.</summary>
    public record Outcome(HomeworkResponse? Value, ApiError? Error = null, string? Detail = null);

    private HomeworkOptions Options => options.Value;

    /// <summary>
    /// The homeworks the exercise creator is to make an exercise for (B-6200): not handed in (open or given back), not yet due, a
    /// confirmed unit - and no position on that unit in any of the child's active plans. "A position exists" is deliberately the
    /// whole test: a free or not yet begun position is the supervisor's own choice, not a gap to fill. Derived on every read, so the
    /// order closes by itself the moment a position exists and no state can go stale; until then the homework stays a warm-up
    /// (B-2301). Nearest due day first.
    /// </summary>
    public async Task<IReadOnlyList<HomeworkExerciseRequestResponse>> ExerciseRequestsAsync(int childId, CancellationToken ct)
    {
        var today = learningDay.Today;
        return await db.Homeworks.AsNoTracking()
            .Where(h => h.ChildId == childId && h.StoffSeriesUnitId != null && h.DueOn >= today
                && (h.Status == HomeworkStatus.Open || h.Status == HomeworkStatus.Rework)
                && !db.PlanPositions.Any(p => p.StudyPlan!.ChildId == childId && p.StudyPlan.Active
                    && p.Exercise!.SeriesUnitId == h.StoffSeriesUnitId))
            .OrderBy(h => h.DueOn).ThenBy(h => h.Id)
            .Select(h => new HomeworkExerciseRequestResponse(h.Id, h.StoffSeriesUnitId!.Value, h.StoffWordFrom, h.StoffWordTo,
                h.Text, h.DueOn, h.SubjectId))
            .ToListAsync(ct);
    }

    /// <summary>The child's homework, latest due day first; <paramref name="take"/> bounds the list (none = all).</summary>
    public async Task<IReadOnlyList<HomeworkResponse>> ListAsync(int childId, int? take, CancellationToken ct)
    {
        await PurgeExpiredPhotosAsync(childId, ct);
        var child = await AmountsAsync(childId, ct);
        var query = Query().Where(h => h.ChildId == childId).OrderByDescending(h => h.DueOn).ThenByDescending(h => h.Id);
        var rows = await (take is { } n ? query.Take(n) : query).ToListAsync(ct);
        var ids = rows.Select(h => h.Id).ToList();
        var charged = await ChargedAsync(ids, ct);
        var fromSchool = await FromSchoolAsync(ids, ct);
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var confirmed = await stoff.ConfirmedAsync(rows, ct);
        var suggested = await stoff.SuggestAsync(childId, rows, ct);
        return [.. rows.Select(h => Project(h, child, charged, fromSchool, dutyDays, confirmed.GetValueOrDefault(h.Id), suggested.GetValueOrDefault(h.Id)))];
    }

    /// <summary>Sets a new homework for the child. The caller has checked text and subject.</summary>
    public async Task<HomeworkResponse> CreateAsync(int childId, int? subjectId, string text, DateOnly dueOn, CancellationToken ct)
    {
        var homework = new Homework
        {
            ChildId = childId,
            SubjectId = subjectId,
            Text = text,
            DueOn = dueOn,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };
        db.Homeworks.Add(homework);
        await db.SaveChangesAsync(ct);
        return (await OneAsync(childId, homework.Id, ct))!;
    }

    /// <summary>
    /// The child hands in with its photos, already decoded and re-encoded by the caller (at least one: a hand-in counts only
    /// with a photo, B-761 decision 6). Allowed after the due day too - it then averts nothing - but not after acceptance, and
    /// not beyond <see cref="MaxPhotosPerHandIn"/> photos since the supervisor's last review. Homework taken over from school
    /// is the exception (B-761 decision 9): it takes no photo and is confirmed instead - see <see cref="ConfirmAsync"/>.
    /// </summary>
    public async Task<Outcome> SubmitAsync(int childId, int homeworkId, IReadOnlyList<RenderedVariant> photos, CancellationToken ct)
    {
        // The child's stamp serializes hand-ins (B-1321): read before the photos are counted, so a parallel hand-in that
        // commits in between makes this save fail instead of both writing up to five photos.
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is null) return NotFound();
        var homework = await db.Homeworks.Include(h => h.Submissions).ThenInclude(s => s.Photos)
            .FirstOrDefaultAsync(h => h.Id == homeworkId && h.ChildId == childId, ct);
        if (homework is null) return NotFound();
        if (homework.Status == HomeworkStatus.Accepted) return AlreadyAccepted();
        if (homework.Status == HomeworkStatus.Done) return AlreadyDone();
        if (await FromSchoolAsync(homework.Id, ct))
            return new Outcome(null, ApiErrors.ValidationError, "Homework from school takes no photo; confirm it as done instead.");
        if (photos.Count == 0) return new Outcome(null, ApiErrors.ValidationError, "A hand-in needs at least one photo.");
        var inRound = homework.Submissions.Where(s => homework.ReviewedAt is not { } reviewed || s.SubmittedAt > reviewed)
            .Sum(s => s.Photos.Count);
        if (inRound + photos.Count > MaxPhotosPerHandIn)
            return new Outcome(null, ApiErrors.HomeworkPhotoLimit,
                $"At most {MaxPhotosPerHandIn} photos per hand-in; {inRound} are already handed in since the last review.");

        var now = time.GetUtcNow().UtcDateTime;
        var submission = new HomeworkSubmission { HomeworkId = homework.Id, SubmittedAt = now };
        // Files first, rows second: a row never points at a file that was not written. Should the save fail, the files
        // written for it are removed again.
        try
        {
            foreach (var photo in photos)
                submission.Photos.Add(new HomeworkPhoto
                {
                    FileName = await photoStore.SaveAsync(childId, photo.Content, photo.Format, ct),
                    Width = photo.Width,
                    Height = photo.Height,
                    Bytes = photo.Content.Length,
                    UploadedAt = now,
                });
            db.HomeworkSubmissions.Add(submission);
            homework.Status = HomeworkStatus.Submitted;
            child.ConcurrencyStamp = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            DeleteWritten(childId, submission);
            db.ChangeTracker.Clear();
            return new Outcome(null, ApiErrors.ConcurrencyConflict, "Another hand-in arrived at the same time. Please try again.");
        }
        catch
        {
            DeleteWritten(childId, submission);
            throw;
        }
        return new Outcome(await OneAsync(childId, homeworkId, ct));
    }

    private void DeleteWritten(int childId, HomeworkSubmission submission)
    {
        foreach (var written in submission.Photos) photoStore.Delete(childId, written.FileName);
    }

    /// <summary>
    /// Homework taken over from school (WebUntis, B-1260) is done on the child's word (B-761 decision 9): no photo, no
    /// supervisor's review, and no coins either - a tap without proof must not move the wallet (decided 2026-12-03). The
    /// hand-in by the due day still averts the penalty, as any hand-in does.
    /// </summary>
    public async Task<Outcome> ConfirmAsync(int childId, int homeworkId, CancellationToken ct)
    {
        var homework = await db.Homeworks.FirstOrDefaultAsync(h => h.Id == homeworkId && h.ChildId == childId, ct);
        if (homework is null) return NotFound();
        if (homework.Status == HomeworkStatus.Accepted) return AlreadyAccepted();
        if (homework.Status == HomeworkStatus.Done) return AlreadyDone();
        if (!await FromSchoolAsync(homework.Id, ct))
            return new Outcome(null, ApiErrors.ValidationError, "Only homework from school is confirmed; hand this one in with a photo.");
        db.HomeworkSubmissions.Add(new HomeworkSubmission { HomeworkId = homework.Id, SubmittedAt = time.GetUtcNow().UtcDateTime });
        homework.Status = HomeworkStatus.Done;
        await db.SaveChangesAsync(ct);
        return new Outcome(await OneAsync(childId, homeworkId, ct));
    }

    /// <summary>Whether the homework was taken over from school: a WebUntis entry points at it.</summary>
    private Task<bool> FromSchoolAsync(int homeworkId, CancellationToken ct) =>
        db.SchoolHomeworkImports.AnyAsync(i => i.HomeworkId == homeworkId, ct);

    /// <summary>
    /// One photo of the child's homework for a reader the caller has checked (the child itself or a supervisor of it).
    /// Expired photos are deleted first, so a photo past its retention period is never handed out.
    /// </summary>
    public async Task<PhotoRead> ReadPhotoAsync(int childId, int homeworkId, int photoId, CancellationToken ct)
    {
        await PurgeExpiredPhotosAsync(childId, ct);
        var photo = await db.HomeworkPhotos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == photoId && p.Submission!.HomeworkId == homeworkId
                && p.Submission.Homework!.ChildId == childId, ct);
        if (photo is null) return new PhotoRead(null, ApiErrors.NotFound, "Photo not found.");
        if (photo.DeletedAt is not null)
            return new PhotoRead(null, ApiErrors.HomeworkPhotoDeleted,
                $"The photo was deleted {PhotoRetentionDays} days after the homework was accepted.");
        var content = await photoStore.ReadAsync(childId, photo.FileName, ct);
        return content is null
            ? new PhotoRead(null, ApiErrors.HomeworkPhotoDeleted, "The photo file is missing.")
            : new PhotoRead(content);
    }

    /// <summary>
    /// Deletes the photo files of the child's homework accepted at least <see cref="PhotoRetentionDays"/> days ago and marks
    /// the rows (B-761 decision 5). There is no timer: it runs lazily wherever the photos are read and at the child's login.
    /// The hand-in rows stay, so a deleted photo never turns a hand-in into a missed homework.
    /// </summary>
    /// <returns>The number of photos deleted in this run.</returns>
    public async Task<int> PurgeExpiredPhotosAsync(int childId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var cutoff = now.AddDays(-PhotoRetentionDays);
        var expired = await db.HomeworkPhotos
            .Where(p => p.DeletedAt == null && p.Submission!.Homework!.ChildId == childId
                && p.Submission.Homework.Status == HomeworkStatus.Accepted && p.Submission.Homework.ReviewedAt <= cutoff)
            .ToListAsync(ct);
        if (expired.Count == 0) return 0;
        // The file goes before the mark, and the mark only where the file is gone: a file held open stays unmarked and the
        // next run tries again. Should the save fail, the row still says "there" but the file is gone - the read answers
        // "deleted", and the next run sets the mark. Marking first could leave a child's photo behind for good.
        var deleted = 0;
        foreach (var photo in expired.Where(p => photoStore.Delete(childId, p.FileName)))
        {
            photo.DeletedAt = now;
            deleted++;
        }
        if (deleted > 0) await db.SaveChangesAsync(ct);
        return deleted;
    }

    /// <summary>
    /// The supervisor accepts a hand-in: the child's amount is booked once as <see cref="PointKind.HomeworkCoins"/>. A second
    /// acceptance is refused, and two at the same moment collide on the child's stamp, so the coins come once. Only a homework
    /// waiting with a hand-in is accepted: one given back for rework waits for the next hand-in - accepting it as well would let
    /// a hand-in arriving at the same moment overwrite "accepted" and open the way to a second booking.
    /// </summary>
    public async Task<Outcome> AcceptAsync(int childId, int homeworkId, CancellationToken ct)
    {
        var homework = await db.Homeworks.Include(h => h.Subject).Include(h => h.Submissions)
            .FirstOrDefaultAsync(h => h.Id == homeworkId && h.ChildId == childId, ct);
        if (homework is null) return NotFound();
        if (homework.Status == HomeworkStatus.Accepted) return AlreadyAccepted();
        if (homework.Status == HomeworkStatus.Done) return AlreadyDone();
        if (homework.Status != HomeworkStatus.Submitted) return NotSubmitted();
        var child = await db.Children.FirstAsync(c => c.Id == childId, ct);

        var now = time.GetUtcNow().UtcDateTime;
        var coins = child.HomeworkCoins ?? Options.Coins;
        homework.Status = HomeworkStatus.Accepted;
        homework.AwardedCoins = coins;
        homework.ReviewedAt = now;
        if (coins > 0)
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.HomeworkCoins,
                Amount = coins,
                Reason = $"{Label(homework)} angenommen",
                CreatedAt = now,
            });
        // Bumped although this only books coins in (B-627 decision 6): the stamp makes a second acceptance at the same
        // moment fail instead of booking twice.
        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return new Outcome(null, ApiErrors.ConcurrencyConflict, "The child's coins were changed at the same time. Please try again.");
        }
        return new Outcome(await OneAsync(childId, homeworkId, ct));
    }

    /// <summary>
    /// The supervisor gives a hand-in back with a note (B-687 decision 6): no partial coins, and the due day does not move -
    /// the hand-in already averted the penalty.
    /// </summary>
    public async Task<Outcome> ReworkAsync(int childId, int homeworkId, string note, CancellationToken ct)
    {
        var homework = await db.Homeworks.Include(h => h.Submissions)
            .FirstOrDefaultAsync(h => h.Id == homeworkId && h.ChildId == childId, ct);
        if (homework is null) return NotFound();
        if (homework.Status == HomeworkStatus.Accepted) return AlreadyAccepted();
        if (homework.Status == HomeworkStatus.Done) return AlreadyDone();
        if (homework.Submissions.Count == 0) return NotSubmitted();

        homework.Status = HomeworkStatus.Rework;
        homework.ReworkNote = note;
        homework.ReviewedAt = time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return new Outcome(await OneAsync(childId, homeworkId, ct));
    }

    /// <summary>Removes a homework with its photo files; coins or a penalty already booked stay in the ledger.</summary>
    public async Task<bool> DeleteAsync(int childId, int homeworkId, CancellationToken ct)
    {
        var files = await db.HomeworkPhotos.AsNoTracking()
            .Where(p => p.DeletedAt == null && p.Submission!.HomeworkId == homeworkId && p.Submission.Homework!.ChildId == childId)
            .Select(p => p.FileName).ToListAsync(ct);
        // The tasks that prepared it owe nothing once it is gone (B-5213): the delete nulls their link, which would make them
        // penalty-bearing planner tasks after the fact. Struck, they stay as the day's record (B-1203).
        var now = time.GetUtcNow().UtcDateTime;
        await db.DailyTasks.Where(t => t.HomeworkId == homeworkId && t.StruckAt == null && t.Homework!.ChildId == childId)
            .ExecuteUpdateAsync(u => u.SetProperty(t => t.StruckAt, now), ct);
        if (await db.Homeworks.Where(h => h.Id == homeworkId && h.ChildId == childId).ExecuteDeleteAsync(ct) == 0) return false;
        // After the commit: the rows are gone, nothing may keep the files.
        foreach (var file in files) photoStore.Delete(childId, file);
        return true;
    }

    /// <summary>
    /// Books the penalty once for every homework whose due day has passed without a hand-in by its end, as a negative
    /// <see cref="PointKind.GoalPenalty"/> - at most <see cref="PositionProgressService.MaxSettleLookbackDays"/> days back, and
    /// only for a homework set before its due day was over (the child could not have seen a later one in time). Called at the
    /// same seams as the duty's settlement (login, shop purchase), idempotent through the unique key in
    /// <see cref="HomeworkPenalty"/>. A later hand-in does not take a booked penalty back; that is the supervisor's manual gift.
    /// A homework due on a day inside one of the child's pauses costs nothing (B-1023, decided by the supervisor): an ill child
    /// is let off the school homework too. Only the pause counts - a homework due on a free Sunday is still the school's date.
    /// </summary>
    /// <returns>Sum of the coins deducted in this run.</returns>
    public async Task<int> SettleAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var floor = today.AddDays(-PositionProgressService.MaxSettleLookbackDays);
        var due = await db.Homeworks.Include(h => h.Subject).Include(h => h.Submissions)
            .Where(h => h.ChildId == childId && h.DueOn < today && h.DueOn >= floor
                && !db.HomeworkPenalties.Any(p => p.HomeworkId == h.Id))
            .ToListAsync(ct);
        // Days on the learning-day calendar (B-730), so in memory: "set in time" and "handed in in time" both end with the
        // due day in the family's zone, not in UTC.
        if (due.Count == 0) return 0;
        var dutyDays = await calendar.ForChildAsync(childId, ct);
        var missed = due.Where(h => IsMissed(h, dutyDays)).ToList();
        if (missed.Count == 0) return 0;

        var child = await db.Children.FirstAsync(c => c.Id == childId, ct);
        var amount = child.HomeworkPenaltyCoins ?? Options.PenaltyCoins;
        if (amount <= 0) return 0;

        var now = time.GetUtcNow().UtcDateTime;
        foreach (var homework in missed)
        {
            db.HomeworkPenalties.Add(new HomeworkPenalty { HomeworkId = homework.Id, Points = amount, AppliedAt = now });
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.GoalPenalty,
                Amount = -amount,
                Reason = $"{Label(homework)} bis {homework.DueOn.Day}.{homework.DueOn.Month}. nicht abgegeben",
                CreatedAt = now,
            });
        }
        // Wallet invariant: a debiting path bumps the serialization point of the shared balance.
        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A parallel settlement hit the unique key or the child's stamp - benign: the penalty is there already, or the
            // next run books it.
            db.ChangeTracker.Clear();
            return 0;
        }
        return amount * missed.Count;
    }

    /// <summary>
    /// Whether a homework whose due day has passed counts as missed - the one rule behind the penalty and every view that
    /// calls a homework missed: set before its due day was over, nothing handed in by the end of it, and the due day not in
    /// one of the child's pauses. Its status does not decide: a homework handed in on time and given back afterwards is not
    /// missed, one handed in late is. Needs the homework's <see cref="Homework.Submissions"/> loaded.
    /// </summary>
    public bool IsMissed(Homework homework, ChildDutyDays dutyDays) =>
        learningDay.DayOf(homework.CreatedAt) <= homework.DueOn
        && !homework.Submissions.Any(s => InTime(homework, s))
        && !dutyDays.InPause(homework.DueOn);

    private bool InTime(Homework homework, HomeworkSubmission submission) => learningDay.DayOf(submission.SubmittedAt) <= homework.DueOn;

    /// <summary>The homework as the ledger names it: "[Hausaufgabe Mathe] S. 12 Nr. 3".</summary>
    private static string Label(Homework homework)
    {
        var text = homework.Text.Length > 60 ? Truncate(homework.Text, 60) + "…" : homework.Text;
        return homework.Subject is { } subject ? $"[Hausaufgabe {subject.Name}] {text}" : $"[Hausaufgabe] {text}";
    }

    // Cut by code units, but never between the two halves of a surrogate pair: a lone half would land in the ledger as an
    // unreadable character.
    internal static string Truncate(string text, int max) =>
        char.IsHighSurrogate(text[max - 1]) ? text[..(max - 1)] : text[..max];

    private IQueryable<Homework> Query() =>
        db.Homeworks.AsNoTracking().Include(h => h.Subject)
            .Include(h => h.Submissions.OrderBy(s => s.SubmittedAt).ThenBy(s => s.Id))
            .ThenInclude(s => s.Photos.OrderBy(p => p.Id));

    private async Task<HomeworkResponse?> OneAsync(int childId, int homeworkId, CancellationToken ct)
    {
        var homework = await Query().FirstOrDefaultAsync(h => h.Id == homeworkId && h.ChildId == childId, ct);
        if (homework is null) return null;
        return Project(homework, await AmountsAsync(childId, ct), await ChargedAsync([homework.Id], ct),
            await FromSchoolAsync([homework.Id], ct), await calendar.ForChildAsync(childId, ct),
            (await stoff.ConfirmedAsync([homework], ct)).GetValueOrDefault(homework.Id),
            (await stoff.SuggestAsync(childId, [homework], ct)).GetValueOrDefault(homework.Id));
    }

    private async Task<(int? Coins, int? Penalty)> AmountsAsync(int childId, CancellationToken ct)
    {
        // A token can outlive its child; the list of a deleted child is then simply empty, not a 500.
        var child = await db.Children.AsNoTracking().Where(c => c.Id == childId)
            .Select(c => new { c.HomeworkCoins, c.HomeworkPenaltyCoins }).FirstOrDefaultAsync(ct);
        return (child?.HomeworkCoins, child?.HomeworkPenaltyCoins);
    }

    private async Task<Dictionary<int, int>> ChargedAsync(List<int> homeworkIds, CancellationToken ct) =>
        await db.HomeworkPenalties.AsNoTracking().Where(p => homeworkIds.Contains(p.HomeworkId))
            .ToDictionaryAsync(p => p.HomeworkId, p => p.Points, ct);

    private async Task<HashSet<int>> FromSchoolAsync(List<int> homeworkIds, CancellationToken ct) =>
        [.. await db.SchoolHomeworkImports.AsNoTracking()
            .Where(i => i.HomeworkId != null && homeworkIds.Contains(i.HomeworkId.Value))
            .Select(i => i.HomeworkId!.Value).Distinct().ToListAsync(ct)];

    private HomeworkResponse Project(Homework h, (int? Coins, int? Penalty) child, Dictionary<int, int> charged,
        HashSet<int> fromSchool, ChildDutyDays dutyDays, HomeworkStoffResponse? confirmed, HomeworkStoffResponse? suggested)
    {
        var isCharged = charged.TryGetValue(h.Id, out var booked);
        return new HomeworkResponse(h.Id, h.ChildId, h.SubjectId, h.Subject?.Name, h.Text, h.DueOn, h.CreatedAt, h.Status,
            h.ReworkNote, h.ReviewedAt,
            // Homework from school never books coins (decided 2026-12-03), so it never shows an amount to earn either.
            fromSchool.Contains(h.Id) ? 0 : h.AwardedCoins ?? child.Coins ?? Options.Coins,
            isCharged ? booked : child.Penalty ?? Options.PenaltyCoins,
            isCharged,
            [.. h.Submissions.Select(s => new HomeworkSubmissionResponse(s.Id, s.SubmittedAt, InTime(h, s),
                [.. s.Photos.Select(p => new HomeworkPhotoResponse(p.Id, p.UploadedAt, p.Width, p.Height, p.DeletedAt))]))],
            fromSchool.Contains(h.Id),
            // The pause condition of IsMissed, so the card never threatens a penalty the settlement would not book.
            !isCharged && dutyDays.InPause(h.DueOn), confirmed, suggested);
    }

    /// <summary>
    /// Confirms, changes or clears the stuff of a homework (B-3100). The unit must belong to a book of the child; a word range
    /// must lie inside the unit's word list (1 ≤ from ≤ to ≤ word count) and comes as a pair. A unit alone stands for the whole
    /// unit; <c>null</c> clears. Confirming changes nothing the child is charged or paid for.
    /// </summary>
    public async Task<Outcome> SetStoffAsync(int childId, int homeworkId, int? seriesUnitId, int? wordFrom, int? wordTo, CancellationToken ct)
    {
        var row = await db.Homeworks.FirstOrDefaultAsync(h => h.Id == homeworkId && h.ChildId == childId, ct);
        if (row is null) return NotFound();
        if (seriesUnitId is null)
        {
            if (wordFrom != null || wordTo != null) return new Outcome(null, ApiErrors.ValidationError, "Word numbers need a unit.");
            (row.StoffSeriesUnitId, row.StoffWordFrom, row.StoffWordTo) = (null, null, null);
        }
        else
        {
            if ((wordFrom == null) != (wordTo == null))
                return new Outcome(null, ApiErrors.ValidationError, "Send both word numbers or none.");
            // The same rule as the suggestion: a main-book unit of a book of this child in the homework's subject (any subject
            // when the homework has none), so a Latin unit never counts as English stuff.
            var subjectId = row.SubjectId;
            var inBook = await db.SeriesUnits.AsNoTracking().AnyAsync(u => u.Id == seriesUnitId && u.BookType == BookType.Textbook
                && db.Textbooks.Any(b => b.ChildId == childId && b.SeriesId == u.SeriesId && (subjectId == null || b.SubjectId == subjectId)), ct);
            if (!inBook) return new Outcome(null, ApiErrors.InvalidReference, "The unit is not part of a book of this child in the homework's subject.");
            if (wordFrom is { } from && wordTo is { } to)
            {
                var count = await stoff.WordCountAsync(seriesUnitId.Value, ct);
                if (from < 1 || from > to || to > count)
                    return new Outcome(null, ApiErrors.ValidationError, $"The word range must lie within 1..{count}, the unit's word list.");
            }
            (row.StoffSeriesUnitId, row.StoffWordFrom, row.StoffWordTo) = (seriesUnitId, wordFrom, wordTo);
        }
        await db.SaveChangesAsync(ct);
        return new Outcome(await OneAsync(childId, homeworkId, ct));
    }

    private static Outcome NotFound() => new(null, ApiErrors.NotFound, "Homework not found.");

    private static Outcome AlreadyAccepted() =>
        new(null, ApiErrors.HomeworkAccepted, "This homework is already accepted and its coins are booked.");

    private static Outcome AlreadyDone() =>
        new(null, ApiErrors.HomeworkDone, "This homework from school is already done.");

    private static Outcome NotSubmitted() =>
        new(null, ApiErrors.HomeworkNotSubmitted,
            "This homework has no new hand-in; accept or give it back once the child has handed in.");
}
