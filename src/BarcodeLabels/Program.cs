using System.Text;
using BarcodeLabels.Data;

namespace BarcodeLabels;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        ApplicationConfiguration.Initialize();
        Db.Initialize();

        // أوامر الفحص الذاتي من سطر الأوامر (بدون واجهة)
        if (args.Length >= 2 && args[0] == "--testrender") { TestHarness.RenderSample(args[1]); return; }
        if (args.Length >= 2 && args[0] == "--testform") { TestHarness.CaptureItemForm(args[1], args.Length >= 3 && args[2] == "new"); return; }
        if (args.Length >= 2 && args[0] == "--testsettings") { TestHarness.CaptureSettingsForm(args[1]); return; }
        if (args.Length >= 2 && args[0] == "--testmain") { TestHarness.CaptureMainForm(args[1]); return; }
        if (args.Length >= 2 && args[0] == "--testprint") { TestHarness.PrintSampleToPdf(args[1]); return; }
        if (args.Length >= 2 && args[0] == "--testexport") { TestHarness.ExportSample(args[1]); return; }

        // نسخة احتياطية يومية عند تشغيل الواجهة فقط (لا عند أوامر الفحص أعلاه)
        Services.BackupService.RunStartupBackup();

        Application.ThreadException += (_, e) => Forms.Ui.Error(null, e.Exception.Message);
        Application.Run(new Forms.MainForm());
    }
}
