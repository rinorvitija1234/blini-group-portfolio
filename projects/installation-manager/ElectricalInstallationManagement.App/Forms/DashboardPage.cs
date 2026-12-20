using System.Data;
using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.UI;

namespace ElectricalInstallationManagement.App.Forms;

public sealed class DashboardPage : UserControl
{
    private readonly SqlDatabase _database;
    private readonly TableLayoutPanel _cards = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
    private readonly DataGridView _invoiceGrid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };
    private readonly FlowLayoutPanel _projectList = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
    private readonly FlowLayoutPanel _stockList = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
    private readonly Label _emptyInvoices = new()
    {
        Text = "Ende nuk ka fatura.\nKur te krijohen faturat, do shfaqen ketu me statusin e pageses.",
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        ForeColor = AppTheme.Muted,
        Font = AppTheme.TitleFont,
        Visible = false
    };

    public DashboardPage(SqlDatabase database)
    {
        _database = database;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Page;

        var header = BuildHeader();
        var cardsHost = new Panel { Dock = DockStyle.Top, Height = 148, BackColor = AppTheme.Page, Padding = new Padding(0, 16, 0, 16) };
        for (var i = 0; i < 4; i++)
        {
            _cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }
        _cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cardsHost.Controls.Add(_cards);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = AppTheme.Page };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        body.Controls.Add(BuildInvoicesPanel(), 0, 0);
        body.Controls.Add(BuildSidePanel(), 1, 0);

        Controls.Add(body);
        Controls.Add(cardsHost);
        Controls.Add(header);

        StyleGrid();
        _ = LoadAsync();
    }

    private Control BuildHeader()
    {
        var header = AppTheme.Card(18);
        header.Dock = DockStyle.Top;
        header.Height = 92;

        var refresh = AppTheme.PrimaryButton("Rifresko");
        refresh.Width = 110;
        refresh.Dock = DockStyle.Right;
        refresh.Margin = new Padding(0);
        refresh.Click += async (_, _) => await LoadAsync();

        var title = new Label
        {
            Text = "Dashboard",
            Dock = DockStyle.Top,
            Height = 38,
            Font = new Font("Segoe UI Semibold", 22F),
            ForeColor = AppTheme.Text
        };

        var subtitle = new Label
        {
            Text = "Pasqyra e shpejte per kliente, projekte, pagesa dhe borxhe.",
            Dock = DockStyle.Fill,
            ForeColor = AppTheme.Muted,
            Font = AppTheme.NormalFont
        };

        header.Controls.Add(subtitle);
        header.Controls.Add(title);
        header.Controls.Add(refresh);
        return header;
    }

    private Control BuildInvoicesPanel()
    {
        var panel = AppTheme.Card(0);
        panel.Dock = DockStyle.Fill;
        panel.Margin = new Padding(0, 0, 16, 0);

        var title = new Label
        {
            Text = "Faturat e fundit",
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 12, 16, 0),
            Font = AppTheme.TitleFont,
            ForeColor = AppTheme.Text
        };

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = AppTheme.Border };
        gridHost.Controls.Add(_invoiceGrid);
        gridHost.Controls.Add(_emptyInvoices);

        panel.Controls.Add(gridHost);
        panel.Controls.Add(title);
        return panel;
    }

    private Control BuildSidePanel()
    {
        var side = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = AppTheme.Page };
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        side.Controls.Add(BuildListCard("Projekte aktive", _projectList), 0, 0);
        side.Controls.Add(BuildListCard("Stok i ulet", _stockList), 0, 1);
        return side;
    }

    private static Control BuildListCard(string title, Control content)
    {
        var card = AppTheme.Card(0);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 14);
        card.Controls.Add(content);
        card.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 12, 16, 0),
            Font = AppTheme.TitleFont,
            ForeColor = AppTheme.Text
        });
        return card;
    }

    private void StyleGrid()
    {
        _invoiceGrid.BackgroundColor = AppTheme.Surface;
        _invoiceGrid.BorderStyle = BorderStyle.None;
        _invoiceGrid.GridColor = AppTheme.Border;
        _invoiceGrid.EnableHeadersVisualStyles = false;
        _invoiceGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _invoiceGrid.ColumnHeadersHeight = 42;
        _invoiceGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        _invoiceGrid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.Text;
        _invoiceGrid.ColumnHeadersDefaultCellStyle.Font = AppTheme.TitleFont;
        _invoiceGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        _invoiceGrid.DefaultCellStyle.BackColor = AppTheme.Surface;
        _invoiceGrid.DefaultCellStyle.ForeColor = AppTheme.Text;
        _invoiceGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        _invoiceGrid.DefaultCellStyle.SelectionForeColor = AppTheme.Text;
        _invoiceGrid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        _invoiceGrid.RowTemplate.Height = 40;
        _invoiceGrid.AlternatingRowsDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
        _invoiceGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.Value is null || _invoiceGrid.Columns[e.ColumnIndex].HeaderText != "Status")
            {
                return;
            }

            var text = Convert.ToString(e.Value) ?? "";
            var style = _invoiceGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].Style;
            style.Font = AppTheme.TitleFont;
            style.ForeColor = text.Contains("Pa paguar", StringComparison.OrdinalIgnoreCase)
                ? AppTheme.Danger
                : text.Contains("Pjeserisht", StringComparison.OrdinalIgnoreCase)
                    ? AppTheme.Warning
                    : AppTheme.Success;
        };
    }

    private async Task LoadAsync()
    {
        _cards.Controls.Clear();
        var stats = await _database.QueryAsync("""
            SELECT
                (SELECT COUNT(*) FROM Clients) AS Clients,
                (SELECT COUNT(*) FROM Projects WHERE Status IN ('Ne pritje','Duke u punuar')) AS ActiveProjects,
                (SELECT COALESCE(SUM(BalanceDue),0) FROM Invoices) AS Debt,
                (SELECT COALESCE(SUM(Amount),0) FROM Payments WHERE MONTH(PaymentDate)=MONTH(GETDATE()) AND YEAR(PaymentDate)=YEAR(GETDATE())) AS MonthlyPaid
            """);

        var row = stats.Rows[0];
        AddCard(0, "Kliente", row["Clients"].ToString() ?? "0", "Te regjistruar", AppTheme.Accent);
        AddCard(1, "Projekte aktive", row["ActiveProjects"].ToString() ?? "0", "Ne pritje / ne pune", AppTheme.Warning);
        AddCard(2, "Borxhe", $"{Convert.ToDecimal(row["Debt"]):N2}", "Shuma e mbetur", AppTheme.Danger);
        AddCard(3, "Pagesa mujore", $"{Convert.ToDecimal(row["MonthlyPaid"]):N2}", "Arketuar kete muaj", AppTheme.Success);

        var invoices = await _database.QueryAsync("""
            SELECT TOP 20 i.InvoiceNumber AS Fatura, c.FullName AS Klienti, i.InvoiceDate AS Data,
                   i.TotalAmount AS Totali, i.PaidAmount AS Paguar, i.BalanceDue AS Borxhi, i.Status
            FROM Invoices i
            INNER JOIN Clients c ON c.ClientId = i.ClientId
            ORDER BY i.InvoiceDate DESC
            """);
        _invoiceGrid.DataSource = invoices;
        _invoiceGrid.Visible = invoices.Rows.Count > 0;
        _emptyInvoices.Visible = invoices.Rows.Count == 0;

        foreach (DataGridViewColumn column in _invoiceGrid.Columns)
        {
            if (column.ValueType == typeof(decimal))
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                column.DefaultCellStyle.Format = "N2";
            }
            else if (column.ValueType == typeof(DateTime))
            {
                column.DefaultCellStyle.Format = "dd.MM.yyyy";
            }
        }

        await LoadProjectsAsync();
        await LoadStockAsync();
    }

    private void AddCard(int column, string title, string value, string caption, Color accent)
    {
        var panel = AppTheme.Card(16);
        panel.Dock = DockStyle.Fill;
        panel.Margin = new Padding(column == 0 ? 0 : 8, 0, column == 3 ? 0 : 8, 0);

        var accentBar = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accent };
        var valueLabel = new Label { Text = value, Dock = DockStyle.Top, Height = 42, Font = new Font("Segoe UI Semibold", 23F), ForeColor = AppTheme.Text };
        var titleLabel = new Label { Text = title, Dock = DockStyle.Top, Height = 26, Font = AppTheme.TitleFont, ForeColor = AppTheme.Text };
        var captionLabel = new Label { Text = caption, Dock = DockStyle.Fill, ForeColor = AppTheme.Muted };

        panel.Controls.Add(captionLabel);
        panel.Controls.Add(valueLabel);
        panel.Controls.Add(titleLabel);
        panel.Controls.Add(accentBar);
        _cards.Controls.Add(panel, column, 0);
    }

    private async Task LoadProjectsAsync()
    {
        _projectList.Controls.Clear();
        var projects = await _database.QueryAsync("""
            SELECT TOP 6 ProjectName, Status, TotalPrice
            FROM Projects
            WHERE Status IN ('Ne pritje','Duke u punuar')
            ORDER BY StartDate DESC
            """);

        if (projects.Rows.Count == 0)
        {
            AddListItem(_projectList, "Nuk ka projekte aktive", "Krijo projektin e pare nga moduli Projektet.", AppTheme.Muted);
            return;
        }

        foreach (DataRow project in projects.Rows)
        {
            AddListItem(_projectList, Convert.ToString(project["ProjectName"]) ?? "", Convert.ToString(project["Status"]) ?? "", AppTheme.Warning);
        }
    }

    private async Task LoadStockAsync()
    {
        _stockList.Controls.Clear();
        var materials = await _database.QueryAsync("""
            SELECT TOP 6 MaterialName, QuantityInStock
            FROM Materials
            WHERE QuantityInStock <= 10
            ORDER BY QuantityInStock ASC
            """);

        if (materials.Rows.Count == 0)
        {
            AddListItem(_stockList, "Stoku eshte ne rregull", "Nuk ka materiale nen minimum.", AppTheme.Success);
            return;
        }

        foreach (DataRow material in materials.Rows)
        {
            AddListItem(_stockList, Convert.ToString(material["MaterialName"]) ?? "", $"{Convert.ToDecimal(material["QuantityInStock"]):N2} ne depo", AppTheme.Danger);
        }
    }

    private static void AddListItem(FlowLayoutPanel list, string title, string subtitle, Color accent)
    {
        var item = new Panel { Width = 420, Height = 66, BackColor = AppTheme.SurfaceAlt, Padding = new Padding(14, 8, 10, 8), Margin = new Padding(12, 0, 12, 8) };
        item.Controls.Add(new Label { Text = subtitle, Dock = DockStyle.Fill, ForeColor = AppTheme.Muted });
        item.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 24, Font = AppTheme.TitleFont, ForeColor = AppTheme.Text });
        item.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent });
        list.Controls.Add(item);
    }
}
