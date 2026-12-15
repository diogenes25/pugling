namespace Pugling.Api.Models;

/// <summary>
/// A school homework of a child (B-760): set by a supervisor with a due day, handed in by the child, accepted or given back
/// by the supervisor. It is no position: it is not repeatable, has no answer key and counts toward no streak, daily box,
/// mission or bonus-training lock. It takes over the duty's penalty <i>pattern</i> (ledger entry, unique settlement key,
/// wallet bump), not its table - <see cref="PositionGoalPenalty"/> needs a position.
/// </summary>
public class Homework
{
    public int Id { get; set; }

    /// <summary>The child; the homework disappears with it.</summary>
    public int ChildId { get; set; }
    public Child? Child { get; set; }

    /// <summary>The subject, optional; a deleted subject leaves the homework without one (SetNull).</summary>
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }

    /// <summary>What is to be done.</summary>
    public string Text { get; set; } = "";

    /// <summary>The due day on the learning-day calendar: a hand-in by the end of it averts the penalty.</summary>
    public DateOnly DueOn { get; set; }

    /// <summary>When the supervisor set it. A homework set after its due day costs no penalty: the child never saw it in time.</summary>
    public DateTime CreatedAt { get; set; }

    public HomeworkStatus Status { get; set; } = HomeworkStatus.Open;

    /// <summary>The supervisor's note when he last gave it back; it stays after a new hand-in.</summary>
    public string? ReworkNote { get; set; }

    /// <summary>When the supervisor last accepted it or gave it back.</summary>
    public DateTime? ReviewedAt { get; set; }

    /// <summary>The coins booked on acceptance (snapshot of the child's amount then), or <c>null</c> while not accepted.</summary>
    public int? AwardedCoins { get; set; }

    public List<HomeworkSubmission> Submissions { get; set; } = [];

    /// <summary>
    /// The unit the supervisor confirmed this homework to belong to (B-3100); <c>null</c> = no confirmed assignment. Only a
    /// confirmation is stored - a suggestion is read from the text and never counts toward a target.
    /// </summary>
    public int? StoffSeriesUnitId { get; set; }
    public SeriesUnit? StoffSeriesUnit { get; set; }

    /// <summary>First confirmed word, a 1-based number in the unit's word list; set together with <see cref="StoffWordTo"/>.</summary>
    public int? StoffWordFrom { get; set; }

    /// <summary>Last confirmed word (inclusive); <c>null</c> = the unit as a whole is the stuff, no word range.</summary>
    public int? StoffWordTo { get; set; }
}

/// <summary>
/// One hand-in of a homework (B-760) with its photos (B-761). Server time is what counts - the supervisor's look at the
/// hand-in is the anti-cheat, not forensics (B-687 decision 4). A hand-in made since B-761 carries at least one photo, except
/// the confirmation of homework from school (decision 9); older ones carry none and keep counting as they were made.
/// </summary>
public class HomeworkSubmission
{
    public int Id { get; set; }

    public int HomeworkId { get; set; }
    public Homework? Homework { get; set; }

    public DateTime SubmittedAt { get; set; }

    public List<HomeworkPhoto> Photos { get; set; } = [];
}

/// <summary>
/// One photo of a hand-in (B-761). The file lives in the photo folder next to the database
/// (<see cref="Services.Shared.HomeworkPhotoStore"/>), never in the public media. The row outlives the file: after the
/// retention period the file is deleted and <see cref="DeletedAt"/> says so, while the hand-in keeps counting.
/// </summary>
public class HomeworkPhoto
{
    public int Id { get; set; }

    public int SubmissionId { get; set; }
    public HomeworkSubmission? Submission { get; set; }

    /// <summary>The file name in the child's folder: a fresh GUID, never taken from the upload.</summary>
    public string FileName { get; set; } = "";

    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>Size of the stored (re-encoded) file.</summary>
    public int Bytes { get; set; }

    /// <summary>Server time of the upload - what the supervisor compares with the homework (decision 2).</summary>
    public DateTime UploadedAt { get; set; }

    /// <summary>When the file was deleted after the retention period, or <c>null</c> while it is there.</summary>
    public DateTime? DeletedAt { get; set; }
}

/// <summary>
/// The booked penalty of a homework handed in nothing by its due day (B-760). The unique index on
/// <see cref="HomeworkId"/> is the idempotency guarantee: two parallel logins cannot charge the same homework twice.
/// </summary>
public class HomeworkPenalty
{
    public int Id { get; set; }

    public int HomeworkId { get; set; }
    public Homework? Homework { get; set; }

    /// <summary>Coins deducted (a positive value; the ledger entry is negative).</summary>
    public int Points { get; set; }

    public DateTime AppliedAt { get; set; }
}

/// <summary>
/// The warm-up the day preview named for a day (B-2301): remembered when the child opens tomorrow's preview, so the queue of that
/// day can offer it. Not a duty and no penalty - the queue reads it only while the homework is still open. The unique key makes
/// opening the preview twice idempotent.
/// </summary>
public class PrepReminder
{
    public int Id { get; set; }

    public int ChildId { get; set; }
    public Child? Child { get; set; }

    /// <summary>The learning day the warm-up is meant for (the day after the preview was opened).</summary>
    public DateOnly Day { get; set; }

    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }

    public int HomeworkId { get; set; }
    public Homework? Homework { get; set; }
}
