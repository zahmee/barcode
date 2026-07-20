using System.Drawing.Printing;
using BarcodeLabels.Data;
using BarcodeLabels.Models;
using BarcodeLabels.Services;

namespace BarcodeLabels.Forms;

public class PrintQueueForm : Form
{
    class Line
    {
        public Item Item = null!;
        public string Code => Item.Code;
        public string Name => Item.Name;
        public double Price => Item.Price;
        public int Count { get; set; }
    }

    readonly List<Line> _lines;
    readonly DataGridView _grid = new();
    readonly ComboBox _templates = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    readonly ComboBox _printers = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
    readonly Label _info = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleRight,
        Font = new Font("Segoe UI", 10.5f),
        Padding = new Padding(4, 0, 4, 0)
    };
    readonly PictureBox _preview = new()
    {
        Dock = DockStyle.Fill,
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };
    readonly ProgressBar _progress = new() { Width = 220, Height = 22, Visible = false, Margin = new Padding(10, 8, 10, 8) };
    readonly Button _print = new() { Text = "طباعة", Width = 130, Height = 36 };
    readonly Button _previewBtn = new() { Text = "معاينة الطباعة", Width = 130, Height = 36 };
    readonly CheckBox _resetAfter = new()
    {
        Text = "تصفير عدد اللواصق بعد الطباعة",
        AutoSize = true,
        Margin = new Padding(18, 12, 8, 8)
    };

    List<LabelTemplate> _templateList = new();
    RenderContext _ctx = new();

    public PrintQueueForm(List<Item> items)
    {
        _lines = items.Select(i => new Line { Item = i, Count = Math.Max(1, i.LabelCount) }).ToList();

        Ui.Rtlize(this);
        Text = "طباعة اللواصق";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(980, 620);
        MinimumSize = new Size(860, 500);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel2
        };
        split.Panel1.Controls.Add(BuildGrid());
        split.Panel2.Controls.Add(_preview);
        split.Panel2.Controls.Add(new Label
        {
            Text = "معاينة اللاصق (بالمقاس الحقيقي نسبياً)",
            Dock = DockStyle.Top,
            Height = 26,
            TextAlign = ContentAlignment.MiddleCenter
        });
        Controls.Add(split);
        Controls.Add(BuildTopBar());
        Controls.Add(BuildInfoBar());
        Controls.Add(BuildBottomBar());

        Load += (_, _) =>
        {
            // ضبط قيود الفاصل بعد أن تأخذ النافذة حجمها الفعلي — ضبطها قبل ذلك يسبب خطأ
            split.Panel2MinSize = 260;
            split.SplitterDistance = Math.Max(split.Panel1MinSize, split.Width - 340);
            LoadCombos();
            UpdateInfo();
            UpdatePreview();
        };
    }

    Control BuildTopBar()
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 8, 12, 4), Tag = "soft-primary" };
        p.Controls.Add(new Label { Text = "القالب:", AutoSize = true, Margin = new Padding(6, 12, 3, 0) });
        p.Controls.Add(_templates);
        p.Controls.Add(new Label { Text = "الطابعة:", AutoSize = true, Margin = new Padding(16, 12, 3, 0) });
        p.Controls.Add(_printers);
        _templates.SelectedIndexChanged += (_, _) => { UpdateInfo(); UpdatePreview(); };
        return p;
    }

    Control BuildInfoBar()
    {
        var p = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(14, 0, 14, 0), Tag = "soft-primary" };
        p.Controls.Add(_info);
        return p;
    }

    Control BuildBottomBar()
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(12, 10, 12, 8), Tag = "soft-teal" };
        Ui.SuccessButton(_print);
        Ui.ButtonIcon(_print, "\uE749");
        Ui.ButtonIcon(_previewBtn, "\uE890");
        _print.Click += DoPrint;
        _previewBtn.Click += DoPreviewDialog;
        p.Controls.Add(_print);
        p.Controls.Add(_previewBtn);
        p.Controls.Add(_resetAfter);
        p.Controls.Add(_progress);
        return p;
    }

    DataGridView BuildGrid()
    {
        Ui.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.MultiSelect = false;

        _grid.Columns.Add(Ui.GridCol("Code", "رقم الصنف", 140));
        _grid.Columns.Add(Ui.GridCol("Name", "اسم الصنف", 200, fill: true));
        _grid.Columns.Add(Ui.GridCol("Price", "السعر", 90, format: "0.00"));
        _grid.Columns.Add(Ui.GridCol("Count", "عدد اللواصق", 110, readOnly: false));
        Ui.AddSerialColumn(_grid);

        _grid.DataSource = _lines;
        _grid.SelectionChanged += (_, _) => UpdatePreview();
        _grid.CellEndEdit += (_, _) => { UpdateInfo(); UpdatePreview(); };
        return _grid;
    }

    void LoadCombos()
    {
        _templateList = TemplateRepository.GetAll();
        _templates.Items.Clear();
        foreach (var t in _templateList) _templates.Items.Add(t.Name);
        if (_templateList.Count > 0)
        {
            int defIdx = _templateList.FindIndex(t => t.IsDefault);
            _templates.SelectedIndex = Math.Max(0, defIdx);
        }

        _printers.Items.Clear();
        foreach (string p in PrinterSettings.InstalledPrinters) _printers.Items.Add(p);
        string saved = SettingsRepository.Get("DefaultPrinter");
        if (saved.Length > 0 && _printers.Items.Contains(saved))
        {
            _printers.SelectedItem = saved;
        }
        else if (_printers.Items.Count > 0)
        {
            string sysDef = new PrinterSettings().PrinterName;
            _printers.SelectedItem = _printers.Items.Contains(sysDef) ? sysDef : _printers.Items[0];
        }

        _ctx = new RenderContext
        {
            StoreName = SettingsRepository.Get("StoreName"),
            Currency = SettingsRepository.Get("Currency")
        };
        _resetAfter.Checked = SettingsRepository.Get("ResetCountAfterPrint") == "1";
    }

    LabelTemplate? CurrentTemplate()
    {
        int i = _templates.SelectedIndex;
        return i >= 0 && i < _templateList.Count ? _templateList[i] : null;
    }

    Line? SelectedLine() =>
        _grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(r => r.DataBoundItem).OfType<Line>().FirstOrDefault()
        ?? _lines.FirstOrDefault();

    void UpdateInfo()
    {
        int items = _lines.Count(l => l.Count > 0);
        int total = _lines.Count;
        long labels = _lines.Sum(l => (long)Math.Max(0, l.Count));
        string itemsText = items == total ? items.ToString() : $"{items} من {total}";
        const string sep = "      •      ";

        string text = $"أصناف ستُطبع: {itemsText}{sep}إجمالي الملصقات: {labels}";
        var t = CurrentTemplate();
        if (t != null)
        {
            int pages = PrintService.EstimatePages(BuildJob(t, null));
            text += $"{sep}الصفحات المتوقعة: {pages}{sep}مقاس اللاصق: {t.WidthMm:0.##}×{t.HeightMm:0.##} مم";
        }
        _info.Text = text;
    }

    void UpdatePreview()
    {
        var line = SelectedLine();
        var t = CurrentTemplate();
        var old = _preview.Image;
        if (line == null || t == null)
        {
            _preview.Image = null;
        }
        else
        {
            try { _preview.Image = LabelRenderer.RenderPreview(line.Item, t, _ctx, 300); }
            catch { _preview.Image = null; }
        }
        old?.Dispose();
    }

    PrintJob BuildJob(LabelTemplate t, string? printer)
    {
        var job = new PrintJob
        {
            Template = t,
            StoreName = _ctx.StoreName,
            Currency = _ctx.Currency,
            PrinterName = printer
        };
        foreach (var l in _lines.Where(l => l.Count > 0))
            job.Lines.Add(new PrintLine(l.Item, l.Count));
        return job;
    }

    void DoPreviewDialog(object? sender, EventArgs e)
    {
        var t = CurrentTemplate();
        if (t == null) { Ui.Error(this, "لا يوجد قالب لاصق. أنشئ قالباً من شاشة القوالب أولاً."); return; }

        var job = BuildJob(t, _printers.SelectedItem as string);
        if (PrintService.TotalLabels(job) == 0) { Ui.Info(this, "إجمالي عدد اللواصق صفر."); return; }

        using var doc = PrintService.CreateDocument(job);
        using var dlg = new PrintPreviewDialog { Document = doc, Width = 900, Height = 650 };
        dlg.ShowDialog(this);
    }

    void DoPrint(object? sender, EventArgs e)
    {
        var t = CurrentTemplate();
        if (t == null) { Ui.Error(this, "لا يوجد قالب لاصق. أنشئ قالباً من شاشة القوالب أولاً."); return; }
        if (_printers.SelectedItem is not string printer || printer.Length == 0)
        {
            Ui.Error(this, "اختر الطابعة أولاً.");
            return;
        }

        var job = BuildJob(t, printer);
        int total = PrintService.TotalLabels(job);
        if (total == 0) { Ui.Info(this, "إجمالي عدد اللواصق صفر."); return; }

        _progress.Maximum = total;
        _progress.Value = 0;
        _progress.Visible = true;
        _print.Enabled = _previewBtn.Enabled = false;
        job.Progress = (done, _) => BeginInvoke(() =>
            _progress.Value = Math.Min(done, _progress.Maximum));

        Task.Run(() => PrintService.Print(job)).ContinueWith(task => BeginInvoke(() =>
        {
            _progress.Visible = false;
            _print.Enabled = _previewBtn.Enabled = true;
            if (task.IsFaulted)
            {
                Ui.Error(this, "فشلت الطباعة: " + task.Exception!.GetBaseException().Message);
            }
            else
            {
                SettingsRepository.Set("DefaultPrinter", printer);
                SettingsRepository.Set("ResetCountAfterPrint", _resetAfter.Checked ? "1" : "0");
                var ids = job.Lines.Select(l => l.Item.Id).Where(id => id > 0).Distinct().ToList();
                if (ids.Count > 0)
                {
                    ItemRepository.MarkPrinted(ids);
                    if (_resetAfter.Checked) ItemRepository.SetLabelCount(ids, 0);
                }
                Ui.Info(this, _resetAfter.Checked
                    ? $"تم إرسال {total} لاصق إلى الطابعة بنجاح، وصُفِّر عدد اللواصق للأصناف المطبوعة."
                    : $"تم إرسال {total} لاصق إلى الطابعة بنجاح.");
            }
        }));
    }
}
