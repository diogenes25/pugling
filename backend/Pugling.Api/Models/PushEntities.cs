namespace Pugling.Api.Models;

/// <summary>
/// One browser/device subscription for Web Push (B-3204), owned by an account: one account may hold several devices. The
/// endpoint is unique across accounts - a device that signs in as someone else moves its subscription, it never doubles it.
/// </summary>
public class PushSubscription
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account? Account { get; set; }
    /// <summary>The push service URL the browser gave; always https (checked on subscribe - the server posts to it).</summary>
    public string Endpoint { get; set; } = "";
    /// <summary>The browser's P-256 public key, base64url (RFC 8291 <c>ua_public</c>).</summary>
    public string P256dh { get; set; } = "";
    /// <summary>The browser's 16-byte auth secret, base64url (RFC 8291 <c>auth_secret</c>).</summary>
    public string Auth { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>What a reminder was about, for <see cref="PushReminderLog"/>.</summary>
public enum PushReminderKind
{
    /// <summary>The child's own "a duty is still open" reminder.</summary>
    Child = 0,
    /// <summary>The supervisor's one-line digest of the children who have not practised.</summary>
    Digest = 1,
}

/// <summary>
/// The record that an account was reminded on a learning day (B-3204): at most one row per account, kind and day, so a restart
/// or a second timer tick never sends twice. Written before the send, so a failing push is not retried every quarter of an hour.
/// </summary>
public class PushReminderLog
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account? Account { get; set; }
    public PushReminderKind Kind { get; set; }
    /// <summary>The learning day (German time, <c>LearningDay</c>).</summary>
    public DateOnly Day { get; set; }
    public DateTime SentAt { get; set; }
}
