using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace BarcodeLabels.Forms;

public static class Ui
{
    public static readonly Color Canvas = Color.FromArgb(244, 247, 251);
    public static readonly Color Surface = Color.FromArgb(252, 253, 255);
    public static readonly Color SurfaceAlt = Color.FromArgb(235, 240, 248);
    public static readonly Color Ink = Color.FromArgb(28, 39, 59);
    public static readonly Color Muted = Color.FromArgb(99, 113, 132);
    public static readonly Color Line = Color.FromArgb(209, 219, 232);
    public static readonly Color LineStrong = Color.FromArgb(146, 161, 184);
    public static readonly Color Primary = Color.FromArgb(48, 82, 145);
    public static readonly Color PrimaryHover = Color.FromArgb(37, 68, 124);
    public static readonly Color PrimarySoft = Color.FromArgb(230, 237, 249);
    public static readonly Color Teal = Color.FromArgb(22, 118, 132);
    public static readonly Color TealHover = Color.FromArgb(16, 94, 106);
    public static readonly Color TealSoft = Color.FromArgb(224, 243, 245);
    public static readonly Color Success = Color.FromArgb(29, 123, 91);
    public static readonly Color SuccessHover = Color.FromArgb(22, 96, 71);
    public static readonly Color Danger = Color.FromArgb(184, 57, 65);

    const MessageBoxOptions Rtl = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;
    static bool _rendererInstalled;
    static System.Drawing.Icon? _appIcon;
    static bool _appIconLoaded;

