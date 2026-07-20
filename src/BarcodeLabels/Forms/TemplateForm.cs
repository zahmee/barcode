using System.Drawing.Printing;
using BarcodeLabels.Data;
using BarcodeLabels.Models;
using BarcodeLabels.Services;

namespace BarcodeLabels.Forms;

public class TemplateForm : Form
{
    readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    readonly TextBox _name = new() { Width = 200 };
    readonly NumericUpDown _width = Num(10, 200, 1);
    readonly NumericUpDown _height = Num(5, 200, 1);
    readonly NumericUpDown _margin = Num(0, 20, 1);
    readonly NumericUpDown _gap = Num(0, 50, 1);
    readonly NumericUpDown _perRow = Num(1, 5, 0);
    readonly NumericUpDown _barHeight = Num(3, 100, 1);
    readonly NumericUpDown _barWidth = Num(50, 100, 0);
    readonly NumericUpDown _nameFont = Num(4, 30, 1);
    readonly NumericUpDown _priceFont = Num(4, 30, 1);
    readonly NumericUpDown _priceVFont = Num(4, 40, 1);
    readonly NumericUpDown _separator = Num(0, 20, 0);
    readonly NumericUpDown _storeVMargin = Num(0, 10, 1);
    readonly NumericUpDown _storeVRightMargin = Num(0, 10, 1);
    readonly NumericUpDown _priceVMargin = Num(0, 10, 1);
    readonly NumericUpDown _priceVLeftMargin = Num(0, 10, 1);
    readonly NumericUpDown _nameLines = Num(1, 3, 0);
    readonly NumericUpDown _storeFont = Num(4, 30, 1);
    readonly ComboBox _barType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    readonly ComboBox _nameAlign = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    readonly CheckBox _showStore = Chk("إظهار اسم المحل");
    readonly CheckBox _storeVertical = Chk("اسم المحل عمودي");
    readonly CheckBox _showName = Chk("إظهار اسم الصنف");
    readonly CheckBox _nameBold = Chk("اسم الصنف بخط عريض");
    readonly CheckBox _showPrice = Chk("إظهار السعر");
    readonly CheckBox _priceVertical = Chk("السعر عمودي على الجانب");
    readonly CheckBox _showCode = Chk("إظهار الرقم تحت الباركود");
    readonly CheckBox _rotate180 = Chk("تدوير اللاصق 180°");
    readonly PictureBox _preview = new()
    {
        Dock = DockStyle.Fill,
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };
    readonly Label _previewCaption = new()
    {
        Text = "معاينة القالب",
        Dock = DockStyle.Top,
        Height = 24,
        TextAlign = ContentAlignment.MiddleCenter
    };

    List<LabelTemplate> _all = new();
    LabelTemplate _current = new();
    bool _loading;
    bool _dirty;
    // فهرس القالب المحمّل حالياً في القائمة (-1 لقالب جديد غير محفوظ) لاستعادة التحديد عند رفض تجاهل التعديلات
    int _loadedIndex = -1;

    static readonly Item SampleItem = new()
    {
        Code = "1234567890",
        Name = "باراسيتامول 500 ملغ - 20 قرص",
        Price = 12.5
    };

