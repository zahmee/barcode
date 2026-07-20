using System.Drawing.Imaging;
using BarcodeLabels.Models;
using BarcodeLabels.Services;

namespace BarcodeLabels;

/// <summary>أدوات فحص ذاتي تُشغَّل من سطر الأوامر بدون واجهة رسومية.</summary>
static class TestHarness
{
    static Item SampleItem() => new()
    {
        Code = "1234567890",
        Name = "باراسيتامول 500 ملغ - 20 قرص",
        Price = 12.5,
        LabelCount = 3
    };

    static LabelTemplate SampleTemplate() => new() { Name = "38 × 25 مم", WidthMm = 38, HeightMm = 25 };

    static RenderContext SampleContext() => new() { StoreName = "صيدلية الشفاء", Currency = "ر.س" };

    /// <summary>
    /// يرسم لواصق تجريبية بكل أنواع الباركود المدعومة (مع حالة التدوير 180°) ثم يفك ترميز كل صورة
    /// للتحقق من بقائها قابلة للقراءة. الصورة المحفوظة هي حالة Code128 الأساسية، والنتائج كلها في الملف النصي
    /// وتنتهي بسطر match=True عند نجاح كل الحالات.
    /// </summary>
    public static void RenderSample(string pngPath)
    {
        var ctx = SampleContext();
        // رقم EAN13 برقم تحقق صحيح حتى يقبله المُرمِّز ويعيده القارئ كما هو
        var cases = new (string Name, LabelTemplate Template, string Code)[]
        {
            ("Code128", SampleTemplate(), "1234567890"),
            ("EAN13", new LabelTemplate { Name = "EAN13", WidthMm = 38, HeightMm = 25, BarcodeType = "EAN13" }, "6281001111115"),
            ("QR", new LabelTemplate { Name = "QR", WidthMm = 30, HeightMm = 30, BarcodeType = "QR" }, "1234567890"),
            ("Rotate180", new LabelTemplate { Name = "R180", WidthMm = 38, HeightMm = 25, Rotate180 = true }, "1234567890"),
        };

        var lines = new List<string>();
        bool all = true;
        foreach (var (name, template, code) in cases)
        {
            var item = SampleItem();
            item.Code = code;
            using var bmp = LabelRenderer.RenderPreview(item, template, ctx, 300);
            var decoded = BarcodeService.TryDecode(bmp);
            bool ok = decoded == code;
            all &= ok;
            lines.Add($"case={name} decoded={decoded ?? "NULL"} expected={code} ok={ok}");
            if (name == "Code128") bmp.Save(pngPath, ImageFormat.Png);
        }
        lines.Add($"match={all}");
        File.WriteAllText(pngPath + ".txt", string.Join("\r\n", lines));
    }

    /// <summary>يلتقط صورة لشاشة إضافة/تعديل صنف للتحقق من التصميم دون تشغيل تفاعلي.</summary>
    public static void CaptureItemForm(string pngPath, bool isNew)
    {
        var item = isNew ? null : new Item
        {
            Code = "6281001111111",
            Name = "بنادول اكسترا 24 قرص",
            Price = 15.75,
            LabelCount = 4,
            Notes = "يُحفظ في مكان جاف بعيداً عن متناول الأطفال."
        };
        Capture(pngPath, () => new Forms.ItemEditForm(item));
    }

    /// <summary>يلتقط صورة لشاشة الإعدادات للتحقق من التصميم دون تشغيل تفاعلي.</summary>
    public static void CaptureSettingsForm(string pngPath) =>
        Capture(pngPath, () => new Forms.SettingsForm());

    /// <summary>يلتقط صورة للشاشة الرئيسية (تُطبَّع إلى حجم ثابت لأنها تفتح مكبّرة).</summary>
    public static void CaptureMainForm(string pngPath) =>
        Capture(pngPath, () =>
        {
            var f = new Forms.MainForm();
            f.Load += (_, _) => { f.WindowState = FormWindowState.Normal; f.Size = new Size(1100, 700); };
            return f;
        });

    static void Capture(string pngPath, Func<Form> factory)
    {
        using var f = factory();
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(-32000, -32000);
        f.Show();
        Application.DoEvents();
        f.Refresh();
        Application.DoEvents();
        var bmp = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
        f.Close();
        bmp.Save(pngPath, ImageFormat.Png);
        File.WriteAllText(pngPath + ".txt", "OK");
    }

    /// <summary>يصدّر الأصناف الحالية إلى ملفي إكسل وCSV للتحقق من خدمة التصدير بلا واجهة.</summary>
    public static void ExportSample(string basePath)
    {
        var items = Data.ItemRepository.Search("");
        ExportService.ToXlsx(basePath + ".xlsx", items);
        ExportService.ToCsv(basePath + ".csv", items);
        File.WriteAllText(basePath + ".txt",
            $"exported={items.Count}\r\nxlsx={File.Exists(basePath + ".xlsx")}\r\ncsv={File.Exists(basePath + ".csv")}");
    }

    /// <summary>
    /// يطبع صنفين تجريبيين (لاصقان لكل صنف) مع لاصق فاصل فارغ بينهما إلى ملف عبر طابعة النظام
    /// الوهمية، ليغطي مسار الطباعة الكامل بما فيه الصفحات الفاصلة الفارغة. يكتب في الملف النصي
    /// عدد الصفحات المتوقع (يجب أن يكون 5: لاصقان + فاصل + لاصقان).
    /// </summary>
    public static void PrintSampleToPdf(string pdfPath)
    {
        if (File.Exists(pdfPath)) File.Delete(pdfPath);

        var template = SampleTemplate();
        template.SeparatorLabels = 1;

        var second = SampleItem();
        second.Code = "6281001111115";
        second.Name = "فيتامين سي 1000 ملغ - 30 قرص";

        var job = new PrintJob
        {
            Template = template,
            StoreName = "صيدلية الشفاء",
            Currency = "ر.س",
            PrinterName = "Microsoft Print to PDF",
            PrintToFilePath = pdfPath
        };
        job.Lines.Add(new PrintLine(SampleItem(), 2));
        job.Lines.Add(new PrintLine(second, 2));

        string result;
        try
        {
            int pages = PrintService.EstimatePages(job);
            PrintService.Print(job);
            // نظام الطباعة يكتب الملف بشكل غير متزامن بعد انتهاء الإرسال
            for (int i = 0; i < 40 && !File.Exists(pdfPath); i++) Thread.Sleep(500);
            result = File.Exists(pdfPath) ? $"PDF_CREATED expectedPages={pages}" : "PDF_MISSING";
        }
        catch (Exception ex)
        {
            result = "ERROR: " + ex.Message;
        }
        File.WriteAllText(pdfPath + ".txt", result);
    }
}
