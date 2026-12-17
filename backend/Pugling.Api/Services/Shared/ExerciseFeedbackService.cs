using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// A child's feedback on a card (B-628): writing it with the merge of a repeated open reason, and the three views on it -
/// the supervisor's full list, the creator's counted reasons and the child's done notices. Writes only
/// <see cref="ExerciseFeedback"/> rows: no learning state, points, duty or session is touched (B-623, decision 6).
/// </summary>
public class ExerciseFeedbackService(PuglingDbContext db, PositionPlayService play, TimeProvider time, LearningDay learningDay)
{
    /// <summary>Upper bound of one report's free text.</summary>
    public const int MaxTextLength = 500;

    /// <summary>Upper bound of the joined texts of a merged entry - the length of the column; the oldest text goes first.</summary>
    private const int MaxJoinedTextLength = 2000;

    /// <summary>
    /// Writes the report: one entry per reason (one without a reason for a text-only report). An open entry of the same
    /// child, exercise, card and reason is merged into - count up, text appended (decision 9). <paramref name="card"/> is the
    /// card reported on, already checked to belong to the position's exercise, or <c>null</c> for the whole exercise.
    /// <para>
    /// The card is anchored by its index like the learning state itself (<see cref="PositionItemProgress.ItemIndex"/>):
    /// a played exercise's list may not shrink or reorder through the item endpoints (B-328), so the index keeps meaning
    /// the same card. No unique index guards the merge - nullable card and reason would need filtered indexes, and two
    /// reports in the same instant only make two rows whose counts the creator's sum still adds up.
    /// </para>
    /// </summary>
    /// <returns>The entries written or merged into, in the order of the reasons.</returns>
    public async Task<IReadOnlyList<int>> ReportAsync(int childId, PlanPosition pos, DateOnly day, ContentItem? card,
        IReadOnlyList<FeedbackReason> reasons, string? text, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var itemIndex = card?.Index;
        // B-848: the card belongs to the exercise the position plays, the prerequisite on a build path.
        var exerciseId = PositionPlayService.PlayedExerciseId(pos, day);
        // B-767, decision 1: the answer is frozen now - a later answer to the same card must not change what is judged.
        int? resultId = itemIndex is { } index
            ? await AnsweredTestsOf(pos.Id, index, PrerequisiteLevel(pos, exerciseId, day))
                .Select(t => t.Results.Where(r => r.ItemIndex == index && r.GivenAnswer != null)
                    .OrderByDescending(r => r.Id).Select(r => (int?)r.Id).FirstOrDefault())
                .FirstOrDefaultAsync(ct)
            : null;
        // B-1029: the latest stored answer to the card's vocabulary item is frozen the same way - practice or test. Not a tower
        // move: its "answer" is a pick on the board, not something the child typed. A supervisor's make-up (B-542) writes the
        // child's history too and cannot be told apart here.
        int? practiceId = card?.ItemId is { } itemId
            ? await db.ItemReviewEvents.AsNoTracking()
                .Where(e => e.ChildId == childId && e.ItemId == itemId && e.GivenAnswer != null && e.Source != ItemReviewSource.Game)
                .OrderByDescending(e => e.At).ThenByDescending(e => e.Id)
                .Select(e => (int?)e.Id).FirstOrDefaultAsync(ct)
            : null;
        var entries = new List<ExerciseFeedback>();
        foreach (var reason in reasons.Count > 0 ? reasons.Select(r => (FeedbackReason?)r) : [null])
        {
            // Decision 3 of B-767: one entry per answer - a report about another answer of the same card opens its own
            // entry, or one judgement would have to stand for several answers. That holds for a practice answer too (B-1029).
            var entry = await db.ExerciseFeedbacks.FirstOrDefaultAsync(f => f.ChildId == childId
                && f.ExerciseId == exerciseId && f.ItemIndex == itemIndex && f.Reason == reason
                && f.TestItemResultId == resultId && f.ItemReviewEventId == practiceId && f.Status == FeedbackStatus.Open, ct);
            if (entry is null)
            {
                entry = new ExerciseFeedback
                {
                    ChildId = childId,
                    ExerciseId = exerciseId,
                    ItemIndex = itemIndex,
                    ExerciseItemId = card?.ItemId,
                    VocabularyId = card?.VocabularyId,
                    TestItemResultId = resultId,
                    ItemReviewEventId = practiceId,
                    Reason = reason,
                    Count = 0,
                    CreatedAt = now,
                };
                db.ExerciseFeedbacks.Add(entry);
            }
            entry.Count++;
            entry.PlanPositionId = pos.Id;
            entry.LastReportedAt = now;
            entry.Text = Join(entry.Text, text);
            entries.Add(entry);
        }
        await db.SaveChangesAsync(ct);
        return [.. entries.Select(e => e.Id)];
    }