    public TemplateForm()
    {
        Ui.Rtlize(this);
        Text = "قوالب اللاصق";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(950, 760);
        MinimumSize = new Size(880, 700);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 215));

        root.Controls.Add(BuildListPanel(), 0, 0);
        root.Controls.Add(BuildFieldsPanel(), 1, 0);

        var previewPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Tag = "soft-teal" };
        previewPanel.Controls.Add(_preview);
        previewPanel.Controls.Add(_previewCaption);
        root.Controls.Add(previewPanel, 0, 1);
        root.SetColumnSpan(previewPanel, 2);

        Controls.Add(root);
        Load += (_, _) => ReloadList(0);
        FormClosing += (_, e) => { if (!ConfirmDiscard()) e.Cancel = true; };
        WireChangeEvents();
    }

    static NumericUpDown Num(decimal min, decimal max, int decimals) => new()
    {
        Minimum = min,
        Maximum = max,
        DecimalPlaces = decimals,
        Increment = decimals > 0 ? 0.5m : 1m,
        Width = 90
    };

    static CheckBox Chk(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 3) };

    Control BuildListPanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 6, 0) };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 96, Padding = new Padding(6), Tag = "soft-primary" };
        var btnNew = new Button { Text = "جديد", Width = 90, Height = 32 };
        var btnCopy = new Button { Text = "نسخ", Width = 90, Height = 32 };
        var btnDelete = new Button { Text = "حذف", Width = 90, Height = 32 };
        Ui.ButtonIcon(btnCopy, "copy");
        Ui.ButtonIcon(btnNew, "\uE710");
        Ui.DangerButton(btnDelete);
        Ui.ButtonIcon(btnDelete, "\uE74D");
        btnNew.Click += (_, _) => NewTemplate();
        btnCopy.Click += (_, _) => DuplicateTemplate();
        btnDelete.Click += (_, _) => DeleteTemplate();
        buttons.Controls.Add(btnNew);
        buttons.Controls.Add(btnCopy);
        buttons.Controls.Add(btnDelete);

        _list.SelectedIndexChanged += (_, _) => LoadSelected();

        p.Controls.Add(_list);
        p.Controls.Add(buttons);
        return p;
    }

    Control BuildFieldsPanel()
    {
        var container = new Panel { Dock = DockStyle.Fill };

        // منطقة تمرير رأسية: الحقول في عمود واحد طويل تحت بعضها مع شريط تمرير جانبي عند الحاجة
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        var t = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(2, 2, 22, 8)
        };
        // عمود التسمية يتّسع تلقائياً لأعرض تسمية فلا تلتفّ لسطرين مهما اختلفت دقة الشاشة
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int row = 0;
        void AddField(string label, Control c)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 9, 6, 3) }, 0, row);
            c.Margin = new Padding(3, 6, 3, 3);
            t.Controls.Add(c, 1, row);
            row++;
        }
        void AddCheck(CheckBox c)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c.Margin = new Padding(3, 6, 3, 3);
            t.Controls.Add(c, 0, row);
            t.SetColumnSpan(c, 2);
            row++;
        }
        // تلميح رمادي في سطر مستقل يمتد على كامل العرض — لوصف الخيار دون إطالة نص الخانة نفسها
        void AddHint(string text)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = Ui.Muted,
                Font = new Font(Font.FontFamily, 8.5f),
                Margin = new Padding(22, 0, 3, 4)
            };
            t.Controls.Add(lbl, 0, row);
            t.SetColumnSpan(lbl, 2);
            row++;
        }
        void AddSection(string title)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label
            {
                Text = title,
                AutoSize = true,
                Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold),
                ForeColor = Ui.Primary,
                Margin = new Padding(3, row == 0 ? 0 : 16, 3, 4)
            };
            t.Controls.Add(lbl, 0, row);
            t.SetColumnSpan(lbl, 2);
            row++;
        }

        // كل الخصائص التابعة لعنصر معين (اسم المحل، اسم الصنف، السعر، الباركود) مجمّعة معاً بدل تفرّقها بالنموذج
        AddSection("عام");
        AddField("اسم القالب:", _name);
        AddField("نوع الباركود:", _barType);
        AddField("عرض اللاصق (مم):", _width);
        AddField("ارتفاع اللاصق (مم):", _height);
        AddField("الهامش الداخلي (مم):", _margin);
        AddField("عدد اللواصق في الصف:", _perRow);
        AddField("المسافة بين اللواصق (مم):", _gap);
        AddField("لواصق فارغة بين الأصناف:", _separator);
        AddCheck(_rotate180);
        AddHint("للطابعات الحرارية ذات التغذية المعكوسة.");

        AddSection("الباركود");
        AddField("ارتفاع الباركود (مم):", _barHeight);
        AddField("عرض الباركود (%):", _barWidth);
        AddCheck(_showCode);

        AddSection("اسم المحل");
        AddCheck(_showStore);
        AddField("حجم خط اسم المحل (نقطة):", _storeFont);
        AddCheck(_storeVertical);
        AddField("هامش اسم المحل العمودي (مم):", _storeVMargin);
        AddField("هامش اسم المحل من اليمين (مم):", _storeVRightMargin);

        AddSection("اسم الصنف");
        AddCheck(_showName);
        AddField("حجم خط الاسم (نقطة):", _nameFont);
        AddField("محاذاة اسم الصنف:", _nameAlign);
        AddField("عدد أسطر اسم الصنف:", _nameLines);
        AddCheck(_nameBold);

        AddSection("السعر");
        AddCheck(_showPrice);
        AddField("حجم خط السعر (نقطة):", _priceFont);
        AddCheck(_priceVertical);
        AddField("سمك خط السعر العمودي (نقطة):", _priceVFont);
        AddField("هامش السعر العمودي (مم):", _priceVMargin);
        AddField("هامش السعر من اليسار (مم):", _priceVLeftMargin);

        scroll.Controls.Add(t);

        var buttonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(6, 10, 6, 6),
            Tag = "soft-teal"
        };
        var btnSave = new Button { Text = "حفظ القالب", Width = 130, Height = 34 };
        var btnDefault = new Button { Text = "تعيين كافتراضي", Width = 130, Height = 34 };
        var btnTest = new Button { Text = "طباعة تجريبية", Width = 150, Height = 34 };
        Ui.ButtonIcon(btnTest, "");
        btnTest.Click += (_, _) => TestPrint();
        Ui.TealButton(btnSave);
        Ui.ButtonIcon(btnSave, "\uE74E");
        Ui.ButtonIcon(btnDefault, "\uE8D7");
        btnSave.Click += (_, _) => SaveTemplate();
        btnDefault.Click += (_, _) => SetDefault();
        buttonBar.Controls.Add(btnSave);
        buttonBar.Controls.Add(btnDefault);
        buttonBar.Controls.Add(btnTest);

        container.Controls.Add(scroll);
        container.Controls.Add(buttonBar);

        _barType.Items.AddRange(BarcodeService.Types);
        _nameAlign.Items.AddRange(new object[] { "يمين", "وسط", "يسار" });
        return container;
    }

    void WireChangeEvents()
    {
        _name.TextChanged += FieldChanged;
        foreach (var n in new[] { _width, _height, _margin, _gap, _perRow, _barHeight, _barWidth, _nameFont, _priceFont, _priceVFont, _separator, _storeVMargin, _storeVRightMargin, _priceVMargin, _priceVLeftMargin, _nameLines, _storeFont })
            n.ValueChanged += FieldChanged;
        _barType.SelectedIndexChanged += FieldChanged;
        _nameAlign.SelectedIndexChanged += FieldChanged;
        foreach (var c in new[] { _showStore, _storeVertical, _showName, _nameBold, _showPrice, _priceVertical, _showCode, _rotate180 })
            c.CheckedChanged += FieldChanged;
    }

    void FieldChanged(object? sender, EventArgs e)
    {
        if (_loading) return;
        _dirty = true;
        PushToCurrent();
        UpdatePreview();
    }

    /// <summary>يطلب تأكيداً قبل تجاهل تعديلات غير محفوظة. يعيد true عند السماح بالمتابعة.</summary>
    bool ConfirmDiscard()
    {
        if (!_dirty) return true;
        if (!Ui.Confirm(this, "توجد تعديلات غير محفوظة على القالب الحالي وستُفقد.\nهل تريد المتابعة بدون حفظ؟",
                "تعديلات غير محفوظة"))
            return false;
        _dirty = false;
        return true;
    }

    void ReloadList(long selectId)
    {
        _all = TemplateRepository.GetAll();
        _loading = true;
        _list.Items.Clear();
        foreach (var t in _all)
            _list.Items.Add(t.IsDefault ? t.Name + "  (افتراضي)" : t.Name);
        _loading = false;

        // إجبار LoadSelected على التحميل حتى لو بقي التحديد على نفس السطر (كما بعد الحفظ)
        _loadedIndex = int.MinValue;
        int idx = _all.FindIndex(t => t.Id == selectId);
        if (idx < 0 && _all.Count > 0) idx = 0;
        if (idx >= 0)
        {
            if (_list.SelectedIndex == idx) LoadSelected(); // تعيين نفس القيمة لا يطلق الحدث
            else _list.SelectedIndex = idx;
        }
        else NewTemplate();
    }

    void LoadSelected()
    {
        if (_loading) return;
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _all.Count || i == _loadedIndex) return;
        if (!ConfirmDiscard())
        {
            // إعادة التحديد للقالب المحمّل دون إطلاق تحميل جديد
            _loading = true;
            _list.SelectedIndex = _loadedIndex >= 0 && _loadedIndex < _all.Count ? _loadedIndex : -1;
            _loading = false;
            return;
        }
        _loadedIndex = i;
        _current = _all[i].Clone();
        PullToInputs();
        _dirty = false;
    }

    void PullToInputs()
    {
        _loading = true;
        _name.Text = _current.Name;
        _width.Value = Clamp(_width, (decimal)_current.WidthMm);
        _height.Value = Clamp(_height, (decimal)_current.HeightMm);
        _margin.Value = Clamp(_margin, (decimal)_current.MarginMm);
        _gap.Value = Clamp(_gap, (decimal)_current.GapMm);
        _perRow.Value = Clamp(_perRow, _current.LabelsPerRow);
        _barHeight.Value = Clamp(_barHeight, (decimal)_current.BarcodeHeightMm);
        _barWidth.Value = Clamp(_barWidth, (decimal)_current.BarcodeWidthPercent);
        _nameFont.Value = Clamp(_nameFont, (decimal)_current.NameFontPt);
        _priceFont.Value = Clamp(_priceFont, (decimal)_current.PriceFontPt);
        _priceVFont.Value = Clamp(_priceVFont, (decimal)_current.PriceVerticalFontPt);
        _separator.Value = Clamp(_separator, _current.SeparatorLabels);
        _storeVMargin.Value = Clamp(_storeVMargin, (decimal)_current.StoreNameVerticalMarginMm);
        _storeVRightMargin.Value = Clamp(_storeVRightMargin, (decimal)_current.StoreNameVerticalRightMarginMm);
        _priceVMargin.Value = Clamp(_priceVMargin, (decimal)_current.PriceVerticalMarginMm);
        _priceVLeftMargin.Value = Clamp(_priceVLeftMargin, (decimal)_current.PriceVerticalLeftMarginMm);
        _nameLines.Value = Clamp(_nameLines, _current.NameMaxLines);
        _storeFont.Value = Clamp(_storeFont, (decimal)_current.StoreNameFontPt);
        _barType.SelectedIndex = Math.Max(0, Array.IndexOf(BarcodeService.Types, _current.BarcodeType));
        _nameAlign.SelectedIndex = Math.Max(0, _nameAlign.Items.IndexOf(_current.NameAlignment));
        _showStore.Checked = _current.ShowStoreName;
        _storeVertical.Checked = _current.StoreNameVertical;
        _showName.Checked = _current.ShowName;
        _nameBold.Checked = _current.NameBold;
        _showPrice.Checked = _current.ShowPrice;
        _priceVertical.Checked = _current.PriceVertical;
        _showCode.Checked = _current.ShowCode;
        _rotate180.Checked = _current.Rotate180;
        _loading = false;
        UpdatePreview();
    }

    static decimal Clamp(NumericUpDown n, decimal v) => Math.Clamp(v, n.Minimum, n.Maximum);

    void PushToCurrent()
    {
        _current.Name = _name.Text;
        _current.WidthMm = (double)_width.Value;
        _current.HeightMm = (double)_height.Value;
        _current.MarginMm = (double)_margin.Value;
        _current.GapMm = (double)_gap.Value;
        _current.LabelsPerRow = (int)_perRow.Value;
        _current.BarcodeHeightMm = (double)_barHeight.Value;
        _current.BarcodeWidthPercent = (double)_barWidth.Value;
        _current.NameFontPt = (float)_nameFont.Value;
        _current.PriceFontPt = (float)_priceFont.Value;
        _current.PriceVerticalFontPt = (float)_priceVFont.Value;
        _current.SeparatorLabels = (int)_separator.Value;
        _current.StoreNameVerticalMarginMm = (double)_storeVMargin.Value;
        _current.StoreNameVerticalRightMarginMm = (double)_storeVRightMargin.Value;
        _current.PriceVerticalMarginMm = (double)_priceVMargin.Value;
        _current.PriceVerticalLeftMarginMm = (double)_priceVLeftMargin.Value;
        _current.NameMaxLines = (int)_nameLines.Value;
        _current.StoreNameFontPt = (float)_storeFont.Value;
        _current.BarcodeType = _barType.SelectedItem as string ?? "Code128";
        _current.NameAlignment = _nameAlign.SelectedItem as string ?? "وسط";
        _current.ShowStoreName = _showStore.Checked;
        _current.StoreNameVertical = _storeVertical.Checked;
        _current.ShowName = _showName.Checked;
        _current.NameBold = _nameBold.Checked;
        _current.ShowPrice = _showPrice.Checked;
        _current.PriceVertical = _priceVertical.Checked;
        _current.ShowCode = _showCode.Checked;
        _current.Rotate180 = _rotate180.Checked;
    }

    void UpdatePreview()
    {
        var ctx = new RenderContext
        {
            StoreName = SettingsRepository.Get("StoreName") is { Length: > 0 } s ? s : "اسم المحل",
            Currency = SettingsRepository.Get("Currency")
        };
        var old = _preview.Image;
        try { _preview.Image = LabelRenderer.RenderPreview(SampleItem, _current, ctx, 300); }
        catch { _preview.Image = null; }
        old?.Dispose();
        _previewCaption.Text = $"معاينة القالب — {_current.WidthMm:0.#} × {_current.HeightMm:0.#} مم";
    }

    void NewTemplate()
    {
        if (!ConfirmDiscard()) return;
        _current = new LabelTemplate
        {
            Name = "قالب جديد",
            BarcodeType = SettingsRepository.Get("DefaultBarcodeType", "Code128")
        };
        _loading = true;
        _list.SelectedIndex = -1;
        _loading = false;
        _loadedIndex = -1;
        PullToInputs();
        _dirty = false;
    }

    void SaveTemplate()
    {
        PushToCurrent();
        if (_current.Name.Trim().Length == 0)
        {
            Ui.Error(this, "اكتب اسماً للقالب.");
            return;
        }
        TemplateRepository.Save(_current);
        _dirty = false;
        ReloadList(_current.Id);
        Ui.Info(this, "تم حفظ القالب.");
    }

    void DuplicateTemplate()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _all.Count) { Ui.Info(this, "اختر قالباً من القائمة أولاً."); return; }
        if (!ConfirmDiscard()) return;
        var copy = _all[i].Clone();
        copy.Id = 0;
        copy.IsDefault = false;
        copy.Name = UniqueName("نسخة من " + copy.Name);
        TemplateRepository.Save(copy);
        ReloadList(copy.Id);
    }

    string UniqueName(string baseName)
    {
        var names = _all.Select(t => t.Name).ToHashSet();
        if (!names.Contains(baseName)) return baseName;
        int k = 2;
        while (names.Contains($"{baseName} ({k})")) k++;
        return $"{baseName} ({k})";
    }

    void DeleteTemplate()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _all.Count) { Ui.Info(this, "اختر قالباً من القائمة أولاً."); return; }
        if (_all.Count <= 1) { Ui.Error(this, "لا يمكن حذف آخر قالب."); return; }
        if (!Ui.Confirm(this, $"سيتم حذف القالب: {_all[i].Name}")) return;
        bool wasDefault = _all[i].IsDefault;
        TemplateRepository.Delete(_all[i].Id);
        // إن حُذف القالب الافتراضي يُعيَّن أول المتبقين افتراضياً حتى لا تبقى القائمة بلا افتراضي
        if (wasDefault && TemplateRepository.GetAll().FirstOrDefault() is { } first)
            TemplateRepository.SetDefault(first.Id);
        _dirty = false;
        ReloadList(0);
    }

    void SetDefault()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _all.Count)
        {
            Ui.Info(this, "احفظ القالب واختره من القائمة أولاً.");
            return;
        }
        if (!ConfirmDiscard()) return;
        TemplateRepository.SetDefault(_all[i].Id);
        ReloadList(_all[i].Id);
    }

    /// <summary>يطبع لاصقاً تجريبياً واحداً بالإعدادات الحالية (حتى غير المحفوظة) للتحقق على الطابعة الفعلية.</summary>
    void TestPrint()
    {
        PushToCurrent();
        string printer = SettingsRepository.Get("DefaultPrinter");
        if (printer.Length == 0 || !PrinterSettings.InstalledPrinters.Cast<string>().Contains(printer))
            printer = new PrinterSettings().PrinterName;
        if (string.IsNullOrWhiteSpace(printer))
        {
            Ui.Error(this, "لا توجد طابعة متاحة على هذا الجهاز.");
            return;
        }
        if (!Ui.Confirm(this,
                $"سيُطبع لاصق تجريبي واحد بالإعدادات الحالية على الطابعة:\n{printer}\nهل تريد المتابعة؟",
                "طباعة تجريبية"))
            return;

        var job = new PrintJob
        {
            Template = _current,
            StoreName = SettingsRepository.Get("StoreName"),
            Currency = SettingsRepository.Get("Currency"),
            PrinterName = printer
        };
        job.Lines.Add(new PrintLine(SampleItem, 1));
        try
        {
            PrintService.Print(job);
            Ui.Info(this, "أُرسل اللاصق التجريبي إلى الطابعة.");
        }
        catch (Exception ex)
        {
            Ui.Error(this, "فشلت الطباعة التجريبية:\n" + ex.Message);
        }
    }
}
