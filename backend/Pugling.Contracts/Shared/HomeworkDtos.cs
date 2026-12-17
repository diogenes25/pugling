namespace Pugling.Contracts.Shared;

// Contract of a child's homework (B-760): the same view for the supervisor and the child - there is no solution to hide,
// and the child should see what a hand-in earns and what missing the due day costs.

/// <summary>A homework of a child with its hand-ins.</summary>
/// <param name="Id">The homework.</param>
/// <param name="ChildId">The child it belongs to.</param>
/// <param name="SubjectId">The subject, or <c>null</c> when none was given or it was deleted since.</param>
/// <param name="SubjectName">Its name, or <c>null</c>.</param>
/// <param name="Text">What is to be done.</param>
/// <param name="DueOn">The due day: a hand-in by the end of it averts the penalty.</param>
/// <param name="CreatedAt">When the supervisor set it.</param>
/// <param name="Status">Where it stands.</param>
/// <param name="ReworkNote">The supervisor's note when he last gave it back, or <c>null</c>; it stays after a new hand-in.</param>
/// <param name="ReviewedAt">When the supervisor last accepted it or gave it back, or <c>null</c>.</param>
/// <param name="RewardCoins">Coins an acceptance books - the amount booked once accepted, else the child's current amount; always 0
/// for homework from school, which books none.</param>
/// <param name="PenaltyCoins">Coins missing the due day costs - the amount booked once charged, else the child's current amount.</param>
/// <param name="PenaltyCharged">Whether the penalty was booked; a later hand-in does not take it back.</param>
/// <param name="Submissions">The hand-ins, oldest first.</param>
/// <param name="FromSchool">Taken over from school (WebUntis): the child confirms it without a photo, and that finishes it
/// as <see cref="HomeworkStatus.Done"/> - no review, no coins (B-761 decision 9).</param>
/// <param name="PenaltyWaived">The due day lies in one of the child's pauses, so missing it costs nothing (B-1023) and the
/// child is not warned of <see cref="PenaltyCoins"/>; read at the time of the request, so a pause entered later counts.
/// Never true once <see cref="PenaltyCharged"/> is.</param>
/// <param name="Stoff">The stuff the supervisor confirmed this homework to cover (B-3100), or <c>null</c>. Only this counts toward a target.</param>
/// <param name="StoffSuggestion">What the text suggests (a unit and maybe a word range), or <c>null</c> - also while a confirmation stands.
/// A suggestion never counts until the supervisor confirms it.</param>
public record HomeworkResponse(int Id, int ChildId, int? SubjectId, string? SubjectName, string Text, DateOnly DueOn,
    DateTime CreatedAt, HomeworkStatus Status, string? ReworkNote, DateTime? ReviewedAt, int RewardCoins, int PenaltyCoins,
    bool PenaltyCharged, IReadOnlyList<HomeworkSubmissionResponse> Submissions, bool FromSchool,
    bool PenaltyWaived, HomeworkStoffResponse? Stoff, HomeworkStoffResponse? StoffSuggestion);

/// <summary>The stuff of a homework: a unit of the child's book and, for a vocabulary subject, a range of its word list.</summary>
/// <param name="SeriesUnitId">The unit.</param>
/// <param name="UnitLabel">The unit as printed in the book.</param>
/// <param name="WordFrom">First word (1-based number in the unit's word list), or <c>null</c> for the unit as a whole.</param>
/// <param name="WordTo">Last word, inclusive; <c>null</c> together with <paramref name="WordFrom"/>.</param>
public record HomeworkStoffResponse(int SeriesUnitId, string UnitLabel, int? WordFrom, int? WordTo);

/// <summary>One hand-in of a homework.</summary>
/// <param name="Id">The hand-in.</param>
/// <param name="SubmittedAt">Server time of the hand-in; the supervisor compares it with the homework.</param>
/// <param name="InTime">Whether it came by the end of the due day, so that it averts the penalty.</param>
/// <param name="Photos">The photos of the hand-in in upload order (B-761); empty for a hand-in made before photos existed.</param>
public record HomeworkSubmissionResponse(int Id, DateTime SubmittedAt, bool InTime, IReadOnlyList<HomeworkPhotoResponse> Photos);

/// <summary>
/// One photo of a hand-in (B-761). The image itself is never public: it is fetched with the token from
/// <c>student/homework/{homeworkId}/photos/{id}</c> (the child) or
/// <c>supervisor/children/{childId}/homework/{homeworkId}/photos/{id}</c> (a supervisor of the child).
/// </summary>
/// <param name="Id">The photo.</param>
/// <param name="UploadedAt">Server time of the upload - the supervisor compares it with the homework.</param>
/// <param name="Width">Width of the stored image in pixels.</param>
/// <param name="Height">Height of the stored image in pixels.</param>
/// <param name="DeletedAt">When the file was deleted after the retention period (30 days after acceptance), or <c>null</c>
/// while it can be fetched. The hand-in keeps counting either way.</param>
public record HomeworkPhotoResponse(int Id, DateTime UploadedAt, int Width, int Height, DateTime? DeletedAt);

/// <summary>
/// A homework whose confirmed unit the child has nothing to play on (B-6200): the order for the exercise creator. Read-only and
/// derived, so it closes by itself once a position on the unit exists.
/// </summary>
/// <param name="HomeworkId">The homework.</param>
/// <param name="SeriesUnitId">The confirmed unit the exercise is to be made for.</param>
/// <param name="WordFrom">First confirmed word (1-based), or <c>null</c> for the whole unit.</param>
/// <param name="WordTo">Last confirmed word (inclusive), or <c>null</c>.</param>
/// <param name="Text">What the homework says.</param>
/// <param name="DueOn">Its due day.</param>
/// <param name="SubjectId">The subject, or <c>null</c>.</param>
public record HomeworkExerciseRequestResponse(int HomeworkId, int SeriesUnitId, int? WordFrom, int? WordTo, string Text,
    DateOnly DueOn, int? SubjectId);
