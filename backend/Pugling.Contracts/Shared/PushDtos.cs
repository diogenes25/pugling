namespace Pugling.Contracts.Shared;

/// <summary>One device's Web Push subscription as the browser's <c>PushSubscription.toJSON()</c> gives it (B-3204).</summary>
/// <param name="Endpoint">The push service URL; https only.</param>
/// <param name="P256dh">The browser's P-256 public key, base64url.</param>
/// <param name="Auth">The browser's auth secret, base64url.</param>
public record PushSubscribeRequest(string Endpoint, string P256dh, string Auth);

/// <summary>What the page needs to subscribe and to show its switches (B-3204).</summary>
/// <param name="PublicKey">The server's VAPID public key (base64url) - the browser's <c>applicationServerKey</c>.</param>
/// <param name="Devices">How many devices of this account are subscribed.</param>
/// <param name="DigestAvailable">Whether the caller is a supervisor and so may switch the one-line digest.</param>
/// <param name="DigestEnabled">The supervisor's digest switch; <c>false</c> for anyone else.</param>
public record PushSettingsResponse(string PublicKey, int Devices, bool DigestAvailable, bool DigestEnabled);

/// <summary>Sets the supervisor's digest switch (default off).</summary>
public record SetPushDigestRequest(bool Enabled);
