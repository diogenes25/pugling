namespace Pugling.Contracts.Creator;

/// <summary>Input for a class assignment (B-1761): one unit of a textbook series and the last day a passed test counts as in time.</summary>
public record CreateAssignmentDto(int SeriesUnitId, DateOnly DueDate);

/// <summary>
/// A class assignment (B-1761). <paramref name="Done"/>, <paramref name="Open"/>, <paramref name="Overdue"/> and
/// <paramref name="Pending"/> partition the class's members (see <see cref="AssignmentStatus"/>).
/// </summary>
public record AssignmentResponse(int Id, int ClassId, int SeriesUnitId, string UnitLabel, string SubjectName, DateOnly DueDate,
    DateTime CreatedAt, int Done, int Open, int Overdue, int Pending);

/// <summary>
/// One member's state for an assignment, under the alias the parent chose (B-1761). <paramref name="CompletedAt"/> is the moment
/// the last position's test was passed, <c>null</c> while not all are.
/// </summary>
public record AssignmentCompletionResponse(string Alias, string Status, int Positions, int Passed, DateTime? CompletedAt);

/// <summary>The stable status codes of <see cref="AssignmentCompletionResponse.Status"/>.</summary>
public static class AssignmentStatus
{
    /// <summary>No position yet: the child has no playable plan in the subject (or the father deleted the positions).</summary>
    public const string Pending = "pending";
    /// <summary>Positions exist, not all passed, the due day has not passed.</summary>
    public const string Open = "open";
    /// <summary>All positions passed on or before the due day.</summary>
    public const string Done = "done";
    /// <summary>Not all passed by the due day, or passed only after it. Costs nothing.</summary>
    public const string Overdue = "overdue";
}
