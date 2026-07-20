using BarcodeLabels.Data;
using BarcodeLabels.Models;
using BarcodeLabels.Services;

namespace BarcodeLabels.Forms;

public class MainForm : Form
{
    static readonly Bitmap EditActionIcon = Ui.Icon("\uE70F", Ui.Primary, 16);
    static readonly Bitmap DeleteActionIcon = Ui.Icon("\uE74D", Ui.Danger, 16);
    readonly TextBox _search = new();
    readonly DataGridView _grid = new();
    readonly ToolStripStatusLabel _status = new();
    List<Item> _items = new();
    string _sortColumn = "";
    bool _sortDescending;

    public MainForm()
    {
        Ui.Rtlize(this);
        Text = "طباعة لواصق الباركود";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1080, 660);
        MinimumSize = new Size(900, 520);
        WindowState = FormWindowState.Maximized;

        Controls.Add(BuildGrid());
        Controls.Add(BuildSearchPanel());
        Controls.Add(BuildToolbar());
        Controls.Add(BuildHeader());
        Controls.Add(BuildStatusBar());

        Load += (_, _) => Reload();
    }

    ToolStrip BuildToolbar()
    {
        var ts = new ToolStrip
        {
            GripStyle = ToolStripGripStyle.Hidden,
            Padding = new Padding(12, 7, 12, 7),
            Height = 48,
            RenderMode = ToolStripRenderMode.Professional
        };
        ts.Items.Add(Btn("إضافة صنف", "\uE710", (_, _) => AddItem(), Ui.Teal));
        ts.Items.Add(Btn("تعديل", "\uE70F", (_, _) => EditSelected(), hint: "تعديل الصنف المحدد (F2)"));
        ts.Items.Add(Btn("حذف", "\uE74D", (_, _) => DeleteSelected(), Ui.Danger, "حذف الأصناف المحددة (Delete)"));
        ts.Items.Add(Btn("ضبط الأعداد", "hash", (_, _) => BulkSetCounts(), hint: "ضبط عدد اللواصق لعدة أصناف دفعة واحدة"));
        ts.Items.Add(new ToolStripSeparator());
        ts.Items.Add(Btn("طباعة المحدد", "\uE749", (_, _) => PrintItems(SelectedItems()), Ui.Success, "طباعة الأصناف المحددة (Ctrl+P)"));
        ts.Items.Add(Btn("طباعة الكل", "\uE8A7", (_, _) => PrintItems(new List<Item>(_items)), Ui.Success));
        ts.Items.Add(new ToolStripSeparator());
        ts.Items.Add(Btn("استيراد من ملف", "\uE8B7", (_, _) => ShowDialogAndReload(new ImportForm()), Ui.Teal));
        ts.Items.Add(Btn("تصدير", "export", (_, _) => ExportItems(), Ui.Teal, "تصدير الأصناف الظاهرة في الجدول إلى ملف إكسل أو CSV"));
        ts.Items.Add(Btn("ربط خارجي", "\uE74C", (_, _) => ShowDialogAndReload(new ExternalDbForm()), Ui.Teal));
        ts.Items.Add(new ToolStripSeparator());
        ts.Items.Add(Btn("قوالب اللاصق", "\uE8EC", (_, _) => ShowDialogAndReload(new TemplateForm())));
        ts.Items.Add(Btn("الإعدادات", "\uE713", (_, _) => ShowDialogAndReload(new SettingsForm())));
        return ts;
    }

    static ToolStripButton Btn(string text, string icon, EventHandler onClick, Color? color = null, string? hint = null) =>
        Ui.ToolbarButton(text, icon, onClick, hint: hint, iconColor: color);

    Control BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            Padding = new Padding(18, 10, 18, 10),
            BackColor = Ui.Surface,
            BorderStyle = BorderStyle.FixedSingle,
            Tag = "surface"
        };
        // الشرح يملأ المساحة المتبقية أسفل العنوان (بدل ارتفاع ثابت متلاصق) لتفادي ازدحامه بالعنوان
        var subtitle = new Label
        {
            Text = "ابحث عن الصنف، عدّل عدد اللواصق، ثم اطبع ما تحتاجه.",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Ui.Muted,
            TextAlign = ContentAlignment.TopRight,
            RightToLeft = RightToLeft.Yes,
            Padding = new Padding(0, 3, 2, 0)
        };
        var title = new Label
        {
            Text = "الأصناف",
            Dock = DockStyle.Top,
            Height = 42,
            Font = new Font("Segoe UI", 16.5f, FontStyle.Bold),
            ForeColor = Ui.Primary,
            TextAlign = ContentAlignment.MiddleRight,
            RightToLeft = RightToLeft.Yes,
            AutoEllipsis = true
        };
        header.Controls.Add(subtitle);
        header.Controls.Add(title);
        return header;
    }

    void ShowDialogAndReload(Form f)
    {
        using (f) f.ShowDialog(this);
        Reload();
    }

    Control BuildSearchPanel()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(16, 9, 16, 7), ColumnCount = 2 };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var lbl = new Label
        {
            Text = "بحث في الأصناف (Ctrl+F)",
            AutoSize = true,
            ForeColor = Ui.Muted,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Margin = new Padding(3, 9, 10, 3)
        };
        _search.Dock = DockStyle.Fill;
        _search.BackColor = Ui.Surface;
        _search.BorderStyle = BorderStyle.FixedSingle;
        _search.TextChanged += (_, _) => Reload();
        _search.KeyDown += SearchEnter;
        t.Controls.Add(lbl, 0, 0);
        t.Controls.Add(_search, 1, 0);
        return t;
    }

    DataGridView BuildGrid()
    {
        Ui.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.MultiSelect = true;

        _grid.Columns.Add(Ui.GridCol("Code", "رقم الصنف", 150, sortable: true));
        _grid.Columns.Add(Ui.GridCol("Name", "اسم الصنف", 220, fill: true, sortable: true));
        _grid.Columns.Add(Ui.GridCol("Price", "السعر", 100, format: "0.00", sortable: true));
        _grid.Columns.Add(Ui.GridCol("LabelCount", "عدد اللواصق", 110, readOnly: false, sortable: true));
        _grid.Columns.Add(Ui.GridCol("Notes", "ملاحظات", 170, sortable: true));
        var lastPrinted = Ui.GridCol("LastPrintedAt", "آخر طباعة", 110, sortable: true);
        lastPrinted.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _grid.Columns.Add(lastPrinted);
        _grid.Columns.Add(ActionCol());
        Ui.AddSerialColumn(_grid);

        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Columns[e.ColumnIndex].Name != "Actions") EditSelected();
        };
        _grid.ColumnHeaderMouseClick += (_, e) => SortByColumn(e.ColumnIndex);
        _grid.CellMouseClick += RunRowAction;
        _grid.CellPainting += PaintActionButton;
        _grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == "Actions")
                e.ToolTipText = "تعديل أو حذف الصنف";
        };
        _grid.CellEndEdit += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is not Item item) return;
            if (item.LabelCount < 0) item.LabelCount = 0;
            ItemRepository.UpdateLabelCount(item.Id, item.LabelCount);
            UpdateStatus();
        };
        // عمود آخر طباعة يعرض التاريخ فقط — عرض التاريخ والوقت معاً في خلية RTL يقلب ترتيب الجزأين
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 &&
                _grid.Columns[e.ColumnIndex].DataPropertyName == "LastPrintedAt" &&
                e.Value is string s && s.Length >= 10)
            {
                e.Value = s[..10];
                e.FormattingApplied = true;
            }
        };
        return _grid;
    }

    static DataGridViewTextBoxColumn ActionCol() => new()
    {
        Name = "Actions",
        HeaderText = "",
        Width = 86,
        ReadOnly = true,
        SortMode = DataGridViewColumnSortMode.NotSortable,
        DefaultCellStyle = new DataGridViewCellStyle
        {
            Alignment = DataGridViewContentAlignment.MiddleCenter
        }
    };

    void PaintActionButton(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        string name = _grid.Columns[e.ColumnIndex].Name;
        if (name != "Actions") return;

        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
        if (e.Graphics is not Graphics graphics) return;
        var (edit, delete) = ActionRects(e.CellBounds);
        DrawActionIcon(graphics, edit, Color.FromArgb(230, 237, 249), Ui.Primary, EditActionIcon);
        DrawActionIcon(graphics, delete, Color.FromArgb(252, 232, 234), Ui.Danger, DeleteActionIcon);
        e.Handled = true;
    }

    static (Rectangle Edit, Rectangle Delete) ActionRects(Rectangle cell) =>
        (new Rectangle(cell.X + 7, cell.Y + 6, 30, 24), new Rectangle(cell.X + 45, cell.Y + 6, 30, 24));

    static void DrawActionIcon(Graphics graphics, Rectangle bounds, Color background, Color borderColor, Image icon)
    {
        using var back = new SolidBrush(background);
        using var border = new Pen(borderColor, 1);
        graphics.FillRectangle(back, bounds);
        graphics.DrawRectangle(border, bounds);
        graphics.DrawImage(icon, bounds.X + 7, bounds.Y + 4, 16, 16);
    }

    void SortByColumn(int columnIndex)
    {
        if (columnIndex < 0 || _grid.Columns[columnIndex].SortMode != DataGridViewColumnSortMode.Programmatic)
            return;

        string column = _grid.Columns[columnIndex].DataPropertyName;
        if (string.Equals(_sortColumn, column, StringComparison.Ordinal))
        {
            _sortDescending = !_sortDescending;
        }
        else
        {
            _sortColumn = column;
            _sortDescending = false;
        }
        foreach (DataGridViewColumn col in _grid.Columns)
            col.HeaderCell.SortGlyphDirection = SortOrder.None;
        _grid.Columns[columnIndex].HeaderCell.SortGlyphDirection =
            _sortDescending ? SortOrder.Descending : SortOrder.Ascending;
        Reload();
    }

    void RunRowAction(object? sender, DataGridViewCellMouseEventArgs e)
    {
        // الزر الأيسر فقط — النقر الأيمن أو الأوسط لا ينفّذ تعديلاً أو حذفاً
        if (e.Button != MouseButtons.Left) return;
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "Actions") return;
        if (_grid.Rows[e.RowIndex].DataBoundItem is not Item item) return;

        if (e.X is >= 7 and <= 37) EditItem(item);
        else if (e.X is >= 45 and <= 75) DeleteItems(new List<Item> { item });
    }

    StatusStrip BuildStatusBar()
    {
        var s = new StatusStrip { Padding = new Padding(12, 4, 12, 4) };
        _status.ForeColor = Ui.Muted;
        s.Items.Add(_status);
        // عنصر نابض يملأ المنتصف ويدفع نص الإصدار إلى الطرف الأيسر من الشريط
        s.Items.Add(new ToolStripStatusLabel { Spring = true });
        // نص الإصدار LTR حتى تظهر أرقام الإصدار والتاريخ بترتيبها الصحيح
        s.Items.Add(new ToolStripStatusLabel(AppInfo.VersionText) { ForeColor = Ui.Muted, RightToLeft = RightToLeft.No });
        return s;
    }

    // اختصارات لوحة المفاتيح: Ctrl+F التركيز على البحث، F2 تعديل المحدد، Delete حذف المحدد، Ctrl+P طباعة المحدد
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.F:
                _search.Focus();
                _search.SelectAll();
                return true;
            case Keys.Control | Keys.P:
                PrintItems(SelectedItems());
                return true;
            // F2 وDelete يعملان فقط عندما يكون التركيز على الجدول ولا توجد خلية قيد التحرير،
            // حتى لا يتعارضا مع كتابة نص البحث أو تعديل خلية عدد اللواصق
            case Keys.F2 when _grid.ContainsFocus && !_grid.IsCurrentCellInEditMode:
                EditSelected();
                return true;
            case Keys.Delete when _grid.ContainsFocus && !_grid.IsCurrentCellInEditMode:
                DeleteSelected();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void Reload()
    {
        _items = ItemRepository.Search(_search.Text, _sortColumn, _sortDescending);
        _grid.DataSource = _items;
        UpdateStatus();
    }

    void UpdateStatus() =>
        _status.Text = $"عدد الأصناف: {_items.Count}      إجمالي اللواصق: {_items.Sum(i => (long)Math.Max(0, i.LabelCount))}";

    List<Item> SelectedItems() =>
        _grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => r.DataBoundItem).OfType<Item>().ToList();

    void AddItem()
    {
        using var f = new ItemEditForm(null);
        if (f.ShowDialog(this) == DialogResult.OK) Reload();
    }

    void EditSelected()
    {
        var item = SelectedItems().FirstOrDefault();
        if (item == null) { Ui.Info(this, "اختر صنفاً أولاً."); return; }
        EditItem(item);
    }

    void EditItem(Item item)
    {
        using var f = new ItemEditForm(item);
        if (f.ShowDialog(this) == DialogResult.OK) Reload();
    }

    void DeleteSelected()
    {
        var items = SelectedItems();
        if (items.Count == 0) { Ui.Info(this, "اختر صنفاً أولاً."); return; }
        DeleteItems(items);
    }

    void DeleteItems(List<Item> items)
    {
        if (!Ui.Confirm(this, $"سيتم حذف {items.Count} صنف نهائياً. هل أنت متأكد؟")) return;
        ItemRepository.Delete(items.Select(i => i.Id));
        Reload();
    }

    /// <summary>
    /// سلوك قارئ الباركود: القارئ يكتب الرقم ثم يرسل Enter في مربع البحث.
    /// تطابق واحد: يحدد الصف ويُبقي التركيز في البحث مع تحديد نصه ليُمسح الرمز التالي فوراً.
    /// بلا تطابق: يعرض إضافة الرقم الممسوح كصنف جديد. أكثر من تطابق: ينقل التركيز للجدول للاختيار.
    /// </summary>
    void SearchEnter(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.Handled = e.SuppressKeyPress = true;
        string term = _search.Text.Trim();
        if (_items.Count == 1)
        {
            _grid.ClearSelection();
            _grid.Rows[0].Selected = true;
            _search.SelectAll();
        }
        else if (_items.Count == 0 && term.Length > 0)
        {
            if (!Ui.Confirm(this, $"لا يوجد صنف مطابق للبحث:\n{term}\nهل تريد إضافته كصنف جديد؟"))
            {
                _search.SelectAll();
                return;
            }
            // الرمز الممسوح يُمرَّر كرقم إن كان صالحاً للباركود، وإلا كاسم
            bool ascii = term.All(c => c is >= (char)32 and <= (char)126);
            using var f = new ItemEditForm(null, ascii ? term : null, ascii ? null : term);
            if (f.ShowDialog(this) == DialogResult.OK) _search.Clear();
            else _search.SelectAll();
        }
        else if (_items.Count > 1)
        {
            _grid.Focus();
        }
    }

    void ExportItems()
    {
        if (_items.Count == 0)
        {
            Ui.Info(this, "لا توجد أصناف للتصدير.");
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Title = "تصدير الأصناف",
            Filter = "Excel (*.xlsx)|*.xlsx|CSV (*.csv)|*.csv",
            FileName = $"الأصناف {DateTime.Now:yyyy-MM-dd}"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (Path.GetExtension(dlg.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                ExportService.ToCsv(dlg.FileName, _items);
            else
                ExportService.ToXlsx(dlg.FileName, _items);
            Ui.Info(this, $"تم تصدير {_items.Count} صنف إلى:\n{dlg.FileName}");
        }
        catch (Exception ex)
        {
            Ui.Error(this, "فشل التصدير:\n" + ex.Message);
        }
    }

    void BulkSetCounts()
    {
        if (_items.Count == 0)
        {
            Ui.Info(this, "لا توجد أصناف.");
            return;
        }
        var selected = SelectedItems();
        using var f = new BulkCountForm(selected.Count, _items.Count);
        if (f.ShowDialog(this) != DialogResult.OK) return;

        var targets = f.ApplyToAll ? _items : selected;
        if (targets.Count == 0) return;
        if (f.ApplyToAll &&
            !Ui.Confirm(this, $"سيُضبط عدد اللواصق إلى {f.CountValue} لكل الأصناف الظاهرة ({targets.Count} صنف). هل تريد المتابعة؟"))
            return;
        ItemRepository.SetLabelCount(targets.Select(i => i.Id), f.CountValue);
        Reload();
    }

    void PrintItems(List<Item> items)
    {
        if (items.Count == 0)
        {
            Ui.Info(this, "لا توجد أصناف للطباعة. اختر صنفاً من الجدول أو أضف أصنافاً أولاً.");
            return;
        }
        using var f = new PrintQueueForm(items);
        f.ShowDialog(this);
        Reload();
    }
}
