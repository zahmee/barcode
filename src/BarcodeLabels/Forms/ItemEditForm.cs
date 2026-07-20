using BarcodeLabels.Data;
using BarcodeLabels.Models;
using BarcodeLabels.Services;
using ZXing;

namespace BarcodeLabels.Forms;

/// <summary>
/// شاشة إضافة/تعديل صنف بتصميم بطاقة حديث: تسميات فوق الحقول مع نجمة للإجباري،
/// إطارات تتفاعل مع التركيز والخطأ، تحقق فوري برسائل داخلية (بدون نوافذ منبثقة)،
/// ومعاينة حية للباركود أثناء كتابة رقم الصنف.
/// </summary>
public class ItemEditForm : Form
{
    readonly Item _item;
    readonly bool _isNew;
    bool _saveAttempted;

    readonly TextBox _code = new();
    readonly TextBox _name = new();
    readonly NumericUpDown _price = new() { DecimalPlaces = 2, Maximum = 100_000_000, ThousandsSeparator = true };
    readonly NumericUpDown _count = new() { Minimum = 0, Maximum = 100_000 };
    readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };

    readonly InputField _codeField;
    readonly InputField _nameField;
    readonly InputField _priceField;
    readonly InputField _countField;
    readonly InputField _notesField;
    readonly Label _errorBar;
    readonly PictureBox _preview;
    readonly Label _previewHint;

    public ItemEditForm(Item? item) : this(item, null) { }

    /// <summary>عند إنشاء صنف جديد يمكن تمرير رقم أو اسم مبدئي (من الرمز الممسوح في البحث مثلاً).</summary>
    public ItemEditForm(Item? item, string? presetCode, string? presetName = null)
    {
        _isNew = item == null;
        _item = item ?? new Item();
        string currency = SettingsRepository.Get("Currency", "ريال");

        Ui.Rtlize(this);
        Text = _isNew ? "إضافة صنف جديد" : "تعديل صنف";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(660, 680);

        // ---------- الترويسة ----------
        var title = new Label
        {
            Text = Text, AutoSize = true, Dock = DockStyle.Top, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold)
        };
        var subtitle = new Label
        {
            Text = "أدخل بيانات الصنف كما ستظهر على اللاصق. الحقول المعلّمة بنجمة (*) إجبارية.",
            AutoSize = true, Dock = DockStyle.Top, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 8.5f), Padding = new Padding(0, 6, 0, 0), Tag = "muted"
        };
        var titles = new Panel { Dock = DockStyle.Fill, Tag = "surface", BackColor = Ui.Surface };
        titles.Controls.Add(subtitle);
        titles.Controls.Add(title);
        var icon = new PictureBox
        {
            Image = Ui.Icon("\uE8EC", Ui.Primary, 30), SizeMode = PictureBoxSizeMode.CenterImage,
            Dock = DockStyle.Right, Width = 48, BackColor = Ui.Surface
        };
        var divider = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Line };
        var header = new Panel { Dock = DockStyle.Top, Height = 96, Tag = "surface", Padding = new Padding(20, 14, 20, 8) };
        header.Controls.Add(titles);
        header.Controls.Add(icon);
        header.Controls.Add(divider);

        // ---------- التذييل ----------
        var ok = new RoundedButton { Text = "حفظ الصنف", Tone = RoundedButton.ToneKind.Primary, AutoSize = true };
        ok.SetIcon("\uE74E");
        var cancel = new RoundedButton { Text = "إلغاء", Tone = RoundedButton.ToneKind.Secondary, DialogResult = DialogResult.Cancel, AutoSize = true };
        cancel.SetIcon("\uE711");
        var hint = new Label
        {
            Text = "Enter للحفظ   ·   Esc للإلغاء", AutoSize = true, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 8f), Margin = new Padding(14, 15, 0, 0), Tag = "muted"
        };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Tag = "soft-primary", BackColor = Ui.PrimarySoft, WrapContents = false };
        flow.Controls.Add(ok);
        flow.Controls.Add(cancel);
        flow.Controls.Add(hint);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 72, Tag = "soft-primary", Padding = new Padding(16, 14, 16, 14) };
        footer.Controls.Add(flow);

        // ---------- شريط الخطأ (يظهر عند الحاجة فوق التذييل) ----------
        _errorBar = new Label
        {
            Dock = DockStyle.Bottom, Height = 0, Visible = false,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            BackColor = Color.FromArgb(253, 239, 240),
            Padding = new Padding(18, 0, 18, 0), Tag = "danger-text"
        };

        // ---------- الحقول ----------
        _code.Font = new Font("Consolas", 12f);
        _code.RightToLeft = RightToLeft.No;
        _code.PlaceholderText = "مثال: 6281001234567";
        _codeField = new InputField(_code) { Dock = DockStyle.Top, Height = 46, TabIndex = 0 };

        _name.Font = new Font("Segoe UI", 10.5f);
        _name.PlaceholderText = "اسم الصنف كما سيُطبع على اللاصق";
        _nameField = new InputField(_name) { Dock = DockStyle.Top, Height = 46, TabIndex = 1 };

        _price.Font = new Font("Segoe UI", 11f);
        _priceField = new InputField(_price) { Dock = DockStyle.Top, Height = 46, TabIndex = 2, Margin = new Padding(0, 6, 0, 0) };

        _count.Font = new Font("Segoe UI", 11f);
        _countField = new InputField(_count) { Dock = DockStyle.Top, Height = 46, TabIndex = 3, Margin = new Padding(0, 6, 0, 0) };

        _notes.Font = new Font("Segoe UI", 9.5f);
        _notes.PlaceholderText = "اختياري — لا يظهر على اللاصق";
        _notesField = new InputField(_notes) { Dock = DockStyle.Fill, TabIndex = 4 };

        // معاينة الباركود الحية (يسار كتلة الرقم)
        _preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
        _previewHint = new Label
        {
            Dock = DockStyle.Bottom, Height = 18, Text = "معاينة الباركود",
            TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8f),
            BackColor = Color.Transparent, Tag = "muted"
        };
        var previewBox = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(12, 6, 0, 2), Padding = new Padding(10, 8, 10, 4) };
        previewBox.Controls.Add(_preview);
        previewBox.Controls.Add(_previewHint);

        var codeFieldHost = new Panel { Dock = DockStyle.Fill, Tag = "surface", BackColor = Ui.Surface, Padding = new Padding(0, 6, 0, 0) };
        codeFieldHost.Controls.Add(_codeField);
        var codeStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Tag = "surface", BackColor = Ui.Surface };
        codeStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        codeStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        codeStack.Controls.Add(Ui.Caption("رقم الصنف (الباركود)", required: true, out _), 0, 0);
        codeStack.Controls.Add(codeFieldHost, 0, 1);
        var codeBlock = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, Height = 108, Tag = "surface", BackColor = Ui.Surface };
        codeBlock.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        codeBlock.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        codeBlock.Controls.Add(codeStack, 0, 0);
        codeBlock.Controls.Add(previewBox, 1, 0);

        // السعر وعدد اللواصق في صف واحد
        var priceStack = Stack(Ui.Caption($"السعر ({currency})", required: false, out _), _priceField);
        priceStack.Margin = new Padding(12, 0, 0, 0);
        var priceCount = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, Height = 86, Tag = "surface", BackColor = Ui.Surface };
        priceCount.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        priceCount.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        priceCount.Controls.Add(priceStack, 0, 0);
        priceCount.Controls.Add(Stack(Ui.Caption("عدد اللواصق", required: false, out _), _countField), 1, 0);

        // ---------- تجميع البطاقة ----------
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Tag = "surface", BackColor = Ui.Surface, Padding = new Padding(4) };
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // الرقم + المعاينة
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // تسمية الاسم
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // حقل الاسم
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // السعر + العدد
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // تسمية الملاحظات
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // الملاحظات
        t.Controls.Add(codeBlock, 0, 0);
        t.Controls.Add(Ui.Caption("اسم الصنف", required: true, out _), 0, 1);
        t.Controls.Add(_nameField, 0, 2);
        t.Controls.Add(priceCount, 0, 3);
        t.Controls.Add(Ui.Caption("ملاحظات", required: false, out _), 0, 4);
        t.Controls.Add(_notesField, 0, 5);

        var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(16, 14, 16, 14) };
        card.Controls.Add(t);

        Controls.Add(card);
        Controls.Add(_errorBar);
        Controls.Add(footer);
        Controls.Add(header);

        // لون الفاصل يُضبط بعد اكتمال الشجرة حتى لا يعيد النمط العام كتابته
        divider.BackColor = Ui.Line;

        // ---------- الأحداث والقيم الأولية ----------
        _code.TextChanged += (_, _) => { UpdatePreview(); ValidateLive(); };
        _name.TextChanged += (_, _) => ValidateLive();
        ok.Click += Save;
        AcceptButton = ok;
        CancelButton = cancel;

        _code.Text = _item.Code;
        _name.Text = _item.Name;
        _price.Value = (decimal)Math.Clamp(_item.Price, 0, 100_000_000);
        _count.Value = Math.Clamp(_item.LabelCount, 0, 100_000);
        _notes.Text = _item.Notes ?? "";
        if (_isNew)
        {
            if (presetCode is { Length: > 0 }) _code.Text = presetCode;
            if (presetName is { Length: > 0 }) _name.Text = presetName;
        }

        UpdatePreview();
        ValidateLive();
    }

    /// <summary>يكدّس تسمية فوق حقل داخل خلية جدول.</summary>
    static Panel Stack(Control caption, Control field)
    {
        var p = new Panel { Dock = DockStyle.Fill, Tag = "surface", BackColor = Ui.Surface };
        field.Dock = DockStyle.Top;
        caption.Dock = DockStyle.Top;
        p.Controls.Add(field);
        p.Controls.Add(caption);
        return p;
    }

    /// <summary>يعيد رسم الباركود مباشرة أثناء كتابة الرقم، أو يعرض حالة الخطأ/الفراغ.</summary>
    void UpdatePreview()
    {
        var old = _preview.Image;
        _preview.Image = null;
        old?.Dispose();

        string code = _code.Text.Trim();
        if (code.Length == 0)
        {
            _previewHint.Text = "معاينة الباركود";
            return;
        }
        if (code.Any(c => c < 32 || c > 126))
        {
            _previewHint.Text = "الرقم غير صالح للباركود";
            return;
        }
        try
        {
            _preview.Image = BarcodeService.Render(code, BarcodeFormat.CODE_128, 400, 64);
            _previewHint.Text = "Code128";
        }
        catch
        {
            _previewHint.Text = "تعذّر توليد الباركود";
        }
    }

    string? CodeError(bool forSave)
    {
        string code = _code.Text.Trim();
        if (code.Length == 0)
            return forSave ? "رقم الصنف حقل إجباري." : null;
        if (code.Any(c => c < 32 || c > 126))
            return "رقم الصنف يجب أن يحتوي أرقاماً أو حروفاً لاتينية فقط حتى يمكن توليد الباركود.";
        if (ItemRepository.CodeExists(code, _item.Id))
            return "رقم الصنف مستخدم لصنف آخر.";
        return null;
    }

    string? NameError(bool forSave) =>
        _name.Text.Trim().Length == 0 && forSave ? "اسم الصنف حقل إجباري." : null;

    void ValidateLive() => ApplyErrors(CodeError(_saveAttempted), NameError(_saveAttempted));

    void ApplyErrors(string? codeErr, string? nameErr)
    {
        _codeField.SetError(codeErr != null);
        _nameField.SetError(nameErr != null);
        string? msg = codeErr ?? nameErr;
        _errorBar.Visible = msg != null;
        _errorBar.Height = msg != null ? 30 : 0;
        _errorBar.Text = msg ?? "";
    }

    void Save(object? sender, EventArgs e)
    {
        _saveAttempted = true;
        string? codeErr = CodeError(true);
        string? nameErr = NameError(true);
        ApplyErrors(codeErr, nameErr);
        if (codeErr != null) { _code.Focus(); _code.SelectAll(); return; }
        if (nameErr != null) { _name.Focus(); return; }

        _item.Code = _code.Text.Trim();
        _item.Name = _name.Text.Trim();
        _item.Price = (double)_price.Value;
        _item.LabelCount = (int)_count.Value;
        _item.Notes = _notes.Text.Trim();

        if (_isNew) ItemRepository.Insert(_item);
        else ItemRepository.Update(_item);

        DialogResult = DialogResult.OK;
        Close();
    }
}
