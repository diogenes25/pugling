using Pugling.Contracts.Shared;

namespace Pugling.Contracts.Supervisor;

// Contract of a child's school access (WebUntis, B-654) and the homework read through it. The password is write-only: no
// response carries it, so the father's school credentials never travel back to a browser or an agent.

/// <summary>Sets or changes a child's WebUntis access.</summary>
/// <param name="Server">The WebUntis host only, e.g. <c>nessa.webuntis.com</c> (no scheme, no path).</param>
/// <param name="School">The school's login name in WebUntis.</param>
/// <param name="UserName">The WebUntis user name (a parents' or the child's own login).</param>
/// <param name="Password">The password. Required when setting the access up; <c>null</c> or empty on a change keeps the stored one.</param>
/// <param name="StudentId">The child's WebUntis student id: only homework recorded for it is the child's.</param>
public record SetSchoolAccountDto(string Server, string School, string UserName, string? Password, int StudentId);

/// <summary>A child's WebUntis access as the supervisor sees it - never with the password.</summary>
/// <param name="Configured">Whether an access is set up; all other fields are <c>null</c> when not.</param>
/// <param name="Server">The WebUntis host.</param>
/// <param name="School">The school's login name.</param>
/// <param name="UserName">The WebUntis user name.</param>
/// <param name="StudentId">The child's WebUntis student id.</param>
/// <param name="UpdatedAt">When the access was last set or changed (UTC).</param>
/// <param name="LastFetchAt">When homework was last fetched with it (UTC), successful or not.</param>
/// <param name="LastFetchError">The error code of the last fetch (<c>school_login_failed</c>, <c>school_unreachable</c>, …), <c>null</c> after a success.</param>
/// <param name="LastImportOn">The learning day of the last completed daily homework import (B-1260), <c>null</c> before the first.</param>
public record SchoolAccountResponse(bool Configured, string? Server, string? School, string? UserName, int? StudentId,
    DateTime? UpdatedAt, DateTime? LastFetchAt, string? LastFetchError, DateOnly? LastImportOn);

/// <summary>One homework of the child as WebUntis lists it, fetched live (nothing of it is stored).</summary>
/// <param name="Id">The WebUntis id of the homework.</param>
/// <param name="Subject">The subject as WebUntis names it.</param>
/// <param name="SubjectId">The Pugling subject of the same name (case ignored), <c>null</c> without a match.</param>
/// <param name="Teacher">The teacher's name, if WebUntis gives one.</param>
/// <param name="AssignedOn">The day it was set.</param>
/// <param name="DueOn">The due day.</param>
/// <param name="Text">What is to be done.</param>
/// <param name="Remark">The teacher's remark, if any.</param>
/// <param name="Completed">Whether it is ticked off in WebUntis.</param>
/// <param name="Missed">Not completed and its due day is over (learning-day calendar).</param>
public record SchoolHomeworkResponse(long Id, string Subject, int? SubjectId, string? Teacher, DateOnly AssignedOn, DateOnly DueOn,
    string Text, string? Remark, bool Completed, bool Missed);

/// <summary>
/// Result of a homework import (B-1260): the school homework not taken over before, one Pugling homework per subject, due
/// today - the child confirms it with a hand-in.
/// </summary>
/// <param name="Taken">How many WebUntis homework entries were taken over in this run.</param>
/// <param name="Created">The homework created from them, one per subject; empty when nothing was new.</param>
public record SchoolHomeworkImportResponse(int Taken, IReadOnlyList<HomeworkResponse> Created);