    // B-849: the level whose attempts examined the exercise reported on - a prerequisite's own level, or null for the
    // position's own exercise (the target level, or no build path).
    private static int? PrerequisiteLevel(PlanPosition pos, int exerciseId, DateOnly day) =>
        exerciseId != pos.ExerciseId ? PositionPlayService.PlayedExercise(pos, day)?.BuildLevel : null;

    /// <summary>
    /// The child's own completed tests on the position that stored an answer to the card, newest first. Only attempts on
    /// the reported exercise's level: on a build path an index of another level names another card (B-849).
    /// TestItemResult has no DbSet of its own; it is reached through its attempt, by scalar subqueries - a SelectMany
    /// needs SQL APPLY, which SQLite does not have.
    /// </summary>
    private IQueryable<TestAttempt> AnsweredTestsOf(int positionId, int index, int? prerequisiteLevel) =>
        db.TestAttempts.AsNoTracking()
            .Where(PositionPlayService.AttemptsOnLevel(prerequisiteLevel))
            .Where(t => t.PlanPositionId == positionId && !t.BySupervisor && t.CompletedAt != null
                && t.Results.Any(r => r.ItemIndex == index && r.GivenAnswer != null))
            .OrderByDescending(t => t.CompletedAt).ThenByDescending(t => t.Id);

    // A position over a bare exercise: it has no build path, so the day it is resolved for reads nothing.
    private static PlanPosition BareExercise(Exercise exercise) => new() { Exercise = exercise };

    // The texts of a merged entry, newest last; over the column's length the oldest characters go.
    private static string? Join(string? before, string? added)
    {
        if (string.IsNullOrEmpty(added)) return before;
        var joined = string.IsNullOrEmpty(before) ? added : before + "\n" + added;
        return joined.Length <= MaxJoinedTextLength ? joined : joined[^MaxJoinedTextLength..];
    }

    /// <summary>
    /// The feedback of the given children for the supervisor, open first, newest report first, each with the card as it
    /// is now and the child's last stored answer to it up to the latest report (B-1027). <paramref name="viewerAdultId"/> is
    /// the reading supervisor: whether the answer is theirs decides if the UI offers to replace it (B-586).
    /// </summary>
    public async Task<IReadOnlyList<FeedbackResponse>> ListAsync(IReadOnlyCollection<int> childIds, FeedbackStatus? status,
        int? take, int? viewerAdultId, CancellationToken ct)
    {
        var query = db.ExerciseFeedbacks.AsNoTracking()
            .Include(f => f.Child).Include(f => f.Exercise).Include(f => f.PlanPosition).Include(f => f.TestItemResult)
            .Include(f => f.RepliedByAdult)
            .Where(f => childIds.Contains(f.ChildId) && (status == null || f.Status == status))
            // Open first as a comparison, not by the column: the status is stored as text, and "Done" sorts before
            // "Open" - with `take` the open reports would be the ones cut off.
            .OrderBy(f => f.Status == FeedbackStatus.Open ? 0 : 1)
            .ThenByDescending(f => f.LastReportedAt).ThenByDescending(f => f.Id);
        var rows = await (take is { } n ? query.Take(n) : query).ToListAsync(ct);

        var cards = new Dictionary<(int ExerciseId, DateOnly Day), IReadOnlyList<ContentItem>>();
        var result = new List<FeedbackResponse>(rows.Count);
        foreach (var f in rows)
        {
            ContentItem? card = null;
            if (f.ItemIndex is { } index && f.Exercise is { } exercise)
            {
                // The card as it was on the day of the report: a generated exercise shows other numbers every day.
                var reportDay = learningDay.DayOf(f.CreatedAt);
                if (!cards.TryGetValue((exercise.Id, reportDay), out var items))
                    cards[(exercise.Id, reportDay)] = items = await play.ItemsOfAsync(BareExercise(exercise), reportDay, ct: ct);
                card = items.ElementAtOrDefault(index);
            }
            result.Add(new FeedbackResponse(f.Id, f.ChildId, f.Child?.Name ?? "", f.PlanPosition?.StudyPlanId,
                f.PlanPositionId, f.ExerciseId, f.Exercise?.Title ?? "", f.ItemIndex, card?.Prompt, card?.Answer,
                f.TestItemResult is { } answered ? answered.GivenAnswer : await ChildAnswerAsync(f, ct), f.Reason,
                f.Reason is { } r ? FeedbackReasons.ReachOf(r) : null, f.Count, f.Text, f.Status, f.CreatedAt,
                f.LastReportedAt, f.DoneAt, f.TestItemResultId, f.TestItemResult?.WasCorrect, f.Outcome, f.ReplyText,
                f.RepliedAt, f.RepliedByAdult?.Name, f.ReplySeenAt,
                f.RepliedAt is not null && f.RepliedByAdultId == viewerAdultId));
        }
        return result;
    }

