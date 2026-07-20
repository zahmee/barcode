using Dapper;
using Microsoft.Data.Sqlite;

namespace BarcodeLabels.Data;

public static class Db
{
    sealed class TableColumn
    {
        public string Name { get; set; } = "";
    }

    public static string DbPath { get; } = Path.Combine(AppContext.BaseDirectory, "barcode.db");

    public static SqliteConnection Open()
    {
        var con = new SqliteConnection($"Data Source={DbPath}");
        con.Open();
        return con;
    }

    public static void Initialize()
    {
        using var con = Open();
        con.Execute("""
            CREATE TABLE IF NOT EXISTS Items(
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                Code       TEXT NOT NULL UNIQUE,
                Name       TEXT NOT NULL,
                Price      REAL NOT NULL DEFAULT 0,
                LabelCount INTEGER NOT NULL DEFAULT 1,
                Notes      TEXT,
                UpdatedAt  TEXT NOT NULL DEFAULT '',
                LastPrintedAt TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS LabelTemplates(
                Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                Name            TEXT NOT NULL,
                WidthMm         REAL NOT NULL,
                HeightMm        REAL NOT NULL,
                MarginMm        REAL NOT NULL DEFAULT 1.5,
                LabelsPerRow    INTEGER NOT NULL DEFAULT 1,
                GapMm           REAL NOT NULL DEFAULT 2,
                ShowStoreName   INTEGER NOT NULL DEFAULT 1,
                StoreNameFontPt REAL NOT NULL DEFAULT 6.5,
                StoreNameVertical INTEGER NOT NULL DEFAULT 0,
                StoreNameVerticalMarginMm REAL NOT NULL DEFAULT 0,
                StoreNameVerticalRightMarginMm REAL NOT NULL DEFAULT 0,
                ShowName        INTEGER NOT NULL DEFAULT 1,
                NameAlignment   TEXT NOT NULL DEFAULT 'وسط',
                NameMaxLines    INTEGER NOT NULL DEFAULT 1,
                NameBold        INTEGER NOT NULL DEFAULT 0,
                ShowPrice       INTEGER NOT NULL DEFAULT 1,
                PriceVertical   INTEGER NOT NULL DEFAULT 0,
                PriceVerticalMarginMm REAL NOT NULL DEFAULT 0,
                PriceVerticalLeftMarginMm REAL NOT NULL DEFAULT 0,
                ShowCode        INTEGER NOT NULL DEFAULT 1,
                NameFontPt      REAL NOT NULL DEFAULT 7,
                PriceFontPt     REAL NOT NULL DEFAULT 8,
                PriceVerticalFontPt REAL NOT NULL DEFAULT 10,
                BarcodeHeightMm REAL NOT NULL DEFAULT 8,
                BarcodeWidthPercent REAL NOT NULL DEFAULT 88,
                BarcodeType     TEXT NOT NULL DEFAULT 'Code128',
                SeparatorLabels INTEGER NOT NULL DEFAULT 0,
                Rotate180       INTEGER NOT NULL DEFAULT 0,
                IsDefault       INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Settings(
                Key   TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """);

        EnsureColumn(con, "LabelTemplates", "StoreNameVertical", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "BarcodeWidthPercent", "REAL NOT NULL DEFAULT 88");
        EnsureColumn(con, "LabelTemplates", "PriceVertical", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "SeparatorLabels", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "PriceVerticalFontPt", "REAL NOT NULL DEFAULT 10");
        EnsureColumn(con, "LabelTemplates", "StoreNameVerticalMarginMm", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "PriceVerticalMarginMm", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "StoreNameVerticalRightMarginMm", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "PriceVerticalLeftMarginMm", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "NameAlignment", "TEXT NOT NULL DEFAULT 'وسط'");
        EnsureColumn(con, "LabelTemplates", "NameMaxLines", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumn(con, "LabelTemplates", "NameBold", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(con, "LabelTemplates", "StoreNameFontPt", "REAL NOT NULL DEFAULT 6.5");
        EnsureColumn(con, "LabelTemplates", "Rotate180", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(con, "Items", "LastPrintedAt", "TEXT NOT NULL DEFAULT ''");

        if (con.ExecuteScalar<long>("SELECT COUNT(*) FROM LabelTemplates") == 0)
        {
            // القالب المعتمد في العمل (40 × 20) افتراضي للتنصيبات الجديدة
            con.Execute(
                "INSERT INTO LabelTemplates(Name, WidthMm, HeightMm, IsDefault) VALUES " +
                "('40 × 20 مم', 40, 20, 1), ('38 × 25 مم', 38, 25, 0), ('40 × 30 مم', 40, 30, 0), ('50 × 25 مم', 50, 25, 0)");
        }

        // ضمان توفّر قالب 40 × 20 حتى في قواعد البيانات القائمة، دون تغيير القالب الافتراضي الحالي
        if (con.ExecuteScalar<long>("SELECT COUNT(*) FROM LabelTemplates WHERE Name = '40 × 20 مم'") == 0)
        {
            con.Execute("INSERT INTO LabelTemplates(Name, WidthMm, HeightMm, IsDefault) VALUES ('40 × 20 مم', 40, 20, 0)");
        }

        con.Execute("""
            INSERT OR IGNORE INTO Settings(Key, Value) VALUES
            ('StoreName', ''), ('Currency', ''), ('DefaultPrinter', ''), ('DefaultBarcodeType', 'Code128');
            """);
    }

    static void EnsureColumn(SqliteConnection con, string table, string column, string definition)
    {
        bool exists = con.Query<TableColumn>("PRAGMA table_info(" + table + ")")
            .Any(c => string.Equals(c.Name, column, StringComparison.OrdinalIgnoreCase));
        if (!exists)
            con.Execute($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
    }
}