    static System.Drawing.Icon? AppIcon()
    {
        if (!_appIconLoaded)
        {
            _appIconLoaded = true;
            try { _appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { _appIcon = null; }
        }
        return _appIcon;
    }

    public static void Info(IWin32Window? owner, string text, string title = "تنبيه") =>
        MessageBox.Show(owner, text, title, MessageBoxButtons.OK, MessageBoxIcon.Information,
            MessageBoxDefaultButton.Button1, Rtl);

    public static void Error(IWin32Window? owner, string text, string title = "خطأ") =>
        MessageBox.Show(owner, text, title, MessageBoxButtons.OK, MessageBoxIcon.Error,
            MessageBoxDefaultButton.Button1, Rtl);

    public static bool Confirm(IWin32Window? owner, string text, string title = "تأكيد") =>
        MessageBox.Show(owner, text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2, Rtl) == DialogResult.Yes;

    public static void Rtlize(Form f)
    {
        f.RightToLeft = RightToLeft.Yes;
        f.RightToLeftLayout = true;
        f.Font = new Font("Segoe UI", 9.5f);
        f.AutoScaleMode = AutoScaleMode.Dpi;
        f.BackColor = Canvas;
        f.ForeColor = Ink;
        if (AppIcon() is { } icon) f.Icon = icon;
        f.ControlAdded += (_, e) => { if (e.Control != null) Theme(e.Control); };
        Theme(f);
        if (!_rendererInstalled)
        {
            ToolStripManager.Renderer = new ThemedToolStripRenderer();
            _rendererInstalled = true;
        }
    }

    public static void Theme(Control control)
    {
        string? surfaceTag = control.Tag as string;
        if (surfaceTag == "brand-surface")
            control.BackColor = Primary;
        else if (surfaceTag == "surface")
            control.BackColor = Surface;
        else if (surfaceTag == "soft-primary")
            control.BackColor = PrimarySoft;
        else if (surfaceTag == "soft-teal")
            control.BackColor = TealSoft;
        control.ForeColor = surfaceTag switch
        {
            "on-primary" => Color.FromArgb(245, 248, 255),
            "muted" => Muted,
            "danger-text" => Danger,
            "section" => Primary,
            _ => Ink
        };
        switch (control)
        {
            case TextBoxBase textBox:
                textBox.BackColor = Surface;
                break;
            case ComboBox combo:
                combo.BackColor = Surface;
                combo.FlatStyle = FlatStyle.Standard;
                break;
            case NumericUpDown numeric:
                numeric.BackColor = Surface;
                break;
            case DataGridView:
                break;
            case GroupBox group:
                group.BackColor = Canvas;
                group.ForeColor = Primary;
                break;
            case TabControl tabs:
                tabs.BackColor = Canvas;
                break;
            case StatusStrip status:
                status.BackColor = SurfaceAlt;
                status.ForeColor = Muted;
                status.SizingGrip = false;
                break;
            case ToolStrip strip:
                strip.BackColor = Surface;
                strip.ForeColor = Ink;
                strip.Renderer = new ThemedToolStripRenderer();
                strip.ImageScalingSize = new Size(18, 18);
                break;
            case RoundedButton:
                // زر مرسوم ذاتياً بالكامل — لا تطبق عليه أنماط الزر القياسي
                break;
            case Button button:
                ApplyButtonTone(button);
                break;
            case Panel panel:
                if (panel.Tag is not "brand-surface" and not "surface" and not "soft-primary" and not "soft-teal")
                    panel.BackColor = Canvas;
                break;
        }

        if (control is ContainerControl || control.HasChildren)
            control.ControlAdded += (_, e) => { if (e.Control != null) Theme(e.Control); };
        foreach (Control child in control.Controls)
            Theme(child);
    }

    public static void PrimaryButton(Button button)
    {
        button.Tag = "primary";
        AccentButton(button, Primary, PrimaryHover);
    }

    public static void TealButton(Button button)
    {
        button.Tag = "teal";
        AccentButton(button, Teal, TealHover);
    }

    public static void SuccessButton(Button button)
    {
        button.Tag = "success";
        AccentButton(button, Success, SuccessHover);
    }

    public static void DangerButton(Button button)
    {
        button.Tag = "danger";
        AccentButton(button, Danger, Color.FromArgb(151, 42, 49));
    }

    static void ApplyButtonTone(Button button)
    {
        switch (button.Tag as string)
        {
            case "primary": AccentButton(button, Primary, PrimaryHover); break;
            case "teal": AccentButton(button, Teal, TealHover); break;
            case "success": AccentButton(button, Success, SuccessHover); break;
            case "danger": AccentButton(button, Danger, Color.FromArgb(151, 42, 49)); break;
            default: Secondary(button); break;
        }
    }

    static void AccentButton(Button button, Color baseColor, Color hoverColor)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = hoverColor;
        button.FlatAppearance.MouseDownBackColor = hoverColor;
        button.BackColor = baseColor;
        button.ForeColor = Color.FromArgb(248, 250, 255);
        button.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    public static void Secondary(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Line;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = SurfaceAlt;
        button.FlatAppearance.MouseDownBackColor = PrimarySoft;
        button.BackColor = Surface;
        button.ForeColor = Ink;
        button.Cursor = Cursors.Hand;
    }

    public static void ButtonIcon(Button button, string glyph)
    {
        button.Image?.Dispose();
        button.Image = Icon(glyph, button.ForeColor, 20);
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(108, 38);
        button.Margin = new Padding(4, 3, 4, 3);
        button.Padding = new Padding(12, 0, 12, 0);
        button.TextImageRelation = TextImageRelation.TextBeforeImage;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.AutoEllipsis = false;
    }

    /// <summary>مسار مستطيل بزوايا دائرية — تستخدمه البطاقات وحقول الإدخال الحديثة.</summary>
    internal static GraphicsPath RoundRect(RectangleF bounds, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Bitmap Icon(string glyph, Color? color = null, int size = 18)
    {
        var bitmap = new Bitmap(size, size);
        bitmap.SetResolution(96, 96);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Transparent);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        using var pen = new Pen(color ?? Primary, Math.Max(1.5f, size / 12f))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
            LineJoin = System.Drawing.Drawing2D.LineJoin.Round
        };
        DrawIcon(g, glyph, pen, size);
        return bitmap;
    }