    /// <summary>
    /// The child's last stored answer to the card up to the latest report (B-1027): from its tests on the position and, for a
    /// vocabulary item, from its answer history. A practice answer to a non-vocabulary card is not stored anywhere, so it stays <c>null</c>.
    /// </summary>
    private async Task<string?> ChildAnswerAsync(ExerciseFeedback f, CancellationToken ct)
    {
        if (f.ItemIndex is not { } index) return null;
        // B-849: only attempts on the exercise reported on - on a build path an index of another level names another
        // card. A prerequisite is examined on its own level; the position's own exercise on the target level, or without
        // a level where the position had no build path then.
        int? prerequisiteLevel = f.PlanPosition is { } p && p.ExerciseId != f.ExerciseId ? f.Exercise?.BuildLevel : null;
        // B-1027: only answers up to the report - a later answer is not the one the child complained about.
        var reportedAt = f.LastReportedAt;
        var tested = f.PlanPositionId is { } positionId
            ? await AnsweredTestsOf(positionId, index, prerequisiteLevel)
                .Where(t => t.CompletedAt <= reportedAt)
                .Select(t => new
                {
                    GivenAnswer = t.Results.Where(r => r.ItemIndex == index && r.GivenAnswer != null)
                        .OrderByDescending(r => r.Id).Select(r => r.GivenAnswer).FirstOrDefault(),
                    At = t.CompletedAt!.Value,
                })
                .FirstOrDefaultAsync(ct)
            : null;
        // B-1029: the answer frozen with the report; reports from before it read the last one up to the report (B-1027).
        var practiced = f.ItemReviewEventId is { } practiceId
            ? await db.ItemReviewEvents.AsNoTracking().Where(e => e.Id == practiceId)
                .Select(e => new { e.GivenAnswer, e.At }).FirstOrDefaultAsync(ct)
            : f.ExerciseItemId is { } itemId
            ? await db.ItemReviewEvents.AsNoTracking()
                .Where(e => e.ChildId == f.ChildId && e.ItemId == itemId && e.GivenAnswer != null && e.At <= reportedAt)
                .OrderByDescending(e => e.At).ThenByDescending(e => e.Id)
                .Select(e => new { e.GivenAnswer, e.At })
                .FirstOrDefaultAsync(ct)
            : null;
        if (tested is null) return practiced?.GivenAnswer;
        if (practiced is null) return tested.GivenAnswer;
        return practiced.At > tested.At ? practiced.GivenAnswer : tested.GivenAnswer;
    }

    /// <summary>
    /// Marks the entry done (for every supervisor) or open again; a new done - or a new judgement on a done entry - raises
    /// a fresh notice for the child. <paramref name="outcome"/> <c>null</c> keeps the judgement of a done entry (PATCH
    /// semantics); opening the entry again drops it. So with the answer (B-586): <paramref name="reply"/> <c>null</c> keeps
    /// it, a new one raises a fresh notice even when the child already acknowledged "done", and opening drops it - a done
    /// again would otherwise hand the child an answer it has read once more. The caller has checked the change
    /// (<see cref="CheckChange"/>, the reply trimmed) and saves.
    /// </summary>
    public void SetStatus(ExerciseFeedback entry, FeedbackStatus status, FeedbackOutcome? outcome, string? reply,
        int? adultId)
    {
        var done = status == FeedbackStatus.Done;
        var judgedAnew = done && outcome is not null && outcome != entry.Outcome;
        if (entry.Status != status || judgedAnew)
        {
            entry.Status = status;
            entry.DoneAt = done ? time.GetUtcNow().UtcDateTime : null;
            entry.DoneByAdultId = done ? adultId : null;
            entry.SeenByChildAt = null;
        }
        entry.Outcome = done ? outcome ?? entry.Outcome : null;
        if (!done)
        {
            entry.ReplyText = null;
            entry.RepliedAt = null;
            entry.RepliedByAdultId = null;
            entry.ReplySeenAt = null;
        }
        else if (reply is not null)
        {
            entry.ReplyText = reply;
            entry.RepliedAt = time.GetUtcNow().UtcDateTime;
            entry.RepliedByAdultId = adultId;
            entry.SeenByChildAt = null;
        }
    }

