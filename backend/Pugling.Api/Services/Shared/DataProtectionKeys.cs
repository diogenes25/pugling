using Microsoft.Data.Sqlite;

namespace Pugling.Api.Services.Shared;

/// <summary>Where the Data Protection key ring lives (B-654).</summary>
public static class DataProtectionKeys
{
    /// <summary>The folder name next to the database when no path is configured.</summary>
    public const string DefaultFolder = "pugling-keys";

    /// <summary>
    /// <c>DataProtection:KeysPath</c> when set, otherwise <see cref="DefaultFolder"/> beside the database file of
    /// <c>ConnectionStrings:Default</c> - so a backup of the database folder carries the ring that decrypts its school passwords.
    /// </summary>
    public static string ResolvePath(IConfiguration configuration)
    {
        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } configured) return configured;
        var dataSource = new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default") ?? "Data Source=pugling.db").DataSource;
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dataSource)) ?? ".", DefaultFolder);
    }
}
