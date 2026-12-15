namespace Pugling.Api.Models;

/// <summary>
/// A teacher's class (B-1760): the place a teacher later gives assignments to (B-1761). It is <b>not</b> a supervision -
/// joining a class never creates a <see cref="SupervisorLink"/>, so the teacher account still reaches no child, PIN,
/// wallet or learning state. Parents join with <see cref="JoinCode"/>.
/// </summary>
public class TeacherClass
{
    public int Id { get; set; }
    /// <summary>The teacher (an <see cref="Adult"/> whose account holds only the Creator role).</summary>
    public int TeacherId { get; set; }
    public Adult? Teacher { get; set; }
    public string Name { get; set; } = "";
    /// <summary>The code a parent enters to join; unique across all classes, replaceable by the teacher.</summary>
    public string JoinCode { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<ClassMembership> Memberships { get; set; } = new();
}

/// <summary>
/// A child's membership in a class (B-1760) and at the same time the parent's consent record: the supervisor made it, and
/// the child is shown to the teacher only under <see cref="Alias"/>, which the parent chose.
/// </summary>
public class ClassMembership
{
    public int Id { get; set; }
    public int ClassId { get; set; }
    public TeacherClass? Class { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>The name the teacher sees for this child - chosen by the supervisor when joining.</summary>
    public string Alias { get; set; } = "";
    /// <summary>The supervisor who joined the child (the one who consented).</summary>
    public int JoinedByAdultId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// A teacher's assignment to a whole class (B-1761): one unit of a textbook series with a due date. The server turns it into
/// point-free positions in each member's active plan of the unit's subject (<see cref="AssignmentPosition"/>); the teacher
/// never writes into a plan. "Done" means every materialised position has a passed final test by the due day - the due date
/// lives here, not on the position (which keeps no cadence) and not in <c>Objective.DueDate</c>.
/// </summary>
public class TeacherAssignment
{
    public int Id { get; set; }
    public int ClassId { get; set; }
    public TeacherClass? Class { get; set; }
    /// <summary>The unit whose exercises are handed out.</summary>
    public int SeriesUnitId { get; set; }
    public SeriesUnit? SeriesUnit { get; set; }
    /// <summary>The subject of the unit's series at creation: the plan a child needs to receive the assignment.</summary>
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }
    /// <summary>The last learning day on which a passed test still counts as in time.</summary>
    public DateOnly DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<AssignmentPosition> Positions { get; set; } = new();
}

/// <summary>
/// Marks a plan position as made by an assignment (B-1761). A join row instead of a column on <see cref="PlanPosition"/>: the
/// assignment is the teacher's, the position the supervisor's plan, and the plan queries need not know the teacher. The row
/// goes when the position goes (cascade), which returns the child to "pending" for that assignment.
/// </summary>
public class AssignmentPosition
{
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public TeacherAssignment? Assignment { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public int PlanPositionId { get; set; }
    public PlanPosition? PlanPosition { get; set; }
}
