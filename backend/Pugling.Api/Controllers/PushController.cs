using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;
using Pugling.Api.Services.Shared.Push;

namespace Pugling.Api.Controllers;

/// <summary>
/// The Web Push subscription of the caller's account (B-3204). <b>Deliberately tier-neutral</b> like <see cref="AuthController"/>
/// and <see cref="RemarksController"/>: the same account subscribes a child's phone and a father's phone, and the resource
/// belongs to the account, not to a tier. Only the digest switch is a supervisor's.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.V1 + "/push")]
[Tags("Push")]
[Produces("application/json")]
[Authorize]
public class PushController(PuglingDbContext db, VapidKeys keys, TimeProvider time) : ControllerBase
{
    /// <summary>The server's VAPID public key, the number of subscribed devices and (for a supervisor) the digest switch.</summary>
    [HttpGet("settings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<PushSettingsResponse>> Settings(CancellationToken ct)
    {
        var accountId = User.AccountId()!.Value;
        var devices = await db.PushSubscriptions.CountAsync(s => s.AccountId == accountId, ct);
        var digest = User.IsSupervisor() && User.AdultId() is { } adultId
            && await db.Adults.AnyAsync(a => a.Id == adultId && a.PushDigest, ct);
        return new PushSettingsResponse(WebEncoders.Base64UrlEncode(keys.PublicKey), devices, User.IsSupervisor(), digest);
    }

    /// <summary>
    /// Registers this device. Idempotent by endpoint: the same endpoint again updates its keys, and an endpoint that belonged to
    /// another account moves to the caller (a shared device that signs in as someone else). 400 <c>validation_error</c> for an
    /// endpoint that is not an https push service address or for keys that are not base64url of the right length.
    /// </summary>
    [HttpPost("subscriptions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Subscribe(PushSubscribeRequest request, CancellationToken ct)
    {
        if (!PushEndpoint.IsAcceptable(request.Endpoint ?? "", out _) || !KeyOk(request.P256dh, 65) || !KeyOk(request.Auth, 16))
            return this.ProblemWithCode(ApiErrors.ValidationError, "The subscription needs an https endpoint and valid keys.");
        var accountId = User.AccountId()!.Value;
        var row = await db.PushSubscriptions.FirstOrDefaultAsync(s => s.Endpoint == request.Endpoint, ct);
        if (row is null)
            db.PushSubscriptions.Add(new PushSubscription
            {
                AccountId = accountId,
                Endpoint = request.Endpoint!,
                P256dh = request.P256dh,
                Auth = request.Auth,
                CreatedAt = time.GetUtcNow().UtcDateTime,
            });
        else
        {
            row.AccountId = accountId;
            row.P256dh = request.P256dh;
            row.Auth = request.Auth;
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
        {
            // Two requests with one new endpoint: the unique index let one win; the winner's row holds the same keys.
        }
        return NoContent();
    }

    /// <summary>Removes this device's subscription (own endpoints only; an unknown one is a no-op).</summary>
    /// <param name="endpoint">The endpoint to remove.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpDelete("subscriptions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unsubscribe([FromQuery] string endpoint, CancellationToken ct)
    {
        var accountId = User.AccountId()!.Value;
        await db.PushSubscriptions.Where(s => s.AccountId == accountId && s.Endpoint == endpoint).ExecuteDeleteAsync(ct);
        return NoContent();
    }

    /// <summary>Switches the one-line digest of children who have not practised (supervisors only, default off).</summary>
    [HttpPut("digest")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetDigest(SetPushDigestRequest request, CancellationToken ct)
    {
        var adultId = User.AdultId()!.Value;
        await db.Adults.Where(a => a.Id == adultId).ExecuteUpdateAsync(a => a.SetProperty(x => x.PushDigest, request.Enabled), ct);
        return NoContent();
    }

    private const int SqliteUniqueViolation = 2067;

    private static bool KeyOk(string? value, int bytes)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128) return false;
        try
        {
            var raw = WebEncoders.Base64UrlDecode(value);
            // A P-256 public key is the uncompressed point, 0x04 first; anything else would fail at every send.
            return raw.Length == bytes && (bytes != 65 || raw[0] == 0x04);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
