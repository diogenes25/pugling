namespace Pugling.Contracts.Supervisor;

// Contract of setting and judging a child's homework (B-760). The amounts are not part of it: they are the child's two
// settings (ChildResponse), so the supervisor never does sums when accepting.

/// <summary>A new homework for a child.</summary>
/// <param name="SubjectId">The subject, optional.</param>
/// <param name="Text">What is to be done, required.</param>
/// <param name="DueOn">The due day. A homework set after its due day costs no penalty.</param>
public record CreateHomeworkDto(int? SubjectId, string Text, DateOnly DueOn);

/// <summary>Confirms, changes or clears the stuff of a homework (B-3100).</summary>
/// <param name="SeriesUnitId">The unit; <c>null</c> clears the confirmation (then no word numbers may be sent).</param>
/// <param name="WordFrom">First word, a 1-based number in the unit's word list; with <paramref name="WordTo"/>, or both <c>null</c> for the unit as a whole.</param>
/// <param name="WordTo">Last word, inclusive, at most the unit's word count.</param>
public record SetHomeworkStoffDto(int? SeriesUnitId, int? WordFrom, int? WordTo);

/// <summary>Gives a hand-in back for rework; the due day stays.</summary>
/// <param name="Note">What is missing, required (one line).</param>
public record ReworkHomeworkDto(string Note);
