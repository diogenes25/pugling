using System.Net;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared.Push;

/// <summary>What the push service answered.</summary>
public enum PushOutcome
{
    /// <summary>Accepted (2xx).</summary>
    Sent,
    /// <summary>The subscription is gone (404/410): the row is deleted.</summary>
    Gone,
    /// <summary>Any other failure; the subscription stays, the next day tries again.</summary>
    Failed,
}

/// <summary>Sends one Web Push message; the seam a test replaces with a recording stub (B-3204).</summary>
public interface IPushSender
{
    /// <summary>Sends <paramref name="payload"/> (JSON for the service worker) to one subscription.</summary>
    Task<PushOutcome> SendAsync(PushSubscription subscription, string payload, CancellationToken ct);
}

/// <summary>The real sender: encrypts per RFC 8291, signs per RFC 8292 and posts to the browser vendor's push service.</summary>
public sealed class WebPushSender(HttpClient http, VapidKeys keys, IConfiguration configuration, TimeProvider time,
    ILogger<WebPushSender> logger) : IPushSender
{
    /// <inheritdoc />
    public async Task<PushOutcome> SendAsync(PushSubscription subscription, string payload, CancellationToken ct)
    {
        // The endpoint came from a client: only https, never a loopback or private address (the server must not be made to
        // call its own network). Checked again here, not only on subscribe, so a row from an older build cannot bypass it.
        if (!PushEndpoint.IsAcceptable(subscription.Endpoint, out var uri)) return PushOutcome.Failed;
        try
        {
            var body = WebPushCrypto.Encrypt(System.Text.Encoding.UTF8.GetBytes(payload),
                Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(subscription.P256dh),
                Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(subscription.Auth));
            using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new ByteArrayContent(body) };
            request.Content.Headers.ContentType = new("application/octet-stream");
            request.Content.Headers.ContentEncoding.Add("aes128gcm");
            request.Headers.TryAddWithoutValidation("TTL", "3600");
            request.Headers.TryAddWithoutValidation("Urgency", "normal");
            request.Headers.TryAddWithoutValidation("Authorization", WebPushCrypto.VapidAuthorization(uri!, keys.Key, keys.PublicKey,
                configuration["Reminders:Subject"] ?? "mailto:admin@pugling.invalid", time.GetUtcNow()));
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return PushOutcome.Sent;
            return response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone ? PushOutcome.Gone : PushOutcome.Failed;
        }
        catch (Exception ex) when (ex is HttpRequestException or FormatException or ArgumentException
            or System.Security.Cryptography.CryptographicException
            || ex is TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Push an {Host} fehlgeschlagen.", uri?.Host);
            return PushOutcome.Failed;
        }
    }
}

/// <summary>The rule for a subscription endpoint the server will call.</summary>
public static class PushEndpoint
{
    /// <summary>
    /// https only, no credentials in the URL, no literal loopback/private/link-local address and no <c>localhost</c>. A host name
    /// that resolves to a private address is not caught here - the browser vendors' push services are public names; a literal
    /// check removes the cheap abuse (<c>https://127.0.0.1:5200</c>).
    /// </summary>
    public static bool IsAcceptable(string endpoint, out Uri? uri)
    {
        uri = null;
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || u.UserInfo.Length > 0
            || endpoint.Length > 1024)
            return false;
        if (u.IsLoopback || u.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || u.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) || !u.Host.Contains('.') && !u.HostNameType.Equals(UriHostNameType.IPv6))
            return false;
        if (IPAddress.TryParse(u.Host.Trim('[', ']'), out var ip) && IsPrivate(ip)) return false;
        uri = u;
        return true;
    }

    /// <summary>
    /// The connect step of the push client: resolves the host itself and refuses when <b>any</b> answer is a private or special
    /// address, then connects to the checked address. A literal-IP check alone is no defence - an attacker's DNS name can resolve
    /// to <c>10.x</c> or the cloud metadata address.
    /// </summary>
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
        if (addresses.Length == 0 || addresses.Any(IsPrivate))
            throw new HttpRequestException("The push endpoint resolves to a non-public address.");
        var socket = new System.Net.Sockets.Socket(addresses[0].AddressFamily, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp)
        {
            NoDelay = true,
        };
        try
        {
            await socket.ConnectAsync(addresses[0], context.DnsEndPoint.Port, ct);
            return new System.Net.Sockets.NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Loopback, private, link-local, carrier-grade NAT, multicast, reserved and benchmarking ranges, and IPv6 equivalents.</summary>
    internal static bool IsPrivate(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || ip.IsIPv6Multicast
            || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.Any)) return true;
        var b = ip.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || b[0] == 0 || b[0] == 169 && b[1] == 254 || b[0] == 172 && b[1] is >= 16 and <= 31
            || b[0] == 192 && b[1] == 168 || b[0] == 100 && b[1] is >= 64 and <= 127 || b[0] >= 224
            || b[0] == 198 && b[1] is 18 or 19 || b[0] == 192 && b[1] == 0 && b[2] == 0);
    }
}
