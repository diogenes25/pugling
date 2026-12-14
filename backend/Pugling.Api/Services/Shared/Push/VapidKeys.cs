using System.Security.Cryptography;

namespace Pugling.Api.Services.Shared.Push;

/// <summary>
/// The server's VAPID key pair (B-3204): created on first use and kept in a file beside the database (the folder of the Data
/// Protection ring, <see cref="DataProtectionKeys.ResolvePath"/>), so a backup of the database folder carries it and a restart
/// keeps every subscription valid - a new key would orphan them all. The file is never committed.
/// </summary>
public sealed class VapidKeys
{
    /// <summary>The file name inside the key folder.</summary>
    public const string FileName = "vapid-p256.pkcs8";

    private readonly Lazy<(ECDsa Key, byte[] Public)> pair;

    /// <summary>Resolves the file path from configuration; nothing is read or created until the first use.</summary>
    public VapidKeys(IConfiguration configuration)
    {
        var path = Path.Combine(DataProtectionKeys.ResolvePath(configuration), FileName);
        pair = new(() => Load(path));
    }

    /// <summary>The signing key.</summary>
    public ECDsa Key => pair.Value.Key;

    /// <summary>The uncompressed public key the browser subscribes with (<c>applicationServerKey</c>).</summary>
    public byte[] PublicKey => pair.Value.Public;

    private static (ECDsa, byte[]) Load(string path)
    {
        var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        if (File.Exists(path))
        {
            key.ImportPkcs8PrivateKey(Convert.FromBase64String(File.ReadAllText(path)), out _);
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, Convert.ToBase64String(key.ExportPkcs8PrivateKey()));
        }
        return (key, WebPushCrypto.UncompressedPublic(key));
    }
}
