using Microsoft.Extensions.Configuration;

namespace Pugling.Api.Tests;

/// <summary>B-654: where the Data Protection key ring lives - beside the database unless a path is configured.</summary>
public class DataProtectionKeysTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value)).Build();

    [Fact]
    public void Ohne_Pfad_Liegt_Der_Ring_Neben_Der_Datenbank()
    {
        var db = Path.Combine(Path.GetTempPath(), "pugling-dp-probe", "family.db");
        var path = DataProtectionKeys.ResolvePath(Config(("ConnectionStrings:Default", $"Data Source={db}")));
        Assert.Equal(Path.Combine(Path.GetDirectoryName(db)!, "pugling-keys"), path);
    }

    [Fact]
    public void Ein_Konfigurierter_Pfad_Gewinnt()
    {
        var keys = Path.Combine(Path.GetTempPath(), "elsewhere-keys");
        var path = DataProtectionKeys.ResolvePath(Config(("ConnectionStrings:Default", "Data Source=x.db"), ("DataProtection:KeysPath", keys)));
        Assert.Equal(keys, path);
    }

    [Fact]
    public void Ein_Leerer_Pfad_Gilt_Als_Nicht_Gesetzt()
    {
        var db = Path.Combine(Path.GetTempPath(), "pugling-dp-probe", "family.db");
        var path = DataProtectionKeys.ResolvePath(Config(("ConnectionStrings:Default", $"Data Source={db}"), ("DataProtection:KeysPath", "")));
        Assert.EndsWith("pugling-keys", path, StringComparison.Ordinal);
    }
}