    /// <summary>
    /// Why the change cannot be made, or <c>null</c> (B-767). A judgement belongs to a done entry; "justified" needs the
    /// test answer the report is about (decision 1); and a justified entry is final - its correction is booked (B-768)
    /// and no path books it back, so opening it again or judging it otherwise would leave the booking standing under
    /// another verdict.
    /// </summary>
    /// <remarks>
    /// The answer (B-586, decision 3): only with done, not blank, within <see cref="MaxTextLength"/>. The first answer holds
    /// for every supervisor; only its author replaces it, and only until the child has read it - reopening the entry (which drops the answer) is
    /// held to the same two limits (B-1580).
    /// </remarks>
    public static (ApiError Error, string Detail)? CheckChange(ExerciseFeedback entry, FeedbackStatus status,
        FeedbackOutcome? outcome, string? reply, int? adultId)
    {
        if (outcome is not null && status != FeedbackStatus.Done)
            return (ApiErrors.ValidationError, "An outcome is only given together with the status Done.");
        if (reply is not null)
        {
            if (status != FeedbackStatus.Done)
                return (ApiErrors.ValidationError, "An answer is only given together with the status Done.");
            if (string.IsNullOrWhiteSpace(reply))
                return (ApiErrors.ValidationError, "The answer must not be empty.");
            if (reply.Length > MaxTextLength)
                return (ApiErrors.ValidationError, $"The answer must not exceed {MaxTextLength} characters.");
            if (entry.RepliedAt is not null && entry.RepliedByAdultId != adultId)
                return (ApiErrors.FeedbackReplied, "Another supervisor has already answered this feedback.");
            if (entry.ReplySeenAt is not null)
                return (ApiErrors.FeedbackReplied, "The child has already read the answer, so it can no longer be replaced.");
        }
        // B-1580: reopening drops the answer, so it is a replacement by the back door - the same two limits apply.
        if (status != FeedbackStatus.Done && entry.RepliedAt is not null)
        {
            if (entry.RepliedByAdultId != adultId)
                return (ApiErrors.FeedbackReplied, "Another supervisor has already answered this feedback, so it cannot be reopened.");
            if (entry.ReplySeenAt is not null)
                return (ApiErrors.FeedbackReplied, "The child has already read the answer, so the feedback can no longer be reopened.");
        }
        if (entry.Outcome == FeedbackOutcome.Justified
            && (status != FeedbackStatus.Done || outcome is not (null or FeedbackOutcome.Justified)))
            return (ApiErrors.FeedbackJustified,
                "This feedback was judged justified and its correction is booked; it stays done and justified.");
        if (outcome == FeedbackOutcome.Justified && entry.TestItemResultId is null)
            return (ApiErrors.FeedbackWithoutTestAnswer,
                "This feedback refers to no test answer, so there is nothing to correct; mark it done or rejected.");
        // B-970: an answer the test graded right has nothing to recalculate - "justified" would only make the entry final and tell
        // the child a test was recalculated. The caller loads TestItemResult for this check.
        if (outcome == FeedbackOutcome.Justified && entry.TestItemResult is { WasCorrect: true })
            return (ApiErrors.FeedbackWithoutTestAnswer,
                "The test graded this answer right, so there is nothing to correct; mark it done or rejected.");
        return null;
    }

