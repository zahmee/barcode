using BarcodeLabels.Data;
using Microsoft.Data.Sqlite;

namespace BarcodeLabels.Services;

/// <summary>
/// نسخ احتياطي لقاعدة البيانات في مجلد backups بجانب البرنامج:
/// نسخة تلقائية يومية عند التشغيل مع الاحتفاظ بآخر عشر نسخ، ونسخ يدوي واستعادة من شاشة الإعدادات.
/// النسخ والاستعادة عبر واجهة النسخ الاحتياطي في SQLite نفسها (لا نسخ ملفات مباشراً) لتفادي مشاكل القفل.
/// </summary>
public static class BackupService
{
    public const int MaxBackups = 10;

    public static string BackupDir => Path.Combine(AppContext.BaseDirectory, "backups");

    /// <summary>نسخة يومية عند بدء التشغيل — تُتخطى إن وُجدت نسخة بتاريخ اليوم. لا ترمي استثناء أبداً.</summary>
    public static void RunStartupBackup()
    {
        try
        {
            if (!File.Exists(Db.DbPath)) return;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (Directory.Exists(BackupDir) &&
                Directory.EnumerateFiles(BackupDir, $"barcode-{today}-*.db").Any())
                return;
            CreateBackup();
            Prune();
        }
        catch { /* فشل النسخ الاحتياطي يجب ألا يمنع تشغيل البرنامج */ }
    }

    /// <summary>ينشئ نسخة احتياطية فورية باسم مؤرّخ ويعيد مسارها.</summary>
    public static string CreateBackup()
    {
        Directory.CreateDirectory(BackupDir);
        string path = Path.Combine(BackupDir, $"barcode-{DateTime.Now:yyyy-MM-dd-HHmmss}.db");
        using var src = Db.Open();
        using var dst = new SqliteConnection($"Data Source={path}");
        dst.Open();
        src.BackupDatabase(dst);
        return path;
    }

    /// <summary>يحذف الأقدم بحيث لا يبقى أكثر من <see cref="MaxBackups"/> نسخة (الأسماء المؤرخة تُرتَّب زمنياً).</summary>
    public static void Prune()
    {
        if (!Directory.Exists(BackupDir)) return;
        foreach (var f in Directory.GetFiles(BackupDir, "barcode-*.db")
                     .OrderByDescending(f => f, StringComparer.Ordinal)
                     .Skip(MaxBackups))
        {
            try { File.Delete(f); } catch { /* ملف مقفول — يُشذَّب في مرة قادمة */ }
        }
    }

    public static int Count() =>
        Directory.Exists(BackupDir) ? Directory.GetFiles(BackupDir, "barcode-*.db").Length : 0;

    /// <summary>
    /// يستعيد نسخة فوق قاعدة البيانات الحالية بعد أخذ نسخة أمان من الوضع الحالي.
    /// على المستدعي تشغيل Db.Initialize بعدها لترقية مخطط نسخة قديمة عند الحاجة.
    /// </summary>
    public static void Restore(string backupPath)
    {
        CreateBackup();
        using var src = new SqliteConnection($"Data Source={backupPath};Mode=ReadOnly");
        src.Open();
        using var dst = Db.Open();
        src.BackupDatabase(dst);
    }
}