    static void DrawIcon(Graphics g, string glyph, Pen pen, int size)
    {
        using var brush = new SolidBrush(pen.Color);
        float u = size / 24f;
        float X(float v) => v * u;
        RectangleF R(float x, float y, float w, float h) => new(X(x), X(y), X(w), X(h));
        PointF P(float x, float y) => new(X(x), X(y));
        void Line(float x1, float y1, float x2, float y2) => g.DrawLine(pen, P(x1, y1), P(x2, y2));
        void Rect(float x, float y, float w, float h) => g.DrawRectangle(pen, X(x), X(y), X(w), X(h));

        switch (glyph)
        {
            case "\uE710": // إضافة
                Line(12, 4, 12, 20); Line(4, 12, 20, 12); break;
            case "\uE70F": // تعديل
                g.DrawLines(pen, new[] { P(5, 18), P(7, 13), P(16, 4), P(20, 8), P(11, 17), P(5, 18) });
                Line(14, 6, 18, 10); break;
            case "\uE74D": // حذف
                Line(5, 6, 19, 6); Line(9, 3.5f, 15, 3.5f); Rect(7, 6, 10, 14);
                Line(10, 9, 10, 17); Line(14, 9, 14, 17); break;
            case "\uE749": // طباعة
                Rect(4, 8, 16, 9); Rect(7, 3, 10, 6); Rect(7, 14, 10, 7);
                g.FillEllipse(brush, R(17, 10, 2, 2)); break;
            case "\uE8A7": // طباعة الكل
                Rect(3, 7, 14, 9); Rect(6, 3, 10, 6); Rect(6, 14, 10, 7); Rect(17, 10, 4, 8); break;
            case "\uE8B7": // استيراد أو ملف
                g.DrawLines(pen, new[] { P(3, 8), P(9, 8), P(11, 5), P(21, 5), P(21, 19), P(3, 19), P(3, 8) });
                Line(12, 9, 12, 16); Line(9, 13, 12, 16); Line(15, 13, 12, 16); break;
            case "\uE74C": // قاعدة بيانات
                g.DrawEllipse(pen, R(5, 3, 14, 5)); Line(5, 5.5f, 5, 18); Line(19, 5.5f, 19, 18);
                g.DrawArc(pen, R(5, 13, 14, 5), 0, 180); g.DrawArc(pen, R(5, 10, 14, 5), 0, 180); break;
            case "\uE8EC": // قالب أو وسم
                g.DrawLines(pen, new[] { P(3, 11), P(11, 3), P(20, 3), P(20, 12), P(12, 20), P(3, 11) });
                g.FillEllipse(brush, R(15, 7, 2.5f, 2.5f)); break;
            case "\uE713": // إعدادات
                g.DrawEllipse(pen, R(8, 8, 8, 8));
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    float x1 = 12 + (float)Math.Cos(a) * 6, y1 = 12 + (float)Math.Sin(a) * 6;
                    float x2 = 12 + (float)Math.Cos(a) * 9, y2 = 12 + (float)Math.Sin(a) * 9;
                    Line(x1, y1, x2, y2);
                }
                break;
            case "\uE74E": // حفظ
                Rect(4, 3, 16, 18); Rect(8, 3, 8, 6); Rect(8, 14, 8, 7); break;
            case "\uE711": // إغلاق
                Line(5, 5, 19, 19); Line(19, 5, 5, 19); break;
            case "\uE77F": // لصق
                Rect(7, 6, 12, 15); Rect(9, 3, 6, 5); Rect(4, 9, 3, 10); break;
            case "copy": // نسخ: ورقة أمامية فوق ورقة خلفية
                Rect(8, 8, 12, 12);
                g.DrawLines(pen, new[] { P(5, 16), P(4, 16), P(4, 4), P(16, 4), P(16, 5) }); break;
            case "\uE8F1": // اتصال
                g.DrawArc(pen, R(3, 8, 11, 8), 135, 270); g.DrawArc(pen, R(10, 8, 11, 8), -45, 270); Line(9, 12, 15, 12); break;
            case "\uE890": // معاينة
                g.DrawBezier(pen, P(3, 12), P(7, 5), P(17, 5), P(21, 12));
                g.DrawBezier(pen, P(3, 12), P(7, 19), P(17, 19), P(21, 12));
                g.DrawEllipse(pen, R(9, 9, 6, 6)); break;
            case "\uE8D7": // افتراضي
                g.DrawLines(pen, new[] { P(12, 3), P(14.5f, 9), P(21, 9), P(15.5f, 13), P(17.5f, 20), P(12, 16), P(6.5f, 20), P(8.5f, 13), P(3, 9), P(9.5f, 9), P(12, 3) }); break;
            case "globe": // كرة أرضية: جلب من موقع
                g.DrawEllipse(pen, R(4, 4, 16, 16));
                g.DrawEllipse(pen, R(8.5f, 4, 7, 16));
                Line(4, 12, 20, 12); break;
            case "export": // تصدير: ملف وسهم صاعد
                g.DrawLines(pen, new[] { P(3, 8), P(9, 8), P(11, 5), P(21, 5), P(21, 19), P(3, 19), P(3, 8) });
                Line(12, 16, 12, 9); Line(9, 12, 12, 9); Line(15, 12, 12, 9); break;
            case "hash": // علامة العدد: ضبط الأعداد الجماعي
                Line(9.5f, 4, 7.5f, 20); Line(16.5f, 4, 14.5f, 20);
                Line(4.5f, 9, 20, 9); Line(4, 15, 19.5f, 15); break;
            case "shield": // درع: نسخ احتياطي
                g.DrawLines(pen, new[] { P(12, 3), P(19, 6), P(19, 13), P(12, 21), P(5, 13), P(5, 6), P(12, 3) });
                Line(9, 12, 11.5f, 14.5f); Line(11.5f, 14.5f, 15.5f, 9.5f); break;
            case "restore": // استعادة: سهم ينزل إلى صندوق مفتوح
                g.DrawLines(pen, new[] { P(4, 11), P(4, 20), P(20, 20), P(20, 11) });
                Line(12, 3, 12, 14); Line(8.5f, 10.5f, 12, 14); Line(15.5f, 10.5f, 12, 14); break;
            default:
                g.DrawEllipse(pen, R(5, 5, 14, 14));
                break;
        }
    }

    /// <summary>تسمية فوق الحقل: نص عريض مع نجمة حمراء عند الإجباري، وتلميح باهت اختياري بعدها.</summary>
    public static FlowLayoutPanel Caption(string text, bool required, out Label star, string? hint = null)
    {
        var p = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false,
            Tag = "surface", BackColor = Surface, Margin = new Padding(2, 12, 0, 4)
        };
        p.Controls.Add(new Label
        {
            Text = text, AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        });
        star = new Label
        {
            Text = "*", AutoSize = true, Visible = required, Margin = new Padding(4, 1, 0, 0),
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), BackColor = Color.Transparent,
            Tag = "danger-text"
        };
        p.Controls.Add(star);
        if (hint != null)
            p.Controls.Add(new Label
            {
                Text = "— " + hint, AutoSize = true, Margin = new Padding(8, 2, 0, 0),
                Font = new Font("Segoe UI", 8f), BackColor = Color.Transparent, Tag = "muted"
            });
        return p;
    }

    /// <summary>عنوان مقطع داخل البطاقة (نص عريض باللون الأساسي).</summary>
    public static Label SectionCaption(string text) => new()
    {
        Text = text, AutoSize = true, BackColor = Color.Transparent,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Tag = "section",
        Margin = new Padding(2, 16, 0, 2)
    };

    public static ToolStripButton ToolbarButton(string text, string glyph, EventHandler onClick, string? hint = null, Color? iconColor = null)
    {
        var button = new ToolStripButton(text, Icon(glyph, iconColor ?? Primary))
        {
            DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
            ImageTransparentColor = Color.Transparent,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ToolTipText = hint ?? text,
            AutoToolTip = true,
            Padding = new Padding(7, 0, 7, 0)
        };
        button.Click += onClick;
        return button;
    }

    public static DataGridViewTextBoxColumn GridCol(string prop, string header, int width,
        bool readOnly = true, string? format = null, bool fill = false, bool sortable = false)
    {
        var col = new DataGridViewTextBoxColumn
        {
            DataPropertyName = prop,
            HeaderText = header,
            Width = width,
            ReadOnly = readOnly,
            SortMode = sortable ? DataGridViewColumnSortMode.Programmatic : DataGridViewColumnSortMode.NotSortable
        };
        if (format != null) col.DefaultCellStyle.Format = format;
        if (fill) col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        return col;
    }

    public static void StyleGrid(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.RowHeadersVisible = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.BackgroundColor = Surface;
        g.BorderStyle = BorderStyle.None;
        g.GridColor = Line;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersHeight = 40;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SurfaceAlt,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleCenter,
            Padding = new Padding(8, 0, 8, 0)
        };
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Surface,
            ForeColor = Ink,
            SelectionBackColor = PrimarySoft,
            SelectionForeColor = Ink,
            Padding = new Padding(8, 0, 8, 0),
            Alignment = DataGridViewContentAlignment.MiddleRight
        };
        g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 253) };
        g.RowTemplate.Height = 36;
        g.DataError += (_, e) => e.ThrowException = false;
    }

    /// <summary>
    /// يضيف عمود ترقيم تسلسلي (1، 2، 3...) في بداية الجدول (يمين الصف في التخطيط العربي).
    /// العمود غير مرتبط بالبيانات ولا يقبل الفرز، ويُملأ برقم الصف المعروض؛ فيدلّ آخرُ رقم على عدد الأصناف.
    /// للجداول المربوطة بقائمة (AutoGenerateColumns=false) حيث تبقى الأعمدة المُضافة يدوياً بعد تغيّر المصدر.
    /// </summary>
    public static void AddSerialColumn(DataGridView g, string header = "م", int width = 56)
    {
        var col = new DataGridViewTextBoxColumn
        {
            Name = "__serial",
            HeaderText = header,
            Width = width,
            ReadOnly = true,
            Resizable = DataGridViewTriState.False,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        col.DefaultCellStyle.ForeColor = Muted;
        g.Columns.Insert(0, col);
        g.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 &&
                g.Columns[e.ColumnIndex].Name == "__serial")
            {
                e.Value = (e.RowIndex + 1).ToString();
                e.FormattingApplied = true;
            }
        };
    }

    sealed class ThemedToolStripRenderer : ToolStripProfessionalRenderer
    {
        public ThemedToolStripRenderer() : base(new ThemedColorTable()) { }
    }

    sealed class ThemedColorTable : ProfessionalColorTable
    {
        public override Color ToolStripGradientBegin => Surface;
        public override Color ToolStripGradientMiddle => Surface;
        public override Color ToolStripGradientEnd => Surface;
        public override Color MenuStripGradientBegin => Surface;
        public override Color MenuStripGradientEnd => Surface;
        public override Color ButtonSelectedHighlight => PrimarySoft;
        public override Color ButtonSelectedHighlightBorder => Line;
        public override Color ButtonPressedHighlight => Color.FromArgb(216, 228, 247);
        public override Color ButtonPressedHighlightBorder => Line;
        public override Color SeparatorDark => Line;
        public override Color SeparatorLight => Surface;
    }
}