    /// <summary>
    /// The counted reasons of an exercise for its creator: no child, no text (decision 7). Text-only entries carry no
    /// reason and are left out. A "wrong translation" a supervisor rejected is left out too: the translation was right, and the
    /// creator agent turns this reason into "do not reuse" for the card it names (B-630).
    /// </summary>
    public async Task<ExerciseFeedbackSummary> SummaryAsync(int exerciseId, CancellationToken ct)
    {
        var rows = await db.ExerciseFeedbacks.AsNoTracking()
            .Where(f => f.ExerciseId == exerciseId && f.Reason != null
                && !(f.Reason == FeedbackReason.WrongTranslation && f.Outcome == FeedbackOutcome.Rejected))
            .Select(f => new { f.ItemIndex, Reason = f.Reason!.Value, f.Count })
            .ToListAsync(ct);

        static IReadOnlyList<FeedbackReasonCount> Count(IEnumerable<(FeedbackReason Reason, int Count)> source) =>
        [
            .. source.GroupBy(x => x.Reason)
                .Select(g => new FeedbackReasonCount(g.Key, FeedbackReasons.ReachOf(g.Key), g.Sum(x => x.Count)))
                .OrderByDescending(c => c.Count).ThenBy(c => c.Reason),
        ];

        return new ExerciseFeedbackSummary(exerciseId, rows.Sum(r => r.Count),
            Count(rows.Select(r => (r.Reason, r.Count))),
            [
                .. rows.GroupBy(r => r.ItemIndex).OrderBy(g => g.Key ?? -1)
                    .Select(g => new FeedbackCardCount(g.Key, Count(g.Select(r => (r.Reason, r.Count))))),
            ]);
    }

    /// <summary>
    /// The exercises the child has a test running on (B-586, decision 4): its own unsubmitted attempts of
    /// <paramref name="today"/> - exactly the ones the test screen resumes (<c>PositionTestsController.Start</c>), so a test
    /// left with "later" counts. A position on a build path counts with its target and every level, as its attempt may
    /// examine any of them. Nothing is refused on this ground (B-685): it only holds an answer back.
    /// </summary>
    public async Task<HashSet<int>> ExercisesUnderTestAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var rows = await db.TestAttempts.AsNoTracking()
            .Where(t => t.StudyPlan!.ChildId == childId && !t.BySupervisor && t.CompletedAt == null && t.Day == today
                && t.PlanPosition != null)
            .Select(t => new
            {
                t.PlanPosition!.ExerciseId,
                Levels = t.PlanPosition.Exercise!.Prerequisites!.Select(e => e.Id).ToList(),
            })
            .ToListAsync(ct);
        return [.. rows.SelectMany(r => r.Levels.Append(r.ExerciseId))];
    }

    /// <summary>
    /// Whether the entry's answer is held back from the child now (B-586, decision 4): it has one and a test of its exercise
    /// is running. The one rule behind both the notices and their acknowledgement.
    /// </summary>
    public static bool ReplyHeldBack(ExerciseFeedback entry, IReadOnlySet<int> exercisesUnderTest) =>
        entry.ReplyText is not null && exercisesUnderTest.Contains(entry.ExerciseId);

    /// <summary>
    /// The child's done, not yet acknowledged feedback (decision 8), newest first, with the card's prompt and the
    /// supervisor's answer - held back while a test of its exercise is running (B-586, decision 4): the text may hold the
    /// solution, and the solution-field rule does not see it. The rule hangs on what the child is doing, not on the caller.
    /// </summary>
    public async Task<IReadOnlyList<FeedbackNotice>> NoticesAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var underTest = await ExercisesUnderTestAsync(childId, today, ct);
        var rows = await db.ExerciseFeedbacks.AsNoTracking().Include(f => f.Exercise)
            .Where(f => f.ChildId == childId && f.Status == FeedbackStatus.Done && f.SeenByChildAt == null)
            .OrderByDescending(f => f.DoneAt).ThenByDescending(f => f.Id)
            .ToListAsync(ct);
        var cards = new Dictionary<(int ExerciseId, DateOnly Day), IReadOnlyList<ContentItem>>();
        var notices = new List<FeedbackNotice>(rows.Count);
        foreach (var f in rows)
        {
            string? cue = null;
            if (f.ItemIndex is { } index && f.Exercise is { } exercise)
            {
                // The card as it was on the day of the report: a generated exercise shows other numbers every day.
                var reportDay = learningDay.DayOf(f.CreatedAt);
                if (!cards.TryGetValue((exercise.Id, reportDay), out var items))
                    cards[(exercise.Id, reportDay)] = items = await play.ItemsOfAsync(BareExercise(exercise), reportDay, ct: ct);
                cue = items.ElementAtOrDefault(index)?.Prompt;
            }
            var heldBack = ReplyHeldBack(f, underTest);
            notices.Add(new FeedbackNotice(f.Id, f.ExerciseId, f.Exercise?.Title ?? "", f.ItemIndex, cue, f.Reason,
                f.DoneAt!.Value, f.Outcome, heldBack ? null : f.ReplyText, heldBack ? null : f.RepliedAt, heldBack));
        }
        return notices;
    }
}
