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
