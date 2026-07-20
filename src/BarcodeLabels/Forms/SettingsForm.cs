using System.Drawing.Printing;
using BarcodeLabels.Data;
using BarcodeLabels.Services;

namespace BarcodeLabels.Forms;

/// <summary>
/// شاشة الإعدادات بتصميم البطاقة الحديث: مقطعان («بيانات اللاصق» و«الطباعة»)،
/// تسميات فوق الحقول مع تلميحات باهتة، وحقول الإطار التفاعلي نفسها المستخدمة في شاشة الصنف.
/// </summary>
public class SettingsForm : Form
{
    readonly TextBox _store = new();
    readonly TextBox _currency = new();
    readonly ComboBox _printer = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox _barType = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public SettingsForm()
    {
        Ui.Rtlize(this);
        Text = "الإعدادات";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 782);

        // ---------- الترويسة ----------
        var title = new Label
        {
            Text = Text, AutoSize = true, Dock = DockStyle.Top, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold)
        };
        var subtitle = new Label
        {
            Text = "بيانات تظهر على اللاصق، وخيارات الطباعة والباركود الافتراضية.",
            AutoSize = true, Dock = DockStyle.Top, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 8.5f), Padding = new Padding(0, 6, 0, 0), Tag = "muted"
        };
        var titles = new Panel { Dock = DockStyle.Fill, Tag = "surface", BackColor = Ui.Surface };
        titles.Controls.Add(subtitle);
        titles.Controls.Add(title);
        var icon = new PictureBox
        {
            Image = Ui.Icon("\uE713", Ui.Primary, 30), SizeMode = PictureBoxSizeMode.CenterImage,
            Dock = DockStyle.Right, Width = 48, BackColor = Ui.Surface
        };
        var divider = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Line };
        var header = new Panel { Dock = DockStyle.Top, Height = 96, Tag = "surface", Padding = new Padding(20, 14, 20, 8) };
        header.Controls.Add(titles);
        header.Controls.Add(icon);
        header.Controls.Add(divider);

        // ---------- التذييل ----------
        var save = new RoundedButton { Text = "حفظ الإعدادات", Tone = RoundedButton.ToneKind.Primary, AutoSize = true };
        save.SetIcon("\uE74E");
        var close = new RoundedButton { Text = "إغلاق", Tone = RoundedButton.ToneKind.Secondary, DialogResult = DialogResult.Cancel, AutoSize = true };
        close.SetIcon("\uE711");
        var external = new RoundedButton { Text = "الربط الخارجي", Tone = RoundedButton.ToneKind.Secondary, Dock = DockStyle.Left, Width = 190, Margin = new Padding(0) };
        external.SetIcon("\uE74C");
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, Tag = "soft-primary", BackColor = Ui.PrimarySoft, WrapContents = false };
        actions.Controls.Add(save);
        actions.Controls.Add(close);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 72, Tag = "soft-primary", Padding = new Padding(16, 14, 16, 14) };
        footer.Controls.Add(actions);
        footer.Controls.Add(external);

        // ---------- الحقول (بشكلها القياسي المألوف) ----------
        var fieldMargin = new Padding(0, 2, 0, 6);
        _store.Font = new Font("Segoe UI", 10.5f);
        _store.PlaceholderText = "مثال: صيدلية الشفاء";
        _store.Dock = DockStyle.Fill;
        _store.Margin = fieldMargin;
        _store.TabIndex = 0;

        _currency.Font = new Font("Segoe UI", 10.5f);
        _currency.PlaceholderText = "مثال: ريال";
        _currency.Dock = DockStyle.Fill;
        _currency.Margin = fieldMargin;
        _currency.TabIndex = 1;

        _barType.Font = new Font("Segoe UI", 10.5f);
        _barType.Dock = DockStyle.Fill;
        _barType.Margin = fieldMargin;
        _barType.TabIndex = 2;

        _printer.Font = new Font("Segoe UI", 10.5f);
        _printer.Dock = DockStyle.Fill;
        _printer.Margin = fieldMargin;
        _printer.TabIndex = 3;

        // ---------- قسم النسخ الاحتياطي ----------
        var backupNow = new RoundedButton { Text = "نسخ احتياطي الآن", Tone = RoundedButton.ToneKind.Teal, AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
        backupNow.SetIcon("shield");
        var restoreBtn = new RoundedButton { Text = "استعادة نسخة...", Tone = RoundedButton.ToneKind.Secondary, AutoSize = true };
        restoreBtn.SetIcon("restore");
        var backupButtons = new FlowLayoutPanel
        {
            AutoSize = true, WrapContents = false, Tag = "surface", BackColor = Ui.Surface,
            Margin = new Padding(0, 4, 0, 0)
        };
        backupButtons.Controls.Add(backupNow);
        backupButtons.Controls.Add(restoreBtn);
        var backupHint = new Label
        {
            Text = $"تُحفظ نسخة تلقائياً كل يوم عند تشغيل البرنامج، ويُحتفظ بآخر {BackupService.MaxBackups} نسخ في مجلد backups بجانب البرنامج.",
            AutoSize = true, BackColor = Color.Transparent, Tag = "muted",
            Font = new Font("Segoe UI", 8f), Margin = new Padding(2, 4, 0, 2),
            // حد أقصى للعرض حتى يلتف النص داخل البطاقة بدل أن يُقص
            MaximumSize = new Size(520, 0)
        };
        backupNow.Click += (_, _) => BackupNow();
        restoreBtn.Click += (_, _) => RestoreBackup();

        var labelSection = Ui.SectionCaption("بيانات اللاصق");
        labelSection.Margin = new Padding(2, 2, 0, 2);
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Tag = "surface", BackColor = Ui.Surface, Padding = new Padding(4) };
        for (int i = 0; i < 13; i++) t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.Controls.Add(labelSection, 0, 0);
        t.Controls.Add(Ui.Caption("اسم المحل", required: false, out _, hint: "يظهر أعلى اللاصق"), 0, 1);
        t.Controls.Add(_store, 0, 2);
        t.Controls.Add(Ui.Caption("العملة", required: false, out _, hint: "تُطبع بعد السعر"), 0, 3);
        t.Controls.Add(_currency, 0, 4);
        t.Controls.Add(Ui.Caption("نوع الباركود الافتراضي", required: false, out _, hint: "يُطبَّق على القوالب الجديدة فقط"), 0, 5);
        t.Controls.Add(_barType, 0, 6);
        t.Controls.Add(Ui.SectionCaption("الطباعة"), 0, 7);
        t.Controls.Add(Ui.Caption("الطابعة الافتراضية", required: false, out _, hint: "تُقترح عند الطباعة ويمكن تغييرها كل مرة"), 0, 8);
        t.Controls.Add(_printer, 0, 9);
        t.Controls.Add(Ui.SectionCaption("النسخ الاحتياطي"), 0, 10);
        t.Controls.Add(backupHint, 0, 11);
        t.Controls.Add(backupButtons, 0, 12);

        var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(16, 14, 16, 14) };
        card.Controls.Add(t);

        Controls.Add(card);
        Controls.Add(footer);
        Controls.Add(header);

        // لون الفاصل يُضبط بعد اكتمال الشجرة حتى لا يعيد النمط العام كتابته
        divider.BackColor = Ui.Line;

        save.Click += Save;
        external.Click += (_, _) => { using var f = new ExternalDbForm(); f.ShowDialog(this); };
        AcceptButton = save;
        CancelButton = close;

        Load += (_, _) => LoadValues();
    }

    void LoadValues()
    {
        _store.Text = SettingsRepository.Get("StoreName");
        _currency.Text = SettingsRepository.Get("Currency");

        _printer.Items.Add("(طابعة النظام الافتراضية)");
        foreach (string p in PrinterSettings.InstalledPrinters) _printer.Items.Add(p);
        string saved = SettingsRepository.Get("DefaultPrinter");
        _printer.SelectedIndex = saved.Length > 0 && _printer.Items.Contains(saved)
            ? _printer.Items.IndexOf(saved)
            : 0;

        _barType.Items.AddRange(BarcodeService.Types);
        string bt = SettingsRepository.Get("DefaultBarcodeType", "Code128");
        _barType.SelectedIndex = Math.Max(0, Array.IndexOf(BarcodeService.Types, bt));
    }

    void Save(object? sender, EventArgs e)
    {
        SettingsRepository.Set("StoreName", _store.Text.Trim());
        SettingsRepository.Set("Currency", _currency.Text.Trim());
        SettingsRepository.Set("DefaultPrinter", _printer.SelectedIndex <= 0 ? "" : (string)_printer.SelectedItem!);
        SettingsRepository.Set("DefaultBarcodeType", _barType.SelectedItem as string ?? "Code128");
        Ui.Info(this, "تم حفظ الإعدادات.");
        DialogResult = DialogResult.OK;
        Close();
    }

    void BackupNow()
    {
        try
        {
            string path = BackupService.CreateBackup();
            BackupService.Prune();
            Ui.Info(this, "حُفظت نسخة احتياطية في:\n" + path);
        }
        catch (Exception ex)
        {
            Ui.Error(this, "فشل النسخ الاحتياطي:\n" + ex.Message);
        }
    }

    void RestoreBackup()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "اختيار نسخة احتياطية للاستعادة",
            Filter = "نسخة قاعدة بيانات (*.db)|*.db",
            InitialDirectory = Directory.Exists(BackupService.BackupDir)
                ? BackupService.BackupDir
                : AppContext.BaseDirectory
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (string.Equals(Path.GetFullPath(dlg.FileName), Path.GetFullPath(Db.DbPath), StringComparison.OrdinalIgnoreCase))
        {
            Ui.Error(this, "هذا هو ملف قاعدة البيانات الحالية نفسه — اختر نسخة من مجلد backups.");
            return;
        }
        var stamp = File.GetLastWriteTime(dlg.FileName);
        if (!Ui.Confirm(this,
                $"سيتم استبدال جميع البيانات الحالية (الأصناف والقوالب والإعدادات) بمحتوى النسخة:\n{Path.GetFileName(dlg.FileName)}\nبتاريخ {stamp:yyyy-MM-dd HH:mm}\n\nستُؤخذ نسخة أمان من الوضع الحالي قبل الاستعادة.\nهل تريد المتابعة؟",
                "تأكيد الاستعادة"))
            return;
        try
        {
            BackupService.Restore(dlg.FileName);
            Db.Initialize(); // ترقية مخطط النسخة المستعادة إن كانت من إصدار أقدم
            Ui.Info(this, "تمت الاستعادة بنجاح.");
            // إغلاق الشاشة حتى تُعاد قراءة كل القيم من القاعدة المستعادة
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Ui.Error(this, "فشلت الاستعادة:\n" + ex.Message);
        }
    }
}
