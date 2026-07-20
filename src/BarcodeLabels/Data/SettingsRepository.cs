using Dapper;

namespace BarcodeLabels.Data;

public static class SettingsRepository
{
    public static string Get(string key, string def = "")
    {
        using var con = Db.Open();
        return con.ExecuteScalar<string?>("SELECT Value FROM Settings WHERE Key = @key", new { key }) ?? def;
    }

    public static void Set(string key, string value)
    {
        using var con = Db.Open();
        con.Execute("INSERT INTO Settings(Key, Value) VALUES(@key, @value) " +
                    "ON CONFLICT(Key) DO UPDATE SET Value = @value", new { key, value });
    }
}
