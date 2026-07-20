using System.Drawing.Printing;
using BarcodeLabels.Models;

namespace BarcodeLabels.Services;

public class PrintLine
{
    public Item Item;
    public int Count;
    public PrintLine(Item item, int count) { Item = item; Count = count; }
}

public class PrintJob
{
    public List<PrintLine> Lines { get; } = new();
    public LabelTemplate Template { get; set; } = new();
    public string StoreName = "";
    public string Currency = "";
    public string? PrinterName;
    public string? PrintToFilePath;
    public Action<int, int>? Progress;
}

public static class PrintService
{
    public static int TotalLabels(PrintJob job) => job.Lines.Sum(l => Math.Max(0, l.Count));

    /// <summary>عدد الأصناف التي ستُطبع فعلاً (عدد لواصقها أكبر من صفر).</summary>
    public static int ItemsToPrint(PrintJob job) => job.Lines.Count(l => l.Count > 0);

    /// <summary>عدد الصفحات المتوقّع، محسوباً من تسلسل اللواصق الحقيقي (يشمل الفواصل وإكمال الصفوف).</summary>
    public static int EstimatePages(PrintJob job)
    {
        var t = job.Template;
        int perRow = Math.Max(1, t.LabelsPerRow);
        int slots = BuildLabelSequence(job.Lines, perRow, Math.Max(0, t.SeparatorLabels)).Count;
        return slots == 0 ? 0 : (slots + perRow - 1) / perRow;
    }

    public static PrintDocument CreateDocument(PrintJob job)
    {
        var t = job.Template;
        int perRow = Math.Max(1, t.LabelsPerRow);
        var labels = BuildLabelSequence(job.Lines, perRow, Math.Max(0, t.SeparatorLabels));
        int totalReal = labels.Count(l => l != null);

        double pageWmm = t.WidthMm * perRow + t.GapMm * (perRow - 1);
        double pageHmm = t.HeightMm;

        var doc = new PrintDocument { DocumentName = "Barcode Labels" };
        doc.PrintController = new StandardPrintController();
        if (!string.IsNullOrWhiteSpace(job.PrinterName))
            doc.PrinterSettings.PrinterName = job.PrinterName;
        if (!string.IsNullOrWhiteSpace(job.PrintToFilePath))
        {
            doc.PrinterSettings.PrintToFile = true;
            doc.PrinterSettings.PrintFileName = job.PrintToFilePath;
        }

        doc.DefaultPageSettings.PaperSize = new PaperSize("Label", MmToHundredthInch(pageWmm), MmToHundredthInch(pageHmm));
        doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

        int index = 0;
        int printed = 0;
        var ctx = new RenderContext { StoreName = job.StoreName, Currency = job.Currency };

        doc.BeginPrint += (_, _) => { index = 0; printed = 0; };
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            g.PageUnit = GraphicsUnit.Millimeter;
            // صفحة بلا أي أمر رسم يعتبرها بعض التعريفات (خاصة الحرارية مثل ZDesigner) فارغة
            // فتتخطاها دون تغذية لاصق، فتختفي اللواصق الفاصلة — تعبئة بيضاء غير مرئية تمنع ذلك.
            g.FillRectangle(Brushes.White, 0, 0, (float)pageWmm, (float)pageHmm);
            for (int col = 0; col < perRow && index < labels.Count; col++, index++)
            {
                var item = labels[index];
                if (item != null)
                {
                    float x = (float)(col * (t.WidthMm + t.GapMm));
                    LabelRenderer.Draw(g, new RectangleF(x, 0, (float)t.WidthMm, (float)t.HeightMm), item, t, ctx);
                    printed++;
                }
            }
            job.Progress?.Invoke(printed, totalReal);
            e.HasMorePages = index < labels.Count;
        };
        return doc;
    }

    /// <summary>
    /// يبني تسلسل اللواصق. إذا كان <paramref name="separatorLabels"/> أكبر من صفر يُدرَج هذا العدد من
    /// اللواصق الفارغة بين كل سجل والذي يليه، بعد إكمال الصف الحالي أولاً حتى لا يشترك صنفان في صف واحد.
    /// إذا كان صفراً تُرصّ اللواصق بلا فراغات (يمكن أن يشترك صنفان في نفس الصف).
    /// </summary>
    static List<Item?> BuildLabelSequence(List<PrintLine> lines, int perRow, int separatorLabels)
    {
        var result = new List<Item?>();
        var active = lines.Where(l => l.Count > 0).ToList();
        for (int i = 0; i < active.Count; i++)
        {
            result.AddRange(Enumerable.Repeat<Item?>(active[i].Item, active[i].Count));
            if (separatorLabels > 0 && i < active.Count - 1)
            {
                int remainder = result.Count % perRow;
                if (remainder != 0)
                    result.AddRange(Enumerable.Repeat<Item?>(null, perRow - remainder));
                result.AddRange(Enumerable.Repeat<Item?>(null, separatorLabels));
            }
        }
        return result;
    }

    public static void Print(PrintJob job)
    {
        if (TotalLabels(job) == 0) return;
        using var doc = CreateDocument(job);
        doc.Print();
    }

    static int MmToHundredthInch(double mm) => Math.Max(1, (int)Math.Round(mm / 25.4 * 100));
}
