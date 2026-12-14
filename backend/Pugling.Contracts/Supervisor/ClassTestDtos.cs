using Pugling.Contracts.Creator;

namespace Pugling.Contracts.Supervisor;

// Contract of the class tests (route api/v1/supervisor/class-tests; internally still "Klassenarbeit"):
// plan them, assign exercises (directly or through tags), enter the grade, practice and repeat targeted.

/// <summary>A tag in short form, as attached to a class test.</summary>
public record TagRef(int Id, string Name, string? Color);

/// <summary>
/// Class test in list/summary view. The preparation fields (B-752/B-757): <c>PrepWindowDays</c> is the test's own window
/// (<c>null</c> = the default <c>PrepWindowDefault</c>, 0 = no preparation duty), <c>PrepCardsPerDay</c> the server's "about N
/// cards a day" the child plays for the test - the daily duties of its bundle exercises already in the plan plus what the
/// duty adds (B-948; <c>null</c> when none arises), <c>PrepBlockedReason</c> why none arises for a planned test
/// (<see cref="ClassTestPrepBlockReasons"/>), <c>PrepNotExecutableCount</c> how many exercises of its bundle the duty leaves
/// out because no supervisor of the child may assign them (withdrawn material, B-941; 0 when no duty runs). After the start
/// it counts only those a grant still turns into a duty (B-947). <c>PredictedLevel</c> is the child's grade level in the
/// test's subject as written on the test day (B-744/B-746), for the supervisor to set beside the grade; <c>null</c> = no
/// prediction (the day has not come, nobody used the app on it, no subject or no measured level) - never a stand-in value.
/// <para>
/// Mock exams (B-1752): <c>ProbeForecastGrade</c> is the forecast grade of the latest day with a mock exam - its first
/// round, submitted and graded - and <c>ProbeDays</c> how many days have one; <c>null</c>/0 = no graded mock exam. A round
/// left open does not count. <c>GradeThresholds</c> is the test's own grading key (B-1753, five lower bounds in percent for
/// grades 1 to 5; <c>null</c> = the default <c>GradeThresholdsDefault</c>); the mock exam grades with it.
/// </para>
/// </summary>
public record KlassenarbeitResponse(int Id, int ChildId, int? SubjectId, string? SubjectName,
    string Title, string? Topic, DateOnly ScheduledDate, KlassenarbeitStatus Status,
    decimal? Grade, string? GradeComment, int DirectExerciseCount, IReadOnlyList<TagRef> Tags, DateTime CreatedAt,
    int? PrepWindowDays, int PrepWindowDefault, int? PrepCardsPerDay, string? PrepBlockedReason, int PrepNotExecutableCount,
    int? PredictedLevel, int? ProbeForecastGrade, int ProbeDays,
    IReadOnlyList<decimal>? GradeThresholds, IReadOnlyList<decimal> GradeThresholdsDefault);

/// <summary>Why no preparation duty arises for a planned class test (B-752, decision 4) - stable codes, the UI words them.</summary>
public static class ClassTestPrepBlockReasons
{
    /// <summary>The class test has no subject, so there is no plan to put the duty in.</summary>
    public const string NoSubject = "no_subject";
    /// <summary>The child has no active plan in the test's subject; the app does not create one.</summary>
    public const string NoActivePlan = "no_active_plan";
    /// <summary>The test has no exercise assigned (no bundle, no position made for it), so "about 0 cards a day" would say nothing (B-1577).</summary>
    public const string NoExercises = "no_exercises";
}

/// <summary>Class test with the directly assigned exercises.</summary>
public record KlassenarbeitDetail(KlassenarbeitResponse Klassenarbeit, IReadOnlyList<ExerciseBrief> AssignedExercises);

/// <summary>
/// One scanned page of a written class test (B-3202): the photo itself is fetched from <c>…/scans/{id}</c> with a token.
/// <c>ExpiresAt</c> is when the file is deleted (90 days after the upload); <c>DeletedAt</c> is set once it is gone - the
/// row stays, so the page count and the errors entered from it (B-3203) outlive the photo.
/// </summary>
public record KlassenarbeitScanResponse(int Id, DateTime UploadedAt, DateTime ExpiresAt, int Width, int Height, DateTime? DeletedAt);

/// <summary>
/// One mistake the supervisor entered from the corrected class test (B-3203): free text, its kind, and optionally the catalog
/// exercise (and card) it belongs to. <c>ExerciseTitle</c> is <c>null</c> without a link or after the exercise was deleted.
/// </summary>
public record KlassenarbeitFehlerResponse(int Id, string Text, KlassenarbeitFehlerArt Art, int? ExerciseId, string? ExerciseTitle,
    int? ItemIndex, DateTime CreatedAt);

/// <summary>Input for entering a mistake; <c>ItemIndex</c> (zero-based card) needs an <c>ExerciseId</c>.</summary>
public record CreateKlassenarbeitFehlerDto(string Text, KlassenarbeitFehlerArt Art, int? ExerciseId = null, int? ItemIndex = null);

/// <summary>Input for scheduling a class test (or recording one already written).</summary>
public record CreateClassTestDto(int ChildId, string Title, string? Topic, int? SubjectId, DateOnly ScheduledDate,
    KlassenarbeitStatus? Status, decimal? Grade, string? GradeComment, List<int>? ExerciseIds, List<int>? TagIds,
    int? PrepWindowDays = null);

/// <summary>Partial change – among other things, recording a grade and setting status. <c>ClearGrade</c> deletes the grade.</summary>
public record UpdateClassTestDto(string? Title, string? Topic, int? SubjectId, DateOnly? ScheduledDate,
    // ClearGrade has a default like every other clear switch (UpdateChildDto and friends): omitting it must
    // mean "do not clear". Without one the contract declares it REQUIRED, and a form that only sends a grade
    // would have to send `clearGrade: false` as well.
    KlassenarbeitStatus? Status, decimal? Grade, bool ClearGrade = false, string? GradeComment = null,
    // B-752/B-757: the preparation window; ClearPrepWindow puts it back to the default (null), 0 switches the duty off.
    int? PrepWindowDays = null, bool ClearPrepWindow = false,
    // B-1753: the test's own grading key (five strictly falling bounds for grades 1 to 5); ClearGradeThresholds puts it
    // back to the default.
    List<decimal>? GradeThresholds = null, bool ClearGradeThresholds = false);

/// <summary>Input for directly assigning exercises to a class test.</summary>
public record AssignExercisesDto(List<int> ExerciseIds);

/// <summary>Exercises relevant to a class test for targeted practice (days until the date, inclusive).</summary>
public record PracticeResponse(int KlassenarbeitId, string Title, DateOnly ScheduledDate, int DaysUntil,
    IReadOnlyList<ExerciseBrief> Exercises);

/// <summary>Exercises that should be repeated because of poorly graded class tests.</summary>
public record RepeatResponse(decimal MinBadGrade, IReadOnlyList<KlassenarbeitResponse> Sources,
    IReadOnlyList<ExerciseBrief> Exercises);
