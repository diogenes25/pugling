namespace Pugling.Contracts.Student;

/// <summary>One exercise of a school assignment in the child's own plan (B-1762).</summary>
public record SchoolAssignmentPosition(int PlanId, int PositionId, string ExerciseTitle, bool Passed);

/// <summary>
/// What a teacher's class assignment (B-1761) means for the child: where it comes from, until when, and how far it is.
/// <paramref name="Status"/> is one of <c>open</c>, <c>done</c>, <c>overdue</c> (see <c>AssignmentStatus</c>); an overdue
/// assignment costs no coins, it only reads late. The class name is the only origin shown - the teacher stays unnamed.
/// </summary>
public record SchoolAssignmentResponse(int AssignmentId, string ClassName, string SubjectName, string UnitLabel, DateOnly DueDate,
    string Status, IReadOnlyList<SchoolAssignmentPosition> Positions);
