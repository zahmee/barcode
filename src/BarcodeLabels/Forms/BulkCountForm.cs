namespace BarcodeLabels.Forms;

/// <summary>
/// نافذة ضبط عدد اللواصق لعدة أصناف دفعة واحدة: إمّا الأصناف المحددة في الجدول
/// أو كل الأصناف الظاهرة (نتيجة البحث الحالية). القيمة صفر تُستخدم لتصفير الأعداد بعد جولة طباعة.
/// </summary>
public class BulkCountForm : Form
{
    readonly RadioButton _selectedRadio;
    readonly RadioButton _allRadio;
    readonly NumericUpDown _count = new() { Minimum = 0, Maximum = 100_000 };

    /// <summary>true عندما يختار المستخدم تطبيق العدد على كل الأصناف الظاهرة.</summary>
    public bool ApplyToAll => _allRadio.Checked;

    public int CountValue => (int)_count.Value;

    public BulkCountForm(int selectedCount, int shownCount)
    {
        Ui.Rtlize(this);
        Text = "ضبط عدد اللواصق";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 372);

        // ---------- الترويسة ----------
        var title = new Label
        {
            Text = Text, AutoSize = true, Dock = DockStyle.Top, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold)
        };
        var subtitle = new Label
        {
            Text = "يطبَّق العدد نفسه على مجموعة أصناف دفعة واحدة.",
            AutoSize = true, Dock = DockStyle.Top, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 8.5f), Padding = new Padding(0, 6, 0, 0), Tag = "muted"
        };
        var titles = new Panel { Dock = DockStyle.Fill, Tag = "surface", BackColor = Ui.Surface };
        titles.Controls.Add(subtitle);
        titles.Controls.Add(title);
        var icon = new PictureBox
        {
            Image = Ui.Icon("hash", Ui.Primary, 30), SizeMode = PictureBoxSizeMode.CenterImage,
            Dock = DockStyle.Right, Width = 48, BackColor = Ui.Surface
        };
        var divider = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Ui.Line };
        var header = new Panel { Dock = DockStyle.Top, Height = 88, Tag = "surface", Padding = new Padding(20, 14, 20, 8) };
        header.Controls.Add(titles);
        header.Controls.Add(icon);
        header.Controls.Add(divider);

        // ---------- التذييل ----------
        var ok = new RoundedButton { Text = "تطبيق", Tone = RoundedButton.ToneKind.Primary, AutoSize = true, DialogResult = DialogResult.OK };
        ok.SetIcon("");
        var cancel = new RoundedButton { Text = "إلغاء", Tone = RoundedButton.ToneKind.Secondary, DialogResult = DialogResult.Cancel, AutoSize = true };
        cancel.SetIcon("");
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Tag = "soft-primary", BackColor = Ui.PrimarySoft, WrapContents = false };
        flow.Controls.Add(ok);
        flow.Controls.Add(cancel);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 72, Tag = "soft-primary", Padding = new Padding(16, 14, 16, 14) };
        footer.Controls.Add(flow);

        // ---------- الحقول ----------
        _selectedRadio = new RadioButton
        {
            Text = $"الأصناف المحددة في الجدول ({selectedCount})",
            AutoSize = true, Margin = new Padding(2, 4, 2, 0),
            Enabled = selectedCount > 0
        };
        _allRadio = new RadioButton
        {
            Text = $"كل الأصناف الظاهرة ({shownCount})",
            AutoSize = true, Margin = new Padding(2, 4, 2, 0)
        };
        (selectedCount > 0 ? _selectedRadio : _allRadio).Checked = true;

        _count.Font = new Font("Segoe UI", 11f);
        var countField = new InputField(_count) { Dock = DockStyle.Top, Height = 46 };

        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Tag = "surface", BackColor = Ui.Surface, Padding = new Padding(4) };
        for (int i = 0; i < 5; i++) t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.Controls.Add(Ui.Caption("تطبيق على", required: false, out _), 0, 0);
        t.Controls.Add(_selectedRadio, 0, 1);
        t.Controls.Add(_allRadio, 0, 2);
        t.Controls.Add(Ui.Caption("عدد اللواصق", required: false, out _, hint: "صفر لتصفير الأعداد"), 0, 3);
        t.Controls.Add(countField, 0, 4);

        var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(16, 14, 16, 14) };
        card.Controls.Add(t);

        Controls.Add(card);
        Controls.Add(footer);
        Controls.Add(header);
        divider.BackColor = Ui.Line;

        AcceptButton = ok;
        CancelButton = cancel;
    }
}
