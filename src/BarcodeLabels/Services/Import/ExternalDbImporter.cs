using System.Data;
using System.Data.Common;

namespace BarcodeLabels.Services.Import;

public static class ExternalDbImporter
{
    public static readonly string[] Providers = { "SQL Server", "MySQL", "Access" };

    public static DataTable Query(string provider, string connectionString, string sql)
    {
        using DbConnection con = Create(provider, connectionString);
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = sql;
        var table = new DataTable();
        using var reader = cmd.ExecuteReader();
        table.Load(reader);
        return table;
    }

    static DbConnection Create(string provider, string cs) => provider switch
    {
        "SQL Server" => new Microsoft.Data.SqlClient.SqlConnection(cs),
        "MySQL" => new MySqlConnector.MySqlConnection(cs),
        "Access" => new System.Data.OleDb.OleDbConnection(cs),
        _ => throw new ArgumentException("مزود قاعدة بيانات غير معروف: " + provider)
    };
}
