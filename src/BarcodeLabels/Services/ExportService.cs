using System.Globalization;
using System.Text;
using BarcodeLabels.Models;
using ClosedXML.Excel;
using CsvHelper;

namespace BarcodeLabels.Services;

/// <summary>
/// تصدير الأصناف إلى إكسل أو CSV. الترويسات عربية ومطابقة لكلمات التخمين في شاشة الاستيراد
/// حتى يُعاد استيراد الملف المصدَّر على جهاز آخر بمطابقة أعمدة تلقائية.
/// </summary>
public static class ExportService
{
    static readonly string[] Headers = { "رقم الصنف", "اسم الصنف", "السعر", "عدد اللواصق", "ملاحظات", "آخر تحديث", "آخر طباعة" };

    public static void ToXlsx(string path, IReadOnlyList<Item> items)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("الأصناف");
        ws.RightToLeft = true;
        for (int c = 0; c < Headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = Headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(235, 240, 248);
        }
        for (int r = 0; r < items.Count; r++)
        {
            var i = items[r];
            // الرقم كنص حتى لا يحذف إكسل الأصفار البادئة أو يحوله إلى صيغة علمية
            ws.Cell(r + 2, 1).Value = i.Code;
            ws.Cell(r + 2, 1).Style.NumberFormat.Format = "@";
            ws.Cell(r + 2, 2).Value = i.Name;
            ws.Cell(r + 2, 3).Value = i.Price;
            ws.Cell(r + 2, 4).Value = i.LabelCount;
            ws.Cell(r + 2, 5).Value = i.Notes ?? "";
            ws.Cell(r + 2, 6).Value = i.UpdatedAt;
            ws.Cell(r + 2, 7).Value = i.LastPrintedAt;
        }
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    public static void ToCsv(string path, IReadOnlyList<Item> items)
    {
        // ترميز UTF-8 مع BOM حتى يفتح إكسل النص العربي صحيحاً
        using var writer = new StreamWriter(path, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
        foreach (var h in Headers) csv.WriteField(h);
        csv.NextRecord();
        foreach (var i in items)
        {
            csv.WriteField(i.Code);
            csv.WriteField(i.Name);
            csv.WriteField(i.Price.ToString(CultureInfo.InvariantCulture));
            csv.WriteField(i.LabelCount);
            csv.WriteField(i.Notes ?? "");
            csv.WriteField(i.UpdatedAt);
            csv.WriteField(i.LastPrintedAt);
            csv.NextRecord();
        }
    }
}
