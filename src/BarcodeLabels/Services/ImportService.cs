using System.Globalization;
using System.Text;
using BarcodeLabels.Data;
using BarcodeLabels.Models;
using Dapper;

namespace BarcodeLabels.Services;

public class ImportRow
{
    public string Code = "";
    public string Name = "";
    public double? Price;
    public int? LabelCount;
}

public record ImportResult(int Added, int Updated, int Skipped);

public static class ImportService
{
    public static ImportResult Apply(IEnumerable<ImportRow> rows, bool updateExisting, bool deleteExisting = false)
    {
        using var con = Db.Open();
        using var tx = con.BeginTransaction();
        // حذف كل الأصناف القديمة داخل نفس المعاملة: إمّا أن ينجح الاستبدال كاملاً أو لا يُحذف شيء.
        if (deleteExisting)
            con.Execute("DELETE FROM Items", transaction: tx);
        int added = 0, updated = 0, skipped = 0;
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        foreach (var r in rows)
        {
            string code = (r.Code ?? "").Trim();
            string name = (r.Name ?? "").Trim();
            // رقم الصنف يجب أن يكون قابلاً للترميز كباركود (محارف لاتينية فقط)
            if (code.Length == 0 || name.Length == 0 || code.Any(c => c < 32 || c > 126))
            {
                skipped++;
                continue;
            }

            var existing = con.QuerySingleOrDefault<Item>(
                "SELECT * FROM Items WHERE Code = @code", new { code }, tx);

            if (existing == null)
            {
                con.Execute("""
                    INSERT INTO Items(Code, Name, Price, LabelCount, UpdatedAt)
                    VALUES(@code, @name, @price, @count, @now)
                    """,
                    new { code, name, price = r.Price ?? 0, count = Math.Max(0, r.LabelCount ?? 1), now }, tx);
                added++;
            }
            else if (updateExisting)
            {
                con.Execute("""
                    UPDATE Items SET Name = @name, Price = @price, LabelCount = @count, UpdatedAt = @now
                    WHERE Id = @id
                    """,
                    new
                    {
                        name,
                        price = r.Price ?? existing.Price,
                        count = Math.Max(0, r.LabelCount ?? existing.LabelCount),
                        now,
                        id = existing.Id
                    }, tx);
                updated++;
            }
            else skipped++;
        }

        tx.Commit();
        return new ImportResult(added, updated, skipped);
    }

    /// <summary>يحوّل نصاً رقمياً إلى رقم مع دعم الأرقام العربية وفواصل عشرية مختلفة.</summary>
    public static double? ParseNumber(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw.Trim())
        {
            if (ch >= '٠' && ch <= '٩') sb.Append((char)('0' + (ch - '٠')));
            else if (ch >= '۰' && ch <= '۹') sb.Append((char)('0' + (ch - '۰')));
            else if (ch == '٫') sb.Append('.');
            else sb.Append(ch);
        }

        var s = new string(sb.ToString()
            .Where(c => char.IsAsciiDigit(c) || c is '.' or ',' or '-')
            .ToArray());
        if (s.Contains(',') && !s.Contains('.')) s = s.Replace(',', '.');
        else s = s.Replace(",", "");

        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    public static int? ParseInt(string? raw)
    {
        var d = ParseNumber(raw);
        return d.HasValue ? (int)Math.Round(d.Value) : null;
    }
}
