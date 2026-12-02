namespace Pugling.Api.Models;

/// <summary>
/// The grade level of a child in one vocabulary subject (B-741): "on the level of a grade-2 pupil". Derived only from
/// server-graded answers (the share of mastered words in the material of the child's active plans, converted by
/// <see cref="Services.Shared.GradeKey"/>) and stored, because the lowering limit and the best level need history a
/// read-time computation would lose. One row per (child, subject); a subject without vocabulary in an active plan
/// has no measure and gets no row. A level change books nothing to the ledger (no coin value).
/// </summary>
public class ChildSubjectLevel
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }

    /// <summary>The current level, 1 (best) to 6. Rises without limit, sinks at most one step per seven days.</summary>
    public int Level { get; set; }

    /// <summary>The best level ever reached; never gets worse, even when <see cref="Level"/> sinks.</summary>
    public int BestLevel { get; set; }

    /// <summary>
    /// The learning day the pace of the lowering counts from: the latest of the lowerings through the learning state and the
    /// days of the class tests that set the level, each at most the day its grade was entered (B-1400, B-1402); it never moves
    /// back. <c>null</c> = neither happened yet.
    /// </summary>
    public DateOnly? LastLoweredOn { get; set; }

    /// <summary>The learning day of the last evaluation; a second evaluation on the same day changes nothing.</summary>
    public DateOnly EvaluatedOn { get; set; }

    /// <summary>
    /// B-745: the latest class test of the subject put the level below its prediction. While set, a better measure does not
    /// lift the level at once but only after it held for <see cref="Services.Student.SubjectLevelService.LoweringIntervalDays"/>
    /// days (<see cref="BetterSince"/>); then the anchor falls. Lowering is not affected.
    /// </summary>
    public bool ExamAnchored { get; set; }

    /// <summary>
    /// B-745: the first learning day of the current run of evaluations that measured better than <see cref="Level"/> while
    /// <see cref="ExamAnchored"/>; <c>null</c> = no such run. An evaluation that is not better ends the run; a day without
    /// an evaluation does not.
    /// </summary>
    public DateOnly? BetterSince { get; set; }
}
