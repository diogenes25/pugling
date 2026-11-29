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
}
