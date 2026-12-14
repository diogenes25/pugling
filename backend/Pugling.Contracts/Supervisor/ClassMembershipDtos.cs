namespace Pugling.Contracts.Supervisor;

/// <summary>
/// A child's membership in a teacher's class (B-1760). <paramref name="Alias"/> is the only name the teacher ever sees for
/// the child.
/// </summary>
public record ClassMembershipResponse(int Id, int ClassId, string ClassName, string TeacherName, string Alias, DateTime JoinedAt);

/// <summary>
/// Joins the child to the class with <paramref name="JoinCode"/> (case and spaces ignored). <paramref name="Alias"/> is the
/// name the teacher will see, at most 40 characters - the parent decides how much of the child's name leaves the family.
/// </summary>
public record JoinClassDto(string JoinCode, string Alias);
