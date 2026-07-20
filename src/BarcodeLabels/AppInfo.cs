using System.Reflection;

namespace BarcodeLabels;

/// <summary>معلومات الإصدار المعروضة في الشريط السفلي للشاشة الرئيسية.</summary>
static class AppInfo
{
    /// <summary>رقم الإصدار من بيانات التجميع (عنصر Version في ملف المشروع).</summary>
    public static string Version
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v is null ? "1.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    /// <summary>تاريخ بناء الملف التنفيذي الحالي — أي تاريخ النشر للنسخة المثبتة.</summary>
    public static string BuildDate
    {
        get
        {
            try
            {
                // موقع التجميع الفعلي (dll) عند التشغيل العادي؛ وفي النشر بملف واحد يكون فارغاً
                // فنرجع إلى مسار العملية (الملف التنفيذي المنشور نفسه)
                string path = Assembly.GetExecutingAssembly().Location;
                if (path.Length == 0 || !File.Exists(path))
                    path = Environment.ProcessPath ?? Application.ExecutablePath;
                return File.GetLastWriteTime(path).ToString("yyyy-MM-dd");
            }
            catch { return ""; }
        }
    }

    /// <summary>
    /// نص جاهز للعرض: «الإصدار 1.0.0 · 2026-07-18».
    /// الأرقام ملفوفة بعلامة LRM (‏) حتى لا يقلب مُصيِّر النص العربي في GDI ترتيب مجموعاتها.
    /// </summary>
    public static string VersionText =>
        BuildDate.Length > 0 ? $"الإصدار ‎{Version}‎   ·   ‎{BuildDate}‎" : $"الإصدار ‎{Version}‎";
}
