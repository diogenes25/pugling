namespace Pugling.Api.Models;

/// <summary>
/// A child's access to the school's WebUntis (B-654): one row per child, set by a supervisor. It may be a parents' login
/// that sees several children - <see cref="StudentId"/> picks this child's homework out of it. The password is the one
/// secret the server must read back (it logs in with it), so it is stored encrypted with Data Protection, never hashed and
/// never returned.
/// </summary>
public class SchoolAccount
{
    /// <summary>The child, also the key: one access per child; it disappears with the child.</summary>
    public int ChildId { get; set; }
    public Child? Child { get; set; }

    /// <summary>The WebUntis host, e.g. <c>nessa.webuntis.com</c> - a host name only, checked against the allowed suffix.</summary>
    public string Server { get; set; } = "";

    /// <summary>The school's login name in WebUntis (the <c>school</c> query parameter).</summary>
    public string School { get; set; } = "";

    /// <summary>The WebUntis user name.</summary>
    public string UserName { get; set; } = "";

    /// <summary>The password, protected with the purpose <c>Pugling.SchoolAccount.v1</c>; unreadable without the key ring.</summary>
    public string ProtectedPassword { get; set; } = "";

    /// <summary>The child's WebUntis student id: a homework counts for the child only if its record names this id.</summary>
    public int StudentId { get; set; }

    /// <summary>When the access was last set or changed.</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>When the homework was last fetched with this access, successful or not.</summary>
    public DateTime? LastFetchAt { get; set; }

    /// <summary>The error code of the last fetch (<c>school_login_failed</c>, …), or <c>null</c> when it succeeded.</summary>
    public string? LastFetchError { get; set; }

    /// <summary>
    /// The learning day of the last completed daily import (B-1260), or <c>null</c> before the first. The timer imports once
    /// per school day; a fetch that failed for a passing reason leaves it unset, so the next tick tries again.
    /// </summary>
    public DateOnly? LastImportOn { get; set; }
}

/// <summary>
/// One WebUntis homework taken over into a Pugling <see cref="Homework"/> by the daily import (B-1260). The unique key on
/// child and WebUntis id is what makes the import take every school homework once: a second run the same day, a late
/// entry picked up the day after, or the timer and the supervisor's manual import racing each other never repeat it.
/// </summary>
public class SchoolHomeworkImport
{
    public int Id { get; set; }

    /// <summary>The child; the record disappears with it.</summary>
    public int ChildId { get; set; }
    public Child? Child { get; set; }

    /// <summary>The homework's id in WebUntis.</summary>
    public long WebUntisId { get; set; }

    /// <summary>
    /// The Pugling homework it went into, <c>null</c> once the supervisor deleted that homework - the record stays, or the
    /// next import would bring the deleted homework back.
    /// </summary>
    public int? HomeworkId { get; set; }
    public Homework? Homework { get; set; }

    public DateTime ImportedAt { get; set; }
}

/// <summary>
/// A supervisor's tick on one WebUntis homework of a child: "seen, it is done". WebUntis often keeps homework unticked although
/// the child did it, so the tick stands above the school's flag - the homework counts as done, is no longer missed and is not
/// taken over by the daily import. Nothing of the homework itself is stored (it stays live in WebUntis); the unique key on
/// child and WebUntis id keeps one tick per homework, and taking it back deletes the row.
/// </summary>
public class SchoolHomeworkCheck
{
    public int Id { get; set; }

    /// <summary>The child; the tick disappears with it.</summary>
    public int ChildId { get; set; }
    public Child? Child { get; set; }

    /// <summary>The homework's id in WebUntis.</summary>
    public long WebUntisId { get; set; }

    /// <summary>The supervisor who ticked it, <c>null</c> once that adult is gone - the tick itself stays.</summary>
    public int? AdultId { get; set; }
    public Adult? Adult { get; set; }

    public DateTime CheckedAt { get; set; }
}
