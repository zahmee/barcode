using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;

namespace BarcodeLabels.Services.Import;

public static class CsvImporter
{
    /// <summary>يقرأ ملفاً نصياً، وإذا لم يُحدد الفاصل يكتشفه تلقائياً من المحتوى.</summary>
    public static List<string[]> Read(string path, string? delimiter, Encoding encoding)
    {
        using var reader = new StreamReader(path, encoding, detectEncodingFromByteOrderMarks: true);
        return ReadText(reader.ReadToEnd(), delimiter);
    }

    /// <summary>يقرأ بيانات جدولية من نص مباشرة — ملصوق من إكسل أو من أي نظام آخر.</summary>
    public static List<string[]> ReadText(string text, string? delimiter)
    {
        delimiter ??= DetectDelimiter(text);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter,
            HasHeaderRecord = false,
            BadDataFound = null,
            DetectColumnCountChanges = false
        };

        using var reader = new StringReader(text);
        using var parser = new CsvParser(reader, config);
        var rows = new List<string[]>();
        while (parser.Read())
            rows.Add(parser.Record ?? Array.Empty<string>());
        return rows;
    }

    /// <summary>يكتشف الفاصل الأكثر تكراراً في أول الأسطر — الجدولة أولاً لأنها ناتج النسخ من إكسل.</summary>
    public static string DetectDelimiter(string text)
    {
        var lines = text.Replace("\r", "").Split('\n')
            .Where(l => l.Trim().Length > 0)
            .Take(10)
            .ToList();
        if (lines.Count == 0) return ",";

        string best = ",";
        int bestScore = 0;
        foreach (var c in new[] { '\t', ';', ',', '|' })
        {
            int score = lines.Sum(l => l.Count(ch => ch == c));
            if (score > bestScore)
            {
                bestScore = score;
                best = c.ToString();
            }
        }
        return best;
    }
}
