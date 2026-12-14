namespace Pugling.Api.Models;

// Tagging + class tests:
//   Tag (per child) --< ExerciseTag >-- Exercise (shared catalog)
//   Klassenarbeit (per child) --< KlassenarbeitExercise >-- Exercise
//   Klassenarbeit --< KlassenarbeitTag >-- Tag  (exercises carrying a tag count as relevant)
//
// The learn catalog (TextbookSeries -> SeriesUnit -> Exercise) stays child-neutral; assigning "which exercise is
// relevant for this child / this class test" happens exclusively through these join tables. Supervisor AND
// child may set tags, class tests are maintained by the supervisor only.

// TaggedBy lives in the contract project (Pugling.Contracts).

/// <summary>
/// A freely named keyword in the context of one child (e.g. "Unit 5", "irregular verbs").
/// Supervisor and child use it to mark catalog exercises, for instance as relevant for a certain class test.
/// </summary>
public class Tag
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Optional display color (hex, e.g. "#3b82f6") for the UI.</summary>
    public string? Color { get; set; }
    /// <summary>Who created the keyword.</summary>
    public TaggedBy CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ExerciseTag> ExerciseTags { get; set; } = new();
    public List<VocabularyTag> VocabularyTags { get; set; } = new();
}

/// <summary>Links a catalog exercise to a <see cref="Tag"/> and records who set it.</summary>
public class ExerciseTag
{
    public int Id { get; set; }
    public int TagId { get; set; }
    public Tag? Tag { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Links a store <see cref="Vocabulary"/> entry to a child-scoped <see cref="Tag"/> and records who set it.
/// This is how supervisor/child mark single vocabulary entries as relevant (e.g. for a class test).
/// <para>Not to be confused with the global <see cref="VocabTag"/>/<see cref="VocabTagLink"/>: that one is
/// child-neutral (chapter/grade/topic), this link carries the child context through the <see cref="Tag"/>.</para>
/// </summary>
public class VocabularyTag
{
    public int Id { get; set; }
    public int TagId { get; set; }
    public Tag? Tag { get; set; }
    public int VocabularyId { get; set; }
    public Vocabulary? Vocabulary { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// KlassenarbeitStatus lives in the contract project (Pugling.Contracts).

/// <summary>
/// A planned or already written class test of a child. The supervisor plans it, assigns relevant exercises
/// (directly or through tags) and enters the grade after it has been written.
/// </summary>
public class Klassenarbeit
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Optional link to the catalog subject.</summary>
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public string Title { get; set; } = "";
    /// <summary>Free-text topic/subject matter of the test (e.g. "Simple Past, Unit 3–4").</summary>
    public string? Topic { get; set; }
    /// <summary>Date: planned or actual day it is written.</summary>
    public DateOnly ScheduledDate { get; set; }
    public KlassenarbeitStatus Status { get; set; } = KlassenarbeitStatus.Planned;
    /// <summary>German school grade 1.0 (very good) … 6.0 (insufficient). Null while not yet entered.</summary>
    public decimal? Grade { get; set; }
    /// <summary>Optional note on the grade (e.g. "vocabulary was solid, grammar weak").</summary>
    public string? GradeComment { get; set; }
    /// <summary>
    /// Days before the test in which its preparation duty runs (B-752); <c>null</c> = the configured default, 0 = no
    /// preparation duty for this test.
    /// </summary>
    public int? PrepWindowDays { get; set; }
    /// <summary>
    /// The learning day the preparation duty was started (B-752): its bundle was frozen then, and the reconcile never
    /// starts it a second time. <c>null</c> = not started.
    /// </summary>
    public DateOnly? PrepStartedOn { get; set; }
    /// <summary>
    /// The bundle exercises the start left out for lack of an execute permission (B-947), as a JSON list. A grant given
    /// later makes exactly these a duty on the next reconcile; anything that joins the bundle after the start stays out,
    /// because the bundle is frozen (B-752 decision 3). <c>null</c> = not started, or started before this column existed.
    /// </summary>
    public List<int>? PrepLeftOutExerciseIds { get; set; }
    /// <summary>
    /// The child's grade level in the test's subject, written once on the test day (B-744) so a grade entered days later
    /// is compared with what the level predicted on that day, not with where it drifted since. <c>null</c> = no snapshot:
    /// the day has not come, nobody accessed the app on it, the test has no subject or the subject had no measured level.
    /// </summary>
    public int? PredictedLevel { get; set; }
    /// <summary>
    /// The grading key of this test as five lower bounds in percent for grades 1 to 5 (B-1753), as the teacher prints it
    /// under the test; <c>null</c> = the configured default (<c>Grading:Thresholds</c>). Only the mock exam reads it - the
    /// subject level stays on the default (B-682 decision 2) - and it is read when grading, so it also applies to rounds
    /// written before it was set.
    /// </summary>
    public List<decimal>? GradeThresholds { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<KlassenarbeitExercise> Exercises { get; set; } = new();
    public List<KlassenarbeitTag> Tags { get; set; } = new();
}

/// <summary>Direct assignment of an exercise to a class test.</summary>
public class KlassenarbeitExercise
{
    public int Id { get; set; }
    public int KlassenarbeitId { get; set; }
    public Klassenarbeit? Klassenarbeit { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Links a class test to a <see cref="Tag"/>: every exercise marked with that tag counts (in addition to
/// the directly assigned ones) as relevant for the test.
/// </summary>
public class KlassenarbeitTag
{
    public int Id { get; set; }
    public int KlassenarbeitId { get; set; }
    public Klassenarbeit? Klassenarbeit { get; set; }
    public int TagId { get; set; }
    public Tag? Tag { get; set; }
}

/// <summary>
/// One round of a mock exam over the bundle of a class test (B-1750): a frozen random draw of its checkable cards, asked
/// one after the other. It belongs to the class test, not to a plan or a position, so it carries no duty, no penalty and
/// no coins. The forecast of a day is the round started first on that day; later rounds are practice for the child.
/// </summary>
public class ProbeRun
{
    public int Id { get; set; }
    public int KlassenarbeitId { get; set; }
    public Klassenarbeit? Klassenarbeit { get; set; }
    /// <summary>Learning day the round was started on - the day whose forecast it may be.</summary>
    public DateOnly Day { get; set; }
    public DateTime StartedAt { get; set; }
    /// <summary>
    /// Place of the next unanswered card; equals the card count once all are answered. A concurrency token, so two
    /// answers sent at once for the same card cannot both move it.
    /// </summary>
    public int Cursor { get; set; }
    /// <summary>Set on submit; <c>null</c> while the round runs. A concurrency token: a round is graded once.</summary>
    public DateTime? CompletedAt { get; set; }
    /// <summary>Cards graded on submit - a card whose exercise changed or vanished since the start is not counted.</summary>
    public int GradedCount { get; set; }
    public int CorrectCount { get; set; }
    public List<ProbeCard> Cards { get; set; } = [];
}

/// <summary>One card of a mock exam round: an item of a bundle exercise, asked at that exercise's checked stage.</summary>
public class ProbeCard
{
    public int Id { get; set; }
    public int RunId { get; set; }
    public ProbeRun? Run { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public int ItemIndex { get; set; }
    /// <summary>Place of the card in the round.</summary>
    public int Order { get; set; }
    /// <summary>The checked stage the card is asked at, frozen at start.</summary>
    public int Stage { get; set; }
    /// <summary>Fingerprint of the exercise content at start: a card whose exercise changed since is not graded.</summary>
    public string? ContentHash { get; set; }
    public string? GivenAnswer { get; set; }
    /// <summary>Whether the card got an answer; an empty answer is still one.</summary>
    public bool Answered { get; set; }
    /// <summary>Set on submit; <c>null</c> while open, or when the card was not graded.</summary>
    public bool? WasCorrect { get; set; }
}

/// <summary>
/// One scanned page of a written class test (B-3202): the supervisor photographs the corrected test. The file lives in the
/// photo folder next to the database (<see cref="Services.Shared.HomeworkPhotoStore"/>, the child's sub-folder), never in
/// the public media. The row outlives the file: 90 days after the upload the file is deleted and <see cref="DeletedAt"/>
/// says so.
/// </summary>
public class KlassenarbeitScan
{
    public int Id { get; set; }

    /// <summary>The class test; the scan disappears with it.</summary>
    public int KlassenarbeitId { get; set; }
    public Klassenarbeit? Klassenarbeit { get; set; }

    /// <summary>The file name in the child's folder: a fresh GUID, never taken from the upload.</summary>
    public string FileName { get; set; } = "";

    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>Size of the stored (re-encoded) file.</summary>
    public int Bytes { get; set; }

    /// <summary>Server time of the upload; the retention period counts from here.</summary>
    public DateTime UploadedAt { get; set; }

    /// <summary>When the file was deleted after the retention period, or <c>null</c> while it is there.</summary>
    public DateTime? DeletedAt { get; set; }
}

/// <summary>
/// One mistake entered from the corrected class test (B-3203, B-684 decision 4): what the school really asked and where the
/// child failed despite good practice figures. Free text first - the optional link to a catalog exercise and card only helps
/// the teacher agent and survives the exercise's deletion as plain text.
/// </summary>
public class KlassenarbeitFehler
{
    public int Id { get; set; }

    /// <summary>The class test; the mistake disappears with it.</summary>
    public int KlassenarbeitId { get; set; }
    public Klassenarbeit? Klassenarbeit { get; set; }

    public string Text { get; set; } = "";

    public KlassenarbeitFehlerArt Art { get; set; }

    /// <summary>The catalog exercise the mistake belongs to, or <c>null</c>; a deleted exercise leaves the mistake without one (SetNull).</summary>
    public int? ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }

    /// <summary>Zero-based card of that exercise; only with <see cref="ExerciseId"/>.</summary>
    public int? ItemIndex { get; set; }

    public DateTime CreatedAt { get; set; }
}