/// <summary>بطاقة بيضاء بزوايا دائرية وإطار ناعم — حاوية المحتوى الرئيسية في النوافذ الحوارية.</summary>
public class CardPanel : Panel
{
    public CardPanel()
    {
        DoubleBuffered = true;
        Tag = "surface";
        BackColor = Ui.Surface;
        Padding = new Padding(18);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width < 3 || Height < 3) return;
        using var path = Ui.RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), 10);
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10);
        using var pen = new Pen(Ui.Line, 1f);
        e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>
/// حقل إدخال حديث: يغلّف مربع نص أو عداداً بإطار دائري يتحول إلى اللون الأساسي عند التركيز
/// وإلى الأحمر عند الخطأ (SetError). الحقل الداخلي يكون بلا إطار خاص به.
/// </summary>
public class InputField : Panel
{
    bool _focused;
    bool _error;

    public InputField(Control inner)
    {
        DoubleBuffered = true;
        Tag = "surface";
        BackColor = Ui.Surface;
        Padding = new Padding(12, 9, 12, 9);
        switch (inner)
        {
            case TextBox tb: tb.BorderStyle = BorderStyle.None; break;
            case NumericUpDown n: n.BorderStyle = BorderStyle.None; break;
        }
        inner.Dock = DockStyle.Fill;
        Controls.Add(inner);
        Enter += (_, _) => { _focused = true; Invalidate(); };
        Leave += (_, _) => { _focused = false; Invalidate(); };
    }

