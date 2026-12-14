namespace Pugling.Contracts.Student;

/// <summary>
/// The preview of the child's next school day (B-1447): <c>Day</c> is tomorrow, <c>Lessons</c> the subjects of tomorrow's
/// weekday in the timetable. A suggestion only - reading it books, plans and owes nothing.
/// </summary>
public record DayPreviewResponse(DateOnly Day, IReadOnlyList<DayPreviewLessonResponse> Lessons);

/// <summary>
/// One lesson of tomorrow with its topic: the school's text first (<c>TopicSource = School</c>), else the current unit of
/// the child's book in the subject (<c>Unit</c>, then <c>UnitId</c>, <c>UnitLabel</c> and the unit's <c>UnitTopics</c> are
/// set), else none (<c>Topic</c> null). <c>Prep</c> is the warm-up suggestion (B-2300), set only while the subject has a homework
/// still open.
/// </summary>
public record DayPreviewLessonResponse(int SubjectId, string SubjectName, string? TimeOfDay, string? Topic,
    DayPreviewTopicSource TopicSource, int? UnitId, string? UnitLabel, IReadOnlyList<string> UnitTopics,
    DayPreviewPrepResponse? Prep = null);

/// <summary>
/// A warm-up for tomorrow's lesson (B-2300, part of B-1448): the first exercise of the current unit of the child's book in the
/// subject, offered because the subject's homework is still open. A suggestion only - it books nothing and owes nothing.
/// </summary>
public record DayPreviewPrepResponse(int ExerciseId, string ExerciseTitle, int HomeworkId);
