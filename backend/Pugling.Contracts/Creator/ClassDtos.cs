namespace Pugling.Contracts.Creator;

/// <summary>
/// A teacher's class (B-1760). <paramref name="JoinCode"/> is what the teacher hands to the parents; the class lists only how
/// many children joined, never who - the teacher sees names (aliases) only per assignment (B-1761).
/// </summary>
public record ClassResponse(int Id, string Name, string JoinCode, int MemberCount, DateTime CreatedAt);

/// <summary>Input for a class: a name of up to 80 characters.</summary>
public record CreateClassDto(string Name);