    /// <summary>يُظهر حالة الخطأ (إطار أحمر) أو يخفيها.</summary>
    public void SetError(bool on)
    {
        if (_error == on) return;
        _error = on;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width < 3 || Height < 3) return;
        using var path = Ui.RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), 7);
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 7);
        Color border = _error ? Ui.Danger : _focused ? Ui.Primary : Ui.LineStrong;
        using var pen = new Pen(border, _focused || _error ? 2.2f : 1.4f);
        g.DrawPath(pen, path);
    }
}

/// <summary>
/// زر مستدير مرسوم ذاتياً بالكامل: حالات مرور وضغط وتركيز واضحة، زوايا دائرية،
/// ونص مع أيقونة متمركزان. استخدم Tone لتحديد النمط و SetIcon لتركيب أيقونة بلون متناسق.
/// </summary>
public class RoundedButton : Button
{
    public enum ToneKind { Primary, Secondary, Teal, Success, Danger }

    bool _hover, _pressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToneKind Tone { get; set; } = ToneKind.Primary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Radius { get; set; } = 9;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        Size = new Size(140, 44);
        Margin = new Padding(6, 0, 6, 0);
    }

    (Color fill, Color hover, Color fg, Color border) Palette() => Tone switch
    {
        ToneKind.Secondary => (Ui.Surface, Ui.SurfaceAlt, Ui.Ink, Ui.LineStrong),
        ToneKind.Teal => (Ui.Teal, Ui.TealHover, Color.FromArgb(248, 250, 255), Color.Empty),
        ToneKind.Success => (Ui.Success, Ui.SuccessHover, Color.FromArgb(248, 250, 255), Color.Empty),
        ToneKind.Danger => (Ui.Danger, Color.FromArgb(151, 42, 49), Color.FromArgb(248, 250, 255), Color.Empty),
        _ => (Ui.Primary, Ui.PrimaryHover, Color.FromArgb(248, 250, 255), Color.Empty)
    };

    /// <summary>يركّب أيقونة مرسومة بلون نص الزر الحالي.</summary>
    public void SetIcon(string glyph, int size = 20)
    {
        Image?.Dispose();
        Image = Ui.Icon(glyph, Palette().fg, size);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var t = TextRenderer.MeasureText(Text, Font);
        int w = t.Width + (Image != null ? Image.Width + 8 : 0) + 48;
        return new Size(Math.Max(w, 128), 44);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width < 4 || Height < 4) return;
        using var path = Ui.RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), Radius);
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var (fill, hover, fg, border) = Palette();
        if (!Enabled) { fill = Ui.SurfaceAlt; fg = Ui.Muted; }
        else if (_pressed) fill = hover;
        else if (_hover) fill = hover;

        using (var path = Ui.RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), Radius))
        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);

        if (border != Color.Empty)
            using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius))
            using (var pen = new Pen(border, 1.4f))
                g.DrawPath(pen, path);

        // حلقة تركيز واضحة لدعم لوحة المفاتيح
        if (Focused && Enabled)
        {
            Color ring = Tone == ToneKind.Secondary ? Ui.Primary : Color.FromArgb(150, 255, 255, 255);
            using var path = Ui.RoundRect(new RectangleF(3, 3, Width - 7, Height - 7), Math.Max(3, Radius - 3));
            using var pen = new Pen(ring, 1.8f);
            g.DrawPath(pen, path);
        }

        // النص والأيقونة متمركزان معاً (النص ثم الأيقونة)
        var textSize = TextRenderer.MeasureText(Text, Font);
        int imgW = Image?.Width ?? 0, imgH = Image?.Height ?? 0;
        int total = textSize.Width + (Image != null ? imgW + 8 : 0);
        int x = (Width - total) / 2;
        TextRenderer.DrawText(g, Text, Font, new Point(x, (Height - textSize.Height) / 2), fg,
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        if (Image != null)
            g.DrawImage(Image, x + textSize.Width + 8, (Height - imgH) / 2, imgW, imgH);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = _pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); _pressed = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}

/// <summary>قائمة منسدلة بلا إطار خاص بها، لتُغلَّف داخل InputField بشكل متسق.</summary>
public class BorderlessComboBox : ComboBox
{
    const int WM_NCPAINT = 0x0085;

    protected override void WndProc(ref Message m)
    {
        // تخطَّ رسم الإطار الخارجي — الإطار الدائري يأتي من InputField الحاضن
        if (m.Msg == WM_NCPAINT) return;
        base.WndProc(ref m);
    }
}
