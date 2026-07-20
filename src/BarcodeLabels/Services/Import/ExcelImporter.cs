using ClosedXML.Excel;

namespace BarcodeLabels.Services.Import;

public static class ExcelImporter
{
    public static List<string[]> Read(string path)
    {
        using var wb = new XLWorkbook(path);
        var ws = wb.Worksheets.First();
        var range = ws.RangeUsed();
        var rows = new List<string[]>();
        if (range == null) return rows;

        int cols = range.ColumnCount();
        foreach (var row in range.Rows())
        {
            var arr = new string[cols];
            for (int c = 1; c <= cols; c++)
                arr[c - 1] = row.Cell(c).GetFormattedString();
            rows.Add(arr);
        }
        return rows;
    }
}
