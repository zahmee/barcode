using BarcodeLabels.Data;
using BarcodeLabels.Services.Import;

namespace BarcodeLabels.Forms;

public class ExternalDbForm : Form
{
    static readonly Dictionary<string, string> Hints = new()
    {
        ["SQL Server"] = @"Server=.\SQLEXPRESS;Database=PharmacyDb;Trusted_Connection=True;TrustServerCertificate=True",
        ["MySQL"] = "Server=localhost;Database=pharmacy;Uid=root;Pwd=****",
        ["Access"] = @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=C:\Data\pharmacy.accdb"
    };

    readonly ComboBox _provider = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    readonly TextBox _connection = new() { RightToLeft = RightToLeft.No };
    readonly TextBox _query = new()
    {
        Multiline = true,
        Height = 125,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        RightToLeft = RightToLeft.No,
        Font = new Font("Consolas", 10f)
    };
    readonly Label _hint = new()
    {
        AutoSize = true,
        ForeColor = Color.Gray,
        RightToLeft = RightToLeft.No,
        Font = new Font("Consolas", 8.5f),
        Margin = new Padding(3, 0, 3, 6)
    };

    public ExternalDbForm()
    {
        Ui.Rtlize(this);
        Text = "الربط المباشر بنظام خارجي";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 470);

        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddRow(t, "نوع قاعدة البيانات:", _provider);
        AddRow(t, "نص الاتصال:", _connection);
        AddRow(t, "", _hint);
        AddRow(t, "استعلام جلب الأصناف:", _query);
        AddRow(t, "", new Label
        {
            Text = "ملاحظة: يعمل الربط بوضع القراءة فقط، ثم تُستورد النتائج إلى قاعدة البرنامج مع شاشة مطابقة الأعمدة.",
            AutoSize = true,
            ForeColor = Color.Gray
        });

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(12), Tag = "soft-teal" };
        var test = new Button { Text = "اتصال واستيراد...", Width = 150, Height = 36 };
        var close = new Button { Text = "إغلاق", Width = 110, Height = 36, DialogResult = DialogResult.Cancel };
        Ui.TealButton(test);
        Ui.ButtonIcon(test, "\uE8F1");
        Ui.ButtonIcon(close, "\uE711");
        test.Click += TestAndImport;
        buttons.Controls.Add(test);
        buttons.Controls.Add(close);

        Controls.Add(t);
        Controls.Add(buttons);
        CancelButton = close;

        _provider.Items.AddRange(ExternalDbImporter.Providers);
        _provider.SelectedIndexChanged += (_, _) =>
            _hint.Text = "مثال: " + Hints.GetValueOrDefault(_provider.SelectedItem as string ?? "", "");

        Load += (_, _) => LoadValues();
    }

    static void AddRow(TableLayoutPanel t, string label, Control input)
    {
        int row = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 9, 3, 3) }, 0, row);
        input.Dock = DockStyle.Fill;
        t.Controls.Add(input, 1, row);
    }

    void LoadValues()
    {
        string provider = SettingsRepository.Get("ExtProvider", "SQL Server");
        _provider.SelectedIndex = Math.Max(0, Array.IndexOf(ExternalDbImporter.Providers, provider));
        _connection.Text = SettingsRepository.Get("ExtConnection");
        _query.Text = SettingsRepository.Get("ExtQuery", "SELECT Code, Name, Price, LabelCount FROM Items");
    }

    void SaveValues()
    {
        SettingsRepository.Set("ExtProvider", _provider.SelectedItem as string ?? "SQL Server");
        SettingsRepository.Set("ExtConnection", _connection.Text.Trim());
        SettingsRepository.Set("ExtQuery", _query.Text.Trim());
    }

    void TestAndImport(object? sender, EventArgs e)
    {
        string provider = _provider.SelectedItem as string ?? "SQL Server";
        string cs = _connection.Text.Trim();
        string sql = _query.Text.Trim();
        if (cs.Length == 0 || sql.Length == 0)
        {
            Ui.Error(this, "اكتب نص الاتصال والاستعلام أولاً.");
            return;
        }

        SaveValues();
        Cursor = Cursors.WaitCursor;
        try
        {
            var table = ExternalDbImporter.Query(provider, cs, sql);
            Cursor = Cursors.Default;
            if (table.Rows.Count == 0)
            {
                Ui.Info(this, "نجح الاتصال لكن الاستعلام لم يُرجع أي صفوف.");
                return;
            }
            using var f = new ImportForm(table);
            f.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Cursor = Cursors.Default;
            Ui.Error(this, "فشل الاتصال أو الاستعلام:\n" + ex.Message);
        }
    }
}
