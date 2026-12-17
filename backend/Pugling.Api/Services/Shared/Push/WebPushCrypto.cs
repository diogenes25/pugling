using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Pugling.Api.Services.Shared.Push;

/// <summary>
/// The two cryptographic halves of Web Push, built from the framework alone (B-3204): the message encryption of RFC 8291
/// (<c>aes128gcm</c>, RFC 8188) and the VAPID JWT of RFC 8292 (ES256). No package: both are a page of primitives, and the
/// RFC 8291 appendix gives a vector the unit test checks byte for byte.
/// </summary>
public static class WebPushCrypto
{
    private const int RecordSize = 4096;

    /// <summary>
    /// Encrypts <paramref name="plaintext"/> for one subscription into the request body of a push (header + one record).
    /// <paramref name="salt"/> and <paramref name="senderKey"/> are random per message; they are parameters only so the test can
    /// feed the RFC's fixed values.
    /// </summary>
    /// <param name="plaintext">The message; at most 3993 bytes fit one record.</param>
    /// <param name="uaPublic">The browser's uncompressed P-256 public key (65 bytes).</param>
    /// <param name="authSecret">The browser's 16-byte auth secret.</param>
    /// <param name="salt">16 random bytes; <c>null</c> = generate.</param>
    /// <param name="senderKey">The sender's one-time key pair; <c>null</c> = generate.</param>
    public static byte[] Encrypt(byte[] plaintext, byte[] uaPublic, byte[] authSecret, byte[]? salt = null, ECDiffieHellman? senderKey = null)
    {
        if (plaintext.Length > RecordSize - 86 - 16 - 1)
            throw new ArgumentException("A push message must fit one record.", nameof(plaintext));
        salt ??= RandomNumberGenerator.GetBytes(16);
        var ownsKey = senderKey is null;
        senderKey ??= ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        try
        {
            var asPublic = UncompressedPublic(senderKey);
            using var ua = ECDiffieHellman.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = uaPublic[1..33], Y = uaPublic[33..65] },
            });
            // DeriveRawSecretAgreement = the bare x coordinate, the ecdh_secret of the RFC.
            var ecdh = senderKey.DeriveRawSecretAgreement(ua.PublicKey);
            var keyInfo = Concat(Encoding.ASCII.GetBytes("WebPush: info\0"), uaPublic, asPublic);
            var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ecdh, 32, authSecret, keyInfo);
            var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
            var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

            // The last (here: only) record ends with the 0x02 delimiter; no further padding.
            var record = Concat(plaintext, [0x02]);
            var cipher = new byte[record.Length];
            var tag = new byte[16];
            using (var gcm = new AesGcm(cek, 16)) gcm.Encrypt(nonce, record, cipher, tag);

            var header = new List<byte>(86);
            header.AddRange(salt);
            header.AddRange([0, 0, 0x10, 0]); // record size 4096, big endian
            header.Add((byte)asPublic.Length);
            header.AddRange(asPublic);
            return Concat([.. header], cipher, tag);
        }
        finally
        {
            if (ownsKey) senderKey.Dispose();
        }
    }

    /// <summary>
    /// The decrypting half (the browser's side), only for the round-trip test: it derives the keys the way RFC 8291 section 3.4
    /// says for the user agent and so proves <see cref="Encrypt"/> against an independent reading of the same document.
    /// </summary>
    internal static byte[] Decrypt(byte[] body, ECDiffieHellman uaKey, byte[] authSecret)
    {
        var salt = body[..16];
        var idLen = body[20];
        var asPublic = body[21..(21 + idLen)];
        var cipherAndTag = body[(21 + idLen)..];
        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = asPublic[1..33], Y = asPublic[33..65] },
        });
        var ecdh = uaKey.DeriveRawSecretAgreement(sender.PublicKey);
        var keyInfo = Concat(Encoding.ASCII.GetBytes("WebPush: info\0"), UncompressedPublic(uaKey), asPublic);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ecdh, 32, authSecret, keyInfo);
        var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));
        var cipher = cipherAndTag[..^16];
        var plain = new byte[cipher.Length];
        using (var gcm = new AesGcm(cek, 16)) gcm.Decrypt(nonce, cipher, cipherAndTag[^16..], plain);
        return plain[..^1]; // drop the 0x02 delimiter
    }

    /// <summary>
    /// The <c>Authorization</c> header value of RFC 8292 for a push service: an ES256 JWT over audience (the endpoint's origin),
    /// expiry (twelve hours, below the 24 h limit) and the contact subject, plus the public key.
    /// </summary>
    public static string VapidAuthorization(Uri endpoint, ECDsa vapidKey, byte[] vapidPublic, string subject, DateTimeOffset now)
    {
        var header = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("{\"typ\":\"JWT\",\"alg\":\"ES256\"}"));
        var claims = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(
            System.Text.Json.JsonSerializer.Serialize(new
            {
                aud = endpoint.GetLeftPart(UriPartial.Authority),
                exp = now.AddHours(12).ToUnixTimeSeconds(),
                sub = subject,
            })));
        var signingInput = $"{header}.{claims}";
        // IEEE P1363 = the raw r||s a JWT wants (not DER).
        var signature = vapidKey.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return $"vapid t={signingInput}.{WebEncoders.Base64UrlEncode(signature)}, k={WebEncoders.Base64UrlEncode(vapidPublic)}";
    }

    /// <summary>The 65-byte uncompressed point <c>0x04 || X || Y</c> of a P-256 key.</summary>
    public static byte[] UncompressedPublic(ECDiffieHellman key)
    {
        var p = key.ExportParameters(false);
        return Concat([0x04], p.Q.X!, p.Q.Y!);
    }

    /// <summary>The 65-byte uncompressed point of an ECDSA key.</summary>
    public static byte[] UncompressedPublic(ECDsa key)
    {
        var p = key.ExportParameters(false);
        return Concat([0x04], p.Q.X!, p.Q.Y!);
    }

    private static byte[] Concat(params byte[][] parts)
    {
        var all = new byte[parts.Sum(p => p.Length)];
        var at = 0;
        foreach (var p in parts)
        {
            p.CopyTo(all, at);
            at += p.Length;
        }
        return all;
    }
}
