using System.Data;
using System.Text;
using System.Text.Json;
using BarcodeLabels.Data;
using BarcodeLabels.Services;
using BarcodeLabels.Services.Import;

namespace BarcodeLabels.Forms;

public class ImportForm : Form
{
    static readonly (string Text, string? Value)[] Delimiters =
    {
        ("تلقائي", null),
        ("فاصلة (,)", ","),
        ("فاصلة منقوطة (;)", ";"),
        ("جدولة (Tab)", "\t"),
        ("خط عمودي (|)", "|")
    };

    // تبويب الاستيراد من ملف
    readonly TextBox _path = new() { ReadOnly = true, RightToLeft = RightToLeft.No };
    readonly Button _browse = new() { Text = "اختيار ملف...", Width = 150, Height = 40 };
    readonly ComboBox _delimFile = DelimCombo();
    readonly ComboBox _encoding = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };

    // تبويب لصق النص
    readonly TextBox _pasteText = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        Dock = DockStyle.Fill,
        RightToLeft = RightToLeft.No,
        Font = new Font("Consolas", 11f),
        BorderStyle = BorderStyle.FixedSingle
    };
    readonly ComboBox _delimPaste = DelimCombo();
    readonly System.Windows.Forms.Timer _pasteTimer = new() { Interval = 400 };

    // تبويب الاستيراد من موقع
    static readonly HttpClient _http = CreateHttp();
    readonly TextBox _url = new()
    {
        RightToLeft = RightToLeft.No,
        Font = new Font("Consolas", 10.5f),
        BorderStyle = BorderStyle.FixedSingle
    };
    readonly ComboBox _delimUrl = DelimCombo();
    readonly ComboBox _encodingUrl = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    readonly Button _fetchUrl = new() { Text = "جلب البيانات", Width = 160, Height = 40 };
    byte[]? _urlBytes;

    readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

    // المعاينة
    readonly CheckBox _header = new() { Text = "الصف الأول عناوين أعمدة", AutoSize = true, Checked = true };
    readonly Label _rowsInfo = new() { AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(24, 9, 3, 3) };
    readonly DataGridView _grid = new();

    // المطابقة والاستيراد
    readonly ComboBox _mapCode = MapCombo();
    readonly ComboBox _mapName = MapCombo();
    readonly ComboBox _mapPrice = MapCombo();
    readonly ComboBox _mapCount = MapCombo();
    readonly RadioButton _dupUpdate = new() { Text = "تحديث بيانات الصنف الموجود", AutoSize = true, Checked = true, Margin = new Padding(3, 9, 3, 3) };
    readonly RadioButton _dupSkip = new() { Text = "تجاهل الصنف المكرر", AutoSize = true, Margin = new Padding(3, 9, 3, 3) };
    readonly CheckBox _replaceAll = new() { Text = "حذف كل الأصناف القديمة قبل الاستيراد (استبدال كامل)", AutoSize = true, Margin = new Padding(3, 4, 3, 6) };
    readonly Button _import = new() { Text = "استيراد", Width = 150, Height = 38 };

    List<string[]> _rows = new();
    readonly bool _preset;

    public ImportForm() : this(null) { }

    public ImportForm(DataTable? preset)
    {
        _preset = preset != null;

        Ui.Rtlize(this);
        Text = _preset ? "استيراد من قاعدة خارجية" : "استيراد الأصناف";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1040, 810);
        MinimumSize = new Size(940, 700);

        Ui.StyleGrid(_grid);
        _grid.AutoGenerateColumns = true;
        _grid.ReadOnly = true;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 246, 250);
        _grid.Dock = DockStyle.Fill;

        Controls.Add(BuildPreviewPanel());
        Controls.Add(BuildSourceTabs());
        Controls.Add(BuildBottomPanel());

        if (preset != null)
        {
            _header.Enabled = false;
            _rows = FromDataTable(preset);
            Load += (_, _) => RefreshPreviewAndMaps();
        }

        _browse.Click += Browse;
        Ui.ButtonIcon(_browse, "\uE8B7");
        _header.CheckedChanged += (_, _) => RefreshPreviewAndMaps();
        _delimFile.SelectedIndexChanged += (_, _) => ReloadFile();
        _encoding.SelectedIndexChanged += (_, _) => ReloadFile();
        _delimPaste.SelectedIndexChanged += (_, _) => ParsePastedText();
        _pasteText.TextChanged += (_, _) => { _pasteTimer.Stop(); _pasteTimer.Start(); };
        _pasteTimer.Tick += (_, _) => { _pasteTimer.Stop(); ParsePastedText(); };
        _fetchUrl.Click += FetchUrl;
        Ui.ButtonIcon(_fetchUrl, "globe");
        _delimUrl.SelectedIndexChanged += (_, _) => ParseUrlBytes();
        _encodingUrl.SelectedIndexChanged += (_, _) => ParseUrlBytes();
        _replaceAll.ForeColor = Ui.Danger;
        _replaceAll.CheckedChanged += (_, _) => { _dupUpdate.Enabled = _dupSkip.Enabled = !_replaceAll.Checked; };
        _import.Click += DoImport;
        FormClosed += (_, _) => _pasteTimer.Dispose();
    }

    static ComboBox DelimCombo()
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        foreach (var d in Delimiters) c.Items.Add(d.Text);
        c.SelectedIndex = 0;
        return c;
    }

    static ComboBox MapCombo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 5, 3, 3) };

    Control BuildSourceTabs()
    {
        var host = new Panel { Dock = DockStyle.Top, Height = 360, Padding = new Padding(10, 10, 10, 0), Tag = "soft-teal" };
        if (_preset)
        {
            host.Height = 0;
            host.Visible = false;
            return host;
        }

        _tabs.RightToLeftLayout = true;

        // ===== تبويب: من ملف =====
        var fileTab = new TabPage("من ملف") { Padding = new Padding(12), UseVisualStyleBackColor = true };
        var f = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3 };
        f.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        f.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        f.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        f.Controls.Add(new Label { Text = "الملف:", AutoSize = true, Margin = new Padding(3, 11, 3, 3) }, 0, 0);
        _path.Dock = DockStyle.Fill;
        _path.Margin = new Padding(3, 7, 3, 3);
        f.Controls.Add(_path, 1, 0);
        f.Controls.Add(_browse, 2, 0);

        var fileOpts = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        fileOpts.Controls.Add(new Label { Text = "الفاصل:", AutoSize = true, Margin = new Padding(3, 10, 3, 3) });
        fileOpts.Controls.Add(_delimFile);
        fileOpts.Controls.Add(new Label { Text = "ترميز الملف النصي:", AutoSize = true, Margin = new Padding(20, 10, 3, 3) });
        _encoding.Items.AddRange(new object[] { "UTF-8", "Windows-1256" });
        _encoding.SelectedIndex = 0;
        fileOpts.Controls.Add(_encoding);
        f.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        f.Controls.Add(fileOpts, 0, 1);
        f.SetColumnSpan(fileOpts, 3);

        var fileHint = new Label
        {
            Text = "يدعم ملفات إكسل والملفات النصية. الخيار التلقائي يكتشف نوع الفاصل من محتوى الملف بنفسه.",
            AutoSize = true,
            ForeColor = Color.Gray,
            Margin = new Padding(3, 14, 3, 3)
        };
        f.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        f.Controls.Add(fileHint, 0, 2);
        f.SetColumnSpan(fileHint, 3);
        fileTab.Controls.Add(f);

        // ===== تبويب: لصق نص =====
        var pasteTab = new TabPage("لصق نص") { Padding = new Padding(12), UseVisualStyleBackColor = true };
        var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.Controls.Add(_pasteText, 0, 0);

        var pasteHint = new Label
        {
            Text = "انسخ الجدول من إكسل أو من أي نظام والصقه في المربع أعلاه — تظهر المعاينة مباشرة.",
            AutoSize = true,
            ForeColor = Color.Gray,
            Margin = new Padding(2, 6, 2, 2)
        };

        var pasteOpts = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
        var btnClip = new Button { Text = "لصق من الحافظة", Width = 170, Height = 44 };
        var btnClear = new Button { Text = "مسح", Width = 100, Height = 44 };
        Ui.ButtonIcon(btnClip, "\uE77F");
        Ui.ButtonIcon(btnClear, "\uE74D");
        btnClip.Click += (_, _) => PasteFromClipboard();
        btnClear.Click += (_, _) => _pasteText.Clear();
        pasteOpts.Controls.Add(btnClip);
        pasteOpts.Controls.Add(btnClear);
        pasteOpts.Controls.Add(new Label { Text = "الفاصل:", AutoSize = true, Margin = new Padding(24, 14, 3, 3) });
        pasteOpts.Controls.Add(_delimPaste);

        p.RowStyles.Clear();
        p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.Controls.Add(pasteOpts, 0, 1);
        p.Controls.Add(pasteHint, 0, 2);
        pasteTab.Controls.Add(p);

        // ===== تبويب: من موقع =====
        var urlTab = new TabPage("من موقع") { Padding = new Padding(12), UseVisualStyleBackColor = true };
        var u = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3 };
        u.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        u.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        u.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        u.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        u.Controls.Add(new Label { Text = "الرابط:", AutoSize = true, Margin = new Padding(3, 11, 3, 3) }, 0, 0);
        _url.Dock = DockStyle.Fill;
        _url.Margin = new Padding(3, 7, 3, 3);
        u.Controls.Add(_url, 1, 0);
        u.Controls.Add(_fetchUrl, 2, 0);

        var urlOpts = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        urlOpts.Controls.Add(new Label { Text = "الفاصل:", AutoSize = true, Margin = new Padding(3, 10, 3, 3) });
        urlOpts.Controls.Add(_delimUrl);
        urlOpts.Controls.Add(new Label { Text = "ترميز الملف النصي:", AutoSize = true, Margin = new Padding(20, 10, 3, 3) });
        _encodingUrl.Items.AddRange(new object[] { "UTF-8", "Windows-1256" });
        _encodingUrl.SelectedIndex = 0;
        urlOpts.Controls.Add(_encodingUrl);
        u.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        u.Controls.Add(urlOpts, 0, 1);
        u.SetColumnSpan(urlOpts, 3);

        var urlHint = new Label
        {
            Text = "أدخل رابطاً مباشراً لملف نصي؛ يُجلب محتواه ويُعالَج كنص مجدول تماماً كأنه ملف محلي.",
            AutoSize = true,
            ForeColor = Color.Gray,
            Margin = new Padding(3, 14, 3, 3)
        };
        u.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        u.Controls.Add(urlHint, 0, 2);
        u.SetColumnSpan(urlHint, 3);
        urlTab.Controls.Add(u);

        _tabs.TabPages.Add(fileTab);
        _tabs.TabPages.Add(pasteTab);
        _tabs.TabPages.Add(urlTab);
        host.Controls.Add(_tabs);
        return host;
    }

    static HttpClient CreateHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("BarcodeLabels/1.0");
        return h;
    }

    Control BuildPreviewPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 4), Tag = "soft-primary" };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 4, 0, 0) };
        _header.Margin = new Padding(3, 9, 3, 3);
        top.Controls.Add(_header);
        top.Controls.Add(_rowsInfo);
        panel.Controls.Add(_grid);
        panel.Controls.Add(top);
        return panel;
    }

    Control BuildBottomPanel()
    {
        var box = new GroupBox
        {
            Text = "مطابقة الأعمدة والاستيراد",
            Dock = DockStyle.Bottom,
            Height = 214,
            Padding = new Padding(14, 6, 14, 10)
        };

        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4 };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddMapPair(t, 0, "رقم الصنف:", _mapCode, "اسم الصنف:", _mapName);
        AddMapPair(t, 1, "السعر:", _mapPrice, "عدد اللواصق:", _mapCount);

        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(_replaceAll, 0, 2);
        t.SetColumnSpan(_replaceAll, 4);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
        actions.Controls.Add(new Label { Text = "عند تكرار رقم الصنف:", AutoSize = true, Margin = new Padding(3, 12, 3, 3) });
        actions.Controls.Add(_dupUpdate);
        actions.Controls.Add(_dupSkip);
        _import.Margin = new Padding(36, 4, 3, 3);
        Ui.TealButton(_import);
        Ui.ButtonIcon(_import, "\uE8B7");
        actions.Controls.Add(_import);
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(actions, 0, 3);
        t.SetColumnSpan(actions, 4);

        box.Controls.Add(t);
        return box;
    }

    static void AddMapPair(TableLayoutPanel t, int row, string l1, ComboBox c1, string l2, ComboBox c2)
    {
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(new Label { Text = l1, AutoSize = true, Margin = new Padding(3, 10, 3, 3) }, 0, row);
        c1.Dock = DockStyle.Fill;
        t.Controls.Add(c1, 1, row);
        t.Controls.Add(new Label { Text = l2, AutoSize = true, Margin = new Padding(20, 10, 3, 3) }, 2, row);
        c2.Dock = DockStyle.Fill;
        t.Controls.Add(c2, 3, row);
    }

    static List<string[]> FromDataTable(DataTable dt)
    {
        var rows = new List<string[]>
        {
            dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray()
        };
        foreach (DataRow r in dt.Rows)
            rows.Add(r.ItemArray.Select(v => v?.ToString() ?? "").ToArray());
        return rows;
    }

    // ===== مصادر البيانات =====

    void Browse(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "ملفات البيانات|*.xlsx;*.xlsm;*.csv;*.txt|كل الملفات|*.*",
            Title = "اختيار ملف الأصناف"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _path.Text = dlg.FileName;
        ReloadFile();
    }

    bool IsCsv => !string.IsNullOrEmpty(_path.Text) &&
                  Path.GetExtension(_path.Text).ToLowerInvariant() is not (".xlsx" or ".xlsm");

    void ReloadFile()
    {
        if (_preset || string.IsNullOrEmpty(_path.Text)) return;
        try
        {
            if (IsCsv)
            {
                string? delim = Delimiters[Math.Max(0, _delimFile.SelectedIndex)].Value;
                var enc = _encoding.SelectedIndex == 1
                    ? Encoding.GetEncoding(1256)
                    : new UTF8Encoding(false);
                _rows = CsvImporter.Read(_path.Text, delim, enc);
            }
            else
            {
                _rows = ExcelImporter.Read(_path.Text);
            }
            _delimFile.Enabled = _encoding.Enabled = IsCsv;
            RefreshPreviewAndMaps();
        }
        catch (Exception ex)
        {
            Ui.Error(this, "تعذر قراءة الملف:\n" + ex.Message);
        }
    }

    void ParsePastedText()
    {
        if (_preset) return;
        string text = _pasteText.Text;
        try
        {
            _rows = text.Trim().Length == 0
                ? new List<string[]>()
                : CsvImporter.ReadText(text, Delimiters[Math.Max(0, _delimPaste.SelectedIndex)].Value);
            RefreshPreviewAndMaps();
        }
        catch (Exception ex)
        {
            Ui.Error(this, "تعذر تحليل النص الملصوق:\n" + ex.Message);
        }
    }

    void PasteFromClipboard()
    {
        if (!Clipboard.ContainsText())
        {
            Ui.Info(this, "الحافظة لا تحتوي نصاً. انسخ الجدول أولاً ثم اضغط الزر.");
            return;
        }
        _pasteTimer.Stop();
        _pasteText.Text = Clipboard.GetText();
        ParsePastedText();
    }

    async void FetchUrl(object? sender, EventArgs e)
    {
        string url = _url.Text.Trim();
        if (url.Length == 0)
        {
            Ui.Info(this, "أدخل رابط الملف النصي أولاً.");
            return;
        }
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            Ui.Error(this, "الرابط غير صالح. أدخل رابطاً يبدأ بـ http أو https.");
            return;
        }

        _fetchUrl.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            _urlBytes = await _http.GetByteArrayAsync(uri);
            ParseUrlBytes();
        }
        catch (Exception ex)
        {
            _urlBytes = null;
            Ui.Error(this, "تعذر جلب البيانات من الرابط:\n" + ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
            _fetchUrl.Enabled = true;
        }
    }

    // يعالج البايتات المجلوبة كملف نصي محلي: كشف BOM ثم الترميز المختار، ثم نفس مسار لصق النص.
    void ParseUrlBytes()
    {
        if (_preset || _urlBytes == null) return;
        try
        {
            var enc = _encodingUrl.SelectedIndex == 1
                ? Encoding.GetEncoding(1256)
                : new UTF8Encoding(false);
            using var ms = new MemoryStream(_urlBytes);
            using var reader = new StreamReader(ms, enc, detectEncodingFromByteOrderMarks: true);
            string text = reader.ReadToEnd();
            _rows = text.Trim().Length == 0
                ? new List<string[]>()
                : CsvImporter.ReadText(text, Delimiters[Math.Max(0, _delimUrl.SelectedIndex)].Value);
            RefreshPreviewAndMaps();
        }
        catch (Exception ex)
        {
            Ui.Error(this, "تعذر تحليل البيانات المجلوبة:\n" + ex.Message);
        }
    }

    // ===== المعاينة والمطابقة =====

    int ColumnCount => _rows.Count == 0 ? 0 : _rows.Max(r => r.Length);

    List<string> ColumnNames()
    {
        int cols = ColumnCount;
        var names = new List<string>();
        for (int i = 0; i < cols; i++)
        {
            string name = "عمود " + (i + 1);
            if (_header.Checked && _rows.Count > 0 && i < _rows[0].Length &&
                _rows[0][i].Trim().Length > 0)
                name = _rows[0][i].Trim();
            names.Add(name);
        }
        return names;
    }

    IEnumerable<string[]> DataRows() => _header.Checked ? _rows.Skip(1) : _rows;

    void RefreshPreviewAndMaps()
    {
        var names = ColumnNames();
        var dt = new DataTable();
        // عمود التسلسل أولاً — للعرض فقط ولا يدخل في مطابقة الأعمدة (القوائم تستعمل names لا أعمدة الجدول).
        var used = new HashSet<string> { "م" };
        dt.Columns.Add("م");
        foreach (var n in names)
        {
            string u = n;
            int k = 2;
            while (!used.Add(u)) u = n + " (" + k++ + ")";
            dt.Columns.Add(u);
        }
        int serial = 0;
        foreach (var row in DataRows().Take(200))
        {
            var vals = new object[names.Count + 1];
            vals[0] = (++serial).ToString();
            for (int i = 0; i < names.Count; i++)
                vals[i + 1] = i < row.Length ? row[i] : "";
            dt.Rows.Add(vals);
        }
        _grid.DataSource = dt;
        if (_grid.Columns.Contains("م"))
        {
            var serialCol = _grid.Columns["م"]!;
            serialCol.SortMode = DataGridViewColumnSortMode.NotSortable;
            serialCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            serialCol.DefaultCellStyle.ForeColor = Ui.Muted;
        }

        int dataCount = DataRows().Count();
        _rowsInfo.Text = _rows.Count == 0
            ? ""
            : dataCount > 200
                ? $"عدد صفوف البيانات: {dataCount} — المعاينة تعرض أول 200 صف"
                : $"عدد صفوف البيانات: {dataCount}";

        foreach (var combo in new[] { _mapCode, _mapName, _mapPrice, _mapCount })
        {
            int prev = combo.SelectedIndex;
            combo.Items.Clear();
            combo.Items.Add("— بدون —");
            foreach (var n in names) combo.Items.Add(n);
            combo.SelectedIndex = prev > 0 && prev < combo.Items.Count ? prev : 0;
        }

        GuessMapping(names);
    }

    void GuessMapping(List<string> names)
    {
        var saved = LoadSavedMapping();
        var used = new HashSet<int>();

        Apply(_mapCode, "Code", new[] { "barcode", "code", "باركود", "رقم" });
        Apply(_mapName, "Name", new[] { "name", "اسم", "الصنف", "صنف", "البيان", "المادة" });
        Apply(_mapPrice, "Price", new[] { "price", "سعر", "بيع" });
        Apply(_mapCount, "Count", new[] { "count", "qty", "quantity", "عدد", "كمية", "لواصق" });

        void Apply(ComboBox combo, string field, string[] keywords)
        {
            if (combo.SelectedIndex > 0)
            {
                used.Add(combo.SelectedIndex - 1);
                return;
            }
            if (saved.TryGetValue(field, out var savedName))
            {
                int idx = names.IndexOf(savedName);
                if (idx >= 0 && used.Add(idx))
                {
                    combo.SelectedIndex = idx + 1;
                    return;
                }
            }
            for (int i = 0; i < names.Count; i++)
            {
                if (used.Contains(i)) continue;
                string n = names[i].ToLowerInvariant();
                if (keywords.Any(n.Contains))
                {
                    used.Add(i);
                    combo.SelectedIndex = i + 1;
                    return;
                }
            }
        }
    }

    Dictionary<string, string> LoadSavedMapping()
    {
        try
        {
            var json = SettingsRepository.Get("ImportMapping");
            if (json.Length > 0)
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
        }
        catch { /* تجاهل أي خلل في الصيغة المحفوظة */ }
        return new();
    }

    void SaveMapping(List<string> names)
    {
        var map = new Dictionary<string, string>();
        void Put(string field, ComboBox combo)
        {
            int i = combo.SelectedIndex - 1;
            if (i >= 0 && i < names.Count) map[field] = names[i];
        }
        Put("Code", _mapCode);
        Put("Name", _mapName);
        Put("Price", _mapPrice);
        Put("Count", _mapCount);
        SettingsRepository.Set("ImportMapping", JsonSerializer.Serialize(map));
    }

    // ===== التنفيذ =====

    void DoImport(object? sender, EventArgs e)
    {
        if (_rows.Count == 0)
        {
            Ui.Info(this, "لا توجد بيانات. اختر ملفاً أو الصق نصاً أولاً.");
            return;
        }

        int ci = _mapCode.SelectedIndex - 1;
        int ni = _mapName.SelectedIndex - 1;
        int pi = _mapPrice.SelectedIndex - 1;
        int qi = _mapCount.SelectedIndex - 1;
        // لا يُسمح بالاستيراد إلا بعد اختيار جميع الأعمدة الأربعة.
        if (ci < 0 || ni < 0 || pi < 0 || qi < 0)
        {
            var missing = new List<string>();
            if (ci < 0) missing.Add("رقم الصنف");
            if (ni < 0) missing.Add("اسم الصنف");
            if (pi < 0) missing.Add("السعر");
            if (qi < 0) missing.Add("عدد اللواصق");
            Ui.Error(this,
                "يجب اختيار جميع الأعمدة قبل الاستيراد. لم تُحدَّد بعد:\n• " + string.Join("\n• ", missing));
            return;
        }

        bool replace = _replaceAll.Checked;
        if (replace && !Ui.Confirm(this,
                $"سيتم حذف جميع الأصناف الحالية نهائياً (عددها {ItemRepository.Count()}) واستبدالها بالبيانات المستوردة.\n" +
                "لا يمكن التراجع عن هذه العملية.\nهل تريد المتابعة؟",
                "تأكيد الحذف والاستبدال"))
            return;

        var list = new List<ImportRow>();
        foreach (var row in DataRows())
        {
            string Get(int idx) => idx >= 0 && idx < row.Length ? row[idx] : "";
            list.Add(new ImportRow
            {
                Code = Get(ci).Trim(),
                Name = Get(ni).Trim(),
                Price = pi >= 0 ? ImportService.ParseNumber(Get(pi)) : null,
                LabelCount = qi >= 0 ? ImportService.ParseInt(Get(qi)) : null
            });
        }

        Cursor = Cursors.WaitCursor;
        ImportResult res;
        try
        {
            res = ImportService.Apply(list, _dupUpdate.Checked, replace);
        }
        catch (Exception ex)
        {
            Cursor = Cursors.Default;
            Ui.Error(this, "فشل الاستيراد:\n" + ex.Message);
            return;
        }
        Cursor = Cursors.Default;

        if (_header.Checked) SaveMapping(ColumnNames());
        string prefix = replace ? "تم حذف الأصناف القديمة واستبدالها.\n\n" : "";
        Ui.Info(this,
            prefix + $"اكتمل الاستيراد.\nأصناف جديدة: {res.Added}\nتم تحديثها: {res.Updated}\nتم تجاهلها: {res.Skipped}");
        DialogResult = DialogResult.OK;
        Close();
    }
}
