namespace Pugling.Contracts.Supervisor;

/// <summary>Marks a position of a plan as coming from a teacher's class assignment (B-1762): the class and the due day.</summary>
public record PlanAssignmentMark(int PositionId, int AssignmentId, string ClassName, DateOnly DueDate);
