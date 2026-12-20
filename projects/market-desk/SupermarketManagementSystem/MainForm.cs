using System.Data;
using System.Diagnostics;
using System.Drawing.Printing;
using Microsoft.Data.Sqlite;

namespace SupermarketManagementSystem;

public sealed class MainForm : Form
{
    private readonly AppDb _db;
    private readonly UserSession _session;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Appearance = TabAppearance.FlatButtons };
    private readonly List<CartItem> _cart = [];
    private DataGridView? _cartGrid;
    private Label? _totalLabel;
    private NumericUpDown? _cashReceived;
    private NumericUpDown? _cardAmount;
    private NumericUpDown? _discount;
    private ComboBox? _paymentMethod;
    private string _lastReceipt = "";

    public MainForm(AppDb db, UserSession session)
    {
        _db = db;
        _session = session;
        Text = $"Supermarket Management System - {session.FullName} ({session.RoleName})";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 760);

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(31, 41, 55) };
        header.Controls.Add(new Label
        {
            Text = "Supermarket Management System",
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 460,
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 0, 0)
        });
        header.Controls.Add(new Label
        {
            Text = $"{session.FullName} - {session.RoleName}",
            Dock = DockStyle.Right,
            AutoSize = false,
            Width = 320,
            ForeColor = Color.WhiteSmoke,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, 18, 0)
        });

        Controls.Add(_tabs);
        Controls.Add(header);

        BuildDashboard();
        if (!_session.IsCashier)
        {
            BuildCrudTab("Products", ProductQuery, ProductColumns(), SaveProduct, DeleteProduct);
            BuildCrudTab("Categories", "SELECT CategoryID, CategoryName, Description FROM Categories ORDER BY CategoryName", CategoryColumns(), SaveCategory, DeleteCategory);
            BuildCrudTab("Suppliers", "SELECT SupplierID, SupplierName, Phone, Email, Address, CompanyName FROM Suppliers ORDER BY SupplierName", SupplierColumns(), SaveSupplier, DeleteSupplier);
        }

        BuildSales();
        BuildStock();
        if (_session.IsAdmin || _session.IsManager)
        {
            BuildStaff();
            BuildReports();
        }

        BuildReceipts();

        if (_session.IsAdmin)
        {
            BuildSettings();
            BuildBackup();
        }
    }

    private void BuildDashboard()
    {
        var page = NewPage("Dashboard");
        var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 150, Padding = new Padding(12), AutoScroll = true };
        page.Controls.Add(cards);
        AddMetric(cards, "Today Sales", Money(ScalarDecimal("SELECT COALESCE(SUM(Total),0) FROM Sales WHERE date(SaleDate)=date('now') AND Status='Completed'")));
        AddMetric(cards, "This Month", Money(ScalarDecimal("SELECT COALESCE(SUM(Total),0) FROM Sales WHERE strftime('%Y-%m', SaleDate)=strftime('%Y-%m','now') AND Status='Completed'")));
        AddMetric(cards, "Low Stock", Convert.ToString(_db.Scalar("SELECT COUNT(*) FROM Products WHERE QuantityInStock <= CAST((SELECT SettingValue FROM Settings WHERE SettingKey='LowStockThreshold') AS REAL)")) ?? "0");
        AddMetric(cards, "Products", Convert.ToString(_db.Scalar("SELECT COUNT(*) FROM Products WHERE Status='Active'")) ?? "0");

        var alerts = Grid();
        alerts.DataSource = _db.Query(
            """
            SELECT Barcode, ProductName, QuantityInStock, Unit, ExpiryDate,
                   CASE
                       WHEN QuantityInStock <= 0 THEN 'Out of stock'
                       WHEN date(ExpiryDate) < date('now') THEN 'Expired'
                       WHEN date(ExpiryDate) <= date('now', '+' || (SELECT SettingValue FROM Settings WHERE SettingKey='NearExpiryDays') || ' day') THEN 'Near expiry'
                       ELSE 'Low stock'
                   END AS Alert
            FROM Products
            WHERE QuantityInStock <= CAST((SELECT SettingValue FROM Settings WHERE SettingKey='LowStockThreshold') AS REAL)
               OR date(ExpiryDate) <= date('now', '+' || (SELECT SettingValue FROM Settings WHERE SettingKey='NearExpiryDays') || ' day')
            ORDER BY Alert, ProductName
            """);
        page.Controls.Add(alerts);
    }

    private void BuildSales()
    {
        var page = NewPage("Sales / POS");
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(10), WrapContents = false };
        var search = new TextBox { Width = 300, PlaceholderText = "Scan barcode or search product name" };
        var qty = new NumericUpDown { Width = 90, DecimalPlaces = 3, Minimum = 0.001m, Maximum = 9999, Value = 1 };
        var add = new Button { Text = "Add", Width = 100, Height = 32 };
        var remove = new Button { Text = "Remove", Width = 100, Height = 32 };
        top.Controls.AddRange([new Label { Text = "Product", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, search, new Label { Text = "Qty", AutoSize = true, Padding = new Padding(12, 8, 0, 0) }, qty, add, remove]);

        _cartGrid = Grid();
        _cartGrid.AutoGenerateColumns = true;
        _cartGrid.DataSource = _cart.Select(CartRow).ToList();

        var payment = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 135, Padding = new Padding(10), ColumnCount = 10 };
        _discount = MoneyBox();
        _cashReceived = MoneyBox();
        _cardAmount = MoneyBox();
        _paymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
        _paymentMethod.Items.AddRange(["Cash", "Card", "Combined"]);
        _paymentMethod.SelectedIndex = 0;
        _paymentMethod.SelectedIndexChanged += (_, _) => RecalculateCart();
        _cashReceived.ValueChanged += (_, _) => RecalculateCart();
        _cardAmount.ValueChanged += (_, _) => RecalculateCart();
        _discount.ValueChanged += (_, _) => RecalculateCart();
        _totalLabel = new Label { Text = "Total: 0.00", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 14, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight };
        var pay = new Button { Text = "Save & Print", Height = 40, Dock = DockStyle.Fill };
        var clear = new Button { Text = "Cancel", Height = 40, Dock = DockStyle.Fill };

        AddPayment(payment, 0, "Payment", _paymentMethod);
        AddPayment(payment, 2, "Discount", _discount);
        AddPayment(payment, 4, "Cash", _cashReceived);
        AddPayment(payment, 6, "Card", _cardAmount);
        payment.Controls.Add(_totalLabel, 0, 1);
        payment.SetColumnSpan(_totalLabel, 7);
        payment.Controls.Add(pay, 7, 1);
        payment.Controls.Add(clear, 8, 1);

        add.Click += (_, _) => AddCartItem(search.Text, qty.Value);
        search.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { AddCartItem(search.Text, qty.Value); e.SuppressKeyPress = true; } };
        remove.Click += (_, _) => RemoveSelectedCartItem();
        clear.Click += (_, _) => { _cart.Clear(); RefreshCart(); };
        pay.Click += (_, _) => SaveAndPrint();

        page.Controls.Add(_cartGrid);
        page.Controls.Add(payment);
        page.Controls.Add(top);
    }

    private void BuildStock()
    {
        var page = NewPage("Stock");
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10) };
        var show = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        show.Items.AddRange(["All", "Low stock", "Out of stock", "Near expiry", "Expired", "History"]);
        show.SelectedIndex = 0;
        var grid = Grid();
        tools.Controls.AddRange([new Label { Text = "View", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, show]);
        page.Controls.Add(grid);
        page.Controls.Add(tools);
        show.SelectedIndexChanged += (_, _) => LoadStockGrid(grid, show.Text);
        LoadStockGrid(grid, "All");
    }

    private void BuildStaff()
    {
        BuildCrudTab("Staff", StaffQuery, StaffColumns(), SaveStaff, DeleteStaff);
    }

    private void BuildReports()
    {
        var page = NewPage("Reports");
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(10), WrapContents = false };
        var report = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
        report.Items.AddRange(["Daily sales", "Monthly sales", "Yearly sales", "Best-selling products", "Slow-selling products", "Stock report", "Expired products", "Profit report", "Cashier sales", "Payment methods"]);
        report.SelectedIndex = 0;
        var from = new DateTimePicker { Width = 130, Value = DateTime.Today.AddDays(-30) };
        var to = new DateTimePicker { Width = 130, Value = DateTime.Today };
        var load = new Button { Text = "Load", Width = 90, Height = 32 };
        var export = new Button { Text = "Export CSV", Width = 110, Height = 32 };
        var print = new Button { Text = "Print", Width = 90, Height = 32 };
        var grid = Grid();
        tools.Controls.AddRange([report, new Label { Text = "From", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, from, new Label { Text = "To", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, to, load, export, print]);
        page.Controls.Add(grid);
        page.Controls.Add(tools);
        load.Click += (_, _) => grid.DataSource = LoadReport(report.Text, from.Value, to.Value);
        export.Click += (_, _) => ExportGrid(grid);
        print.Click += (_, _) => PrintGrid(grid, report.Text);
        load.PerformClick();
    }

    private void BuildReceipts()
    {
        var page = NewPage("Receipts / Invoices");
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(10), WrapContents = false };
        var refresh = new Button { Text = "Refresh", Width = 90, Height = 32 };
        var print = new Button { Text = "Print Selected", Width = 120, Height = 32 };
        var grid = Grid();
        tools.Controls.AddRange([refresh, print]);
        page.Controls.Add(grid);
        page.Controls.Add(tools);

        void LoadReceipts()
        {
            grid.DataSource = _db.Query(
                """
                SELECT s.SaleID, s.SaleDate, u.FullName AS Cashier, s.PaymentMethod, s.Subtotal, s.VATTotal, s.Discount, s.Total, s.CashReceived, s.ChangeDue, s.Status
                FROM Sales s
                JOIN Users u ON u.UserID = s.UserID
                ORDER BY s.SaleID DESC
                LIMIT 250
                """);
        }

        refresh.Click += (_, _) => LoadReceipts();
        print.Click += (_, _) =>
        {
            if (grid.CurrentRow?.DataBoundItem is not DataRowView view) return;
            var saleId = Convert.ToInt32(view.Row["SaleID"]);
            PrintText(BuildReceiptFromSale(saleId), $"Receipt {saleId}");
        };
        LoadReceipts();
    }

    private void BuildSettings()
    {
        var page = NewPage("Settings");
        var grid = Grid();
        grid.DataSource = _db.Query("SELECT SettingKey, SettingValue FROM Settings ORDER BY SettingKey");
        var save = new Button { Text = "Save Settings", Dock = DockStyle.Top, Height = 40 };
        save.Click += (_, _) =>
        {
            if (grid.DataSource is not DataTable table) return;
            foreach (DataRow row in table.Rows)
            {
                _db.Execute("UPDATE Settings SET SettingValue=$value WHERE SettingKey=$key",
                    AppDb.P("$value", row["SettingValue"]),
                    AppDb.P("$key", row["SettingKey"]));
            }
            MessageBox.Show("Settings saved.");
        };
        page.Controls.Add(grid);
        page.Controls.Add(save);
    }

    private void BuildBackup()
    {
        var page = NewPage("Backup");
        var backup = new Button { Text = "Create Database Backup", Width = 240, Height = 42, Location = new Point(20, 20) };
        var openFolder = new Button { Text = "Open Database Folder", Width = 240, Height = 42, Location = new Point(20, 76) };
        var label = new Label { Text = _db.DatabasePath, AutoSize = true, Location = new Point(20, 138) };
        backup.Click += (_, _) =>
        {
            var backupPath = Path.Combine(Path.GetDirectoryName(_db.DatabasePath)!, $"supermarket-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db");
            File.Copy(_db.DatabasePath, backupPath, true);
            MessageBox.Show($"Backup created:\n{backupPath}");
        };
        openFolder.Click += (_, _) => Process.Start(new ProcessStartInfo("explorer.exe", Path.GetDirectoryName(_db.DatabasePath)!) { UseShellExecute = true });
        page.Controls.AddRange([backup, openFolder, label]);
    }

    private void BuildCrudTab(string title, string query, IReadOnlyList<ColumnSpec> columns, Action<DataRow> saveRow, Action<int> deleteRow)
    {
        var page = NewPage(title);
        var grid = Grid();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10) };
        var add = new Button { Text = "Add", Width = 90, Height = 32 };
        var save = new Button { Text = "Save", Width = 90, Height = 32 };
        var delete = new Button { Text = "Delete", Width = 90, Height = 32 };
        var refresh = new Button { Text = "Refresh", Width = 90, Height = 32 };
        buttons.Controls.AddRange([add, save, delete, refresh]);
        page.Controls.Add(grid);
        page.Controls.Add(buttons);

        void LoadData()
        {
            var table = _db.Query(query);
            grid.DataSource = table;
            foreach (var col in columns)
            {
                if (grid.Columns.Contains(col.Name))
                {
                    grid.Columns[col.Name]!.ReadOnly = col.ReadOnly;
                    grid.Columns[col.Name]!.HeaderText = col.Header;
                }
            }
        }

        add.Click += (_, _) =>
        {
            if (grid.DataSource is DataTable table)
            {
                table.Rows.Add(table.NewRow());
            }
        };
        save.Click += (_, _) =>
        {
            grid.EndEdit();
            if (grid.DataSource is not DataTable table) return;
            foreach (DataRow row in table.Rows)
            {
                if (row.RowState is DataRowState.Added or DataRowState.Modified)
                {
                    saveRow(row);
                }
            }
            LoadData();
            MessageBox.Show($"{title} saved.");
        };
        delete.Click += (_, _) =>
        {
            if (grid.CurrentRow?.DataBoundItem is not DataRowView view) return;
            var id = Convert.ToInt32(view.Row[0]);
            if (id > 0 && MessageBox.Show("Delete selected row?", title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                deleteRow(id);
                LoadData();
            }
        };
        refresh.Click += (_, _) => LoadData();
        LoadData();
    }

    private void AddCartItem(string term, decimal quantity)
    {
        if (string.IsNullOrWhiteSpace(term)) return;
        var table = _db.Query(
            """
            SELECT ProductID, Barcode, ProductName, SellingPrice, VAT, QuantityInStock
            FROM Products
            WHERE Status='Active' AND (Barcode=$term OR ProductName LIKE '%' || $term || '%')
            ORDER BY CASE WHEN Barcode=$term THEN 0 ELSE 1 END, ProductName
            LIMIT 1
            """,
            AppDb.P("$term", term.Trim()));
        if (table.Rows.Count == 0)
        {
            MessageBox.Show("Product not found.");
            return;
        }

        var row = table.Rows[0];
        var productId = Convert.ToInt32(row["ProductID"]);
        var existing = _cart.FirstOrDefault(i => i.ProductId == productId);
        if (existing == null)
        {
            _cart.Add(new CartItem
            {
                ProductId = productId,
                Barcode = Convert.ToString(row["Barcode"])!,
                ProductName = Convert.ToString(row["ProductName"])!,
                Quantity = quantity,
                UnitPrice = Convert.ToDecimal(row["SellingPrice"]),
                VatRate = Convert.ToDecimal(row["VAT"])
            });
        }
        else
        {
            existing.Quantity += quantity;
        }

        RefreshCart();
    }

    private void RemoveSelectedCartItem()
    {
        if (_cartGrid?.CurrentRow == null) return;
        var index = _cartGrid.CurrentRow.Index;
        if (index >= 0 && index < _cart.Count)
        {
            _cart.RemoveAt(index);
            RefreshCart();
        }
    }

    private void RefreshCart()
    {
        if (_cartGrid == null) return;
        _cartGrid.DataSource = _cart.Select(CartRow).ToList();
        RecalculateCart();
    }

    private void RecalculateCart()
    {
        if (_totalLabel == null) return;
        var subtotal = _cart.Sum(i => i.LineTotal);
        var discount = _discount?.Value ?? 0m;
        var total = Math.Max(0m, subtotal - discount);
        var cash = _cashReceived?.Value ?? 0m;
        var change = Math.Max(0m, cash - total);
        _totalLabel.Text = $"Subtotal: {Money(subtotal)}    Total: {Money(total)}    Change: {Money(change)}";
    }

    private void SaveAndPrint()
    {
        var subtotal = _cart.Sum(i => i.LineTotal);
        var discount = _discount?.Value ?? 0m;
        var total = Math.Max(0m, subtotal - discount);
        var cash = _cashReceived?.Value ?? 0m;
        var card = _cardAmount?.Value ?? 0m;
        var method = Convert.ToString(_paymentMethod?.SelectedItem) ?? "Cash";

        if (method == "Cash" && cash < total)
        {
            MessageBox.Show("Cash received is lower than total.");
            return;
        }

        if (method == "Card")
        {
            card = total;
            cash = 0;
        }

        if (method == "Combined" && cash + card < total)
        {
            MessageBox.Show("Combined payment is lower than total.");
            return;
        }

        var change = method == "Cash" || method == "Combined" ? Math.Max(0m, cash - total) : 0m;
        try
        {
            _db.SaveSale(_session, _cart, method, cash, card, discount, change);
            _lastReceipt = BuildReceipt(total, discount, cash, change);
            PrintText(_lastReceipt, "Receipt");
            _cart.Clear();
            RefreshCart();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Sale failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private string BuildReceipt(decimal total, decimal discount, decimal cash, decimal change)
    {
        var storeName = Convert.ToString(_db.Scalar("SELECT SettingValue FROM Settings WHERE SettingKey='SupermarketName'")) ?? "Supermarket";
        var address = Convert.ToString(_db.Scalar("SELECT SettingValue FROM Settings WHERE SettingKey='Address'")) ?? "";
        var fiscal = Convert.ToString(_db.Scalar("SELECT SettingValue FROM Settings WHERE SettingKey='FiscalNumber'")) ?? "";
        var lines = new List<string>
        {
            storeName,
            address,
            $"Fiscal No: {fiscal}",
            $"Date: {DateTime.Now:yyyy-MM-dd HH:mm}",
            $"Cashier: {_session.FullName}",
            new string('-', 36)
        };
        lines.AddRange(_cart.Select(i => $"{i.ProductName}\n  {i.Quantity:0.###} x {i.UnitPrice:0.00} = {i.LineTotal:0.00}"));
        lines.Add(new string('-', 36));
        lines.Add($"VAT: {_cart.Sum(i => i.VatAmount):0.00}");
        lines.Add($"Discount: {discount:0.00}");
        lines.Add($"TOTAL: {total:0.00}");
        lines.Add($"Cash: {cash:0.00}");
        lines.Add($"Change: {change:0.00}");
        return string.Join(Environment.NewLine, lines);
    }

    private string BuildReceiptFromSale(int saleId)
    {
        var sale = _db.Query(
            """
            SELECT s.*, u.FullName
            FROM Sales s
            JOIN Users u ON u.UserID=s.UserID
            WHERE s.SaleID=$sale
            """,
            AppDb.P("$sale", saleId));
        if (sale.Rows.Count == 0) return "Receipt not found.";

        var items = _db.Query(
            """
            SELECT p.ProductName, si.Quantity, si.UnitPrice, si.LineTotal, si.VAT
            FROM SaleItems si
            JOIN Products p ON p.ProductID=si.ProductID
            WHERE si.SaleID=$sale
            ORDER BY si.SaleItemID
            """,
            AppDb.P("$sale", saleId));

        var storeName = Convert.ToString(_db.Scalar("SELECT SettingValue FROM Settings WHERE SettingKey='SupermarketName'")) ?? "Supermarket";
        var address = Convert.ToString(_db.Scalar("SELECT SettingValue FROM Settings WHERE SettingKey='Address'")) ?? "";
        var fiscal = Convert.ToString(_db.Scalar("SELECT SettingValue FROM Settings WHERE SettingKey='FiscalNumber'")) ?? "";
        var row = sale.Rows[0];
        var lines = new List<string>
        {
            storeName,
            address,
            $"Fiscal No: {fiscal}",
            $"Receipt No: {saleId}",
            $"Date: {row["SaleDate"]}",
            $"Cashier: {row["FullName"]}",
            new string('-', 36)
        };

        foreach (DataRow item in items.Rows)
        {
            lines.Add($"{item["ProductName"]}\n  {Convert.ToDecimal(item["Quantity"]):0.###} x {Convert.ToDecimal(item["UnitPrice"]):0.00} = {Convert.ToDecimal(item["LineTotal"]):0.00}");
        }

        lines.Add(new string('-', 36));
        lines.Add($"VAT: {Convert.ToDecimal(row["VATTotal"]):0.00}");
        lines.Add($"Discount: {Convert.ToDecimal(row["Discount"]):0.00}");
        lines.Add($"TOTAL: {Convert.ToDecimal(row["Total"]):0.00}");
        lines.Add($"Cash: {Convert.ToDecimal(row["CashReceived"]):0.00}");
        lines.Add($"Change: {Convert.ToDecimal(row["ChangeDue"]):0.00}");
        return string.Join(Environment.NewLine, lines);
    }

    private void LoadStockGrid(DataGridView grid, string view)
    {
        grid.DataSource = view switch
        {
            "Low stock" => _db.Query("SELECT Barcode, ProductName, QuantityInStock, Unit FROM Products WHERE QuantityInStock <= CAST((SELECT SettingValue FROM Settings WHERE SettingKey='LowStockThreshold') AS REAL) ORDER BY QuantityInStock"),
            "Out of stock" => _db.Query("SELECT Barcode, ProductName, QuantityInStock, Unit FROM Products WHERE QuantityInStock <= 0 ORDER BY ProductName"),
            "Near expiry" => _db.Query("SELECT Barcode, ProductName, ExpiryDate, QuantityInStock FROM Products WHERE date(ExpiryDate) BETWEEN date('now') AND date('now', '+' || (SELECT SettingValue FROM Settings WHERE SettingKey='NearExpiryDays') || ' day') ORDER BY ExpiryDate"),
            "Expired" => _db.Query("SELECT Barcode, ProductName, ExpiryDate, QuantityInStock FROM Products WHERE date(ExpiryDate) < date('now') ORDER BY ExpiryDate"),
            "History" => _db.Query("SELECT sm.MovementDate, p.ProductName, sm.MovementType, sm.Quantity, sm.Notes FROM StockMovements sm JOIN Products p ON p.ProductID=sm.ProductID ORDER BY sm.MovementDate DESC"),
            _ => _db.Query("SELECT Barcode, ProductName, QuantityInStock, Unit, ExpiryDate, Status FROM Products ORDER BY ProductName")
        };
    }

    private DataTable LoadReport(string report, DateTime from, DateTime to)
    {
        var fromText = from.ToString("yyyy-MM-dd");
        var toText = to.ToString("yyyy-MM-dd");
        var range = "date(SaleDate) BETWEEN date($from) AND date($to)";
        return report switch
        {
            "Daily sales" => _db.Query($"SELECT date(SaleDate) AS Day, COUNT(*) AS Receipts, SUM(Total) AS Total FROM Sales WHERE {range} GROUP BY date(SaleDate) ORDER BY Day", AppDb.P("$from", fromText), AppDb.P("$to", toText)),
            "Monthly sales" => _db.Query("SELECT strftime('%Y-%m', SaleDate) AS Month, COUNT(*) AS Receipts, SUM(Total) AS Total FROM Sales GROUP BY strftime('%Y-%m', SaleDate) ORDER BY Month DESC"),
            "Yearly sales" => _db.Query("SELECT strftime('%Y', SaleDate) AS Year, COUNT(*) AS Receipts, SUM(Total) AS Total FROM Sales GROUP BY strftime('%Y', SaleDate) ORDER BY Year DESC"),
            "Best-selling products" => _db.Query($"SELECT p.ProductName, SUM(si.Quantity) AS Quantity, SUM(si.LineTotal) AS Total FROM SaleItems si JOIN Products p ON p.ProductID=si.ProductID JOIN Sales s ON s.SaleID=si.SaleID WHERE {range} GROUP BY p.ProductID ORDER BY Quantity DESC LIMIT 25", AppDb.P("$from", fromText), AppDb.P("$to", toText)),
            "Slow-selling products" => _db.Query("SELECT p.ProductName, COALESCE(SUM(si.Quantity),0) AS Quantity FROM Products p LEFT JOIN SaleItems si ON si.ProductID=p.ProductID GROUP BY p.ProductID ORDER BY Quantity, p.ProductName LIMIT 25"),
            "Stock report" => _db.Query("SELECT ProductName, QuantityInStock, Unit, SellingPrice, Status FROM Products ORDER BY ProductName"),
            "Expired products" => _db.Query("SELECT ProductName, ExpiryDate, QuantityInStock FROM Products WHERE date(ExpiryDate) < date('now') ORDER BY ExpiryDate"),
            "Profit report" => _db.Query($"SELECT p.ProductName, SUM(si.Quantity) AS Quantity, SUM((si.UnitPrice - p.PurchasePrice) * si.Quantity) AS Profit FROM SaleItems si JOIN Products p ON p.ProductID=si.ProductID JOIN Sales s ON s.SaleID=si.SaleID WHERE {range} GROUP BY p.ProductID ORDER BY Profit DESC", AppDb.P("$from", fromText), AppDb.P("$to", toText)),
            "Cashier sales" => _db.Query($"SELECT u.FullName AS Cashier, COUNT(s.SaleID) AS Receipts, SUM(s.Total) AS Total FROM Sales s JOIN Users u ON u.UserID=s.UserID WHERE {range} GROUP BY u.UserID ORDER BY Total DESC", AppDb.P("$from", fromText), AppDb.P("$to", toText)),
            "Payment methods" => _db.Query($"SELECT PaymentMethod, COUNT(*) AS Payments, SUM(Amount) AS Total FROM Payments p JOIN Sales s ON s.SaleID=p.SaleID WHERE {range} GROUP BY PaymentMethod", AppDb.P("$from", fromText), AppDb.P("$to", toText)),
            _ => new DataTable()
        };
    }

    private void SaveProduct(DataRow row)
    {
        var id = RowInt(row, "ProductID");
        var sql = id == 0
            ? """
              INSERT INTO Products (Barcode, ProductName, CategoryID, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierID, VAT, Status)
              VALUES ($barcode, $name, $category, $purchase, $selling, $qty, $unit, $expiry, $supplier, $vat, $status)
              """
            : """
              UPDATE Products SET Barcode=$barcode, ProductName=$name, CategoryID=$category, PurchasePrice=$purchase,
              SellingPrice=$selling, QuantityInStock=$qty, Unit=$unit, ExpiryDate=$expiry, SupplierID=$supplier, VAT=$vat, Status=$status
              WHERE ProductID=$id
              """;
        _db.Execute(sql,
            AppDb.P("$id", id),
            AppDb.P("$barcode", row["Barcode"]),
            AppDb.P("$name", row["ProductName"]),
            AppDb.P("$category", EmptyToNull(row["CategoryID"])),
            AppDb.P("$purchase", EmptyToZero(row["PurchasePrice"])),
            AppDb.P("$selling", EmptyToZero(row["SellingPrice"])),
            AppDb.P("$qty", EmptyToZero(row["QuantityInStock"])),
            AppDb.P("$unit", EmptyToDefault(row["Unit"], "piece")),
            AppDb.P("$expiry", EmptyToNull(row["ExpiryDate"])),
            AppDb.P("$supplier", EmptyToNull(row["SupplierID"])),
            AppDb.P("$vat", EmptyToZero(row["VAT"])),
            AppDb.P("$status", EmptyToDefault(row["Status"], "Active")));
    }

    private void DeleteProduct(int id) => _db.Execute("DELETE FROM Products WHERE ProductID=$id", AppDb.P("$id", id));

    private void SaveCategory(DataRow row)
    {
        var id = RowInt(row, "CategoryID");
        _db.Execute(id == 0 ? "INSERT INTO Categories (CategoryName, Description) VALUES ($name, $description)" : "UPDATE Categories SET CategoryName=$name, Description=$description WHERE CategoryID=$id",
            AppDb.P("$id", id), AppDb.P("$name", row["CategoryName"]), AppDb.P("$description", row["Description"]));
    }

    private void DeleteCategory(int id) => _db.Execute("DELETE FROM Categories WHERE CategoryID=$id", AppDb.P("$id", id));

    private void SaveSupplier(DataRow row)
    {
        var id = RowInt(row, "SupplierID");
        _db.Execute(id == 0 ? "INSERT INTO Suppliers (SupplierName, Phone, Email, Address, CompanyName) VALUES ($name,$phone,$email,$address,$company)" : "UPDATE Suppliers SET SupplierName=$name, Phone=$phone, Email=$email, Address=$address, CompanyName=$company WHERE SupplierID=$id",
            AppDb.P("$id", id), AppDb.P("$name", row["SupplierName"]), AppDb.P("$phone", row["Phone"]), AppDb.P("$email", row["Email"]), AppDb.P("$address", row["Address"]), AppDb.P("$company", row["CompanyName"]));
    }

    private void DeleteSupplier(int id) => _db.Execute("DELETE FROM Suppliers WHERE SupplierID=$id", AppDb.P("$id", id));

    private void SaveStaff(DataRow row)
    {
        var id = RowInt(row, "StaffID");
        _db.Execute(id == 0 ? "INSERT INTO Staff (FirstName, LastName, RoleID, Phone, Email, Salary, WorkSchedule, Status, Username, PasswordHash) VALUES ($first,$last,$role,$phone,$email,$salary,$schedule,$status,$username,$password)" : "UPDATE Staff SET FirstName=$first, LastName=$last, RoleID=$role, Phone=$phone, Email=$email, Salary=$salary, WorkSchedule=$schedule, Status=$status, Username=$username WHERE StaffID=$id",
            AppDb.P("$id", id), AppDb.P("$first", row["FirstName"]), AppDb.P("$last", row["LastName"]), AppDb.P("$role", EmptyToDefault(row["RoleID"], 3)), AppDb.P("$phone", row["Phone"]), AppDb.P("$email", row["Email"]), AppDb.P("$salary", EmptyToZero(row["Salary"])), AppDb.P("$schedule", row["WorkSchedule"]), AppDb.P("$status", EmptyToDefault(row["Status"], "Active")), AppDb.P("$username", row["Username"]), AppDb.P("$password", AppDb.HashPassword("change123")));
    }

    private void DeleteStaff(int id) => _db.Execute("DELETE FROM Staff WHERE StaffID=$id", AppDb.P("$id", id));

    private TabPage NewPage(string title)
    {
        var page = new TabPage(title) { Padding = new Padding(8) };
        _tabs.TabPages.Add(page);
        return page;
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AllowUserToDeleteRows = false,
        BackgroundColor = Color.White
    };

    private static NumericUpDown MoneyBox() => new() { Width = 100, DecimalPlaces = 2, Maximum = 999999, Minimum = 0 };
    private static string Money(decimal value) => $"{value:0.00} EUR";
    private decimal ScalarDecimal(string sql) => Convert.ToDecimal(_db.Scalar(sql) ?? 0m);

    private static void AddMetric(Control parent, string title, string value)
    {
        var panel = new Panel { Width = 230, Height = 95, Margin = new Padding(8), BackColor = Color.FromArgb(243, 244, 246) };
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 35, Padding = new Padding(12, 10, 0, 0), ForeColor = Color.DimGray });
        panel.Controls.Add(new Label { Text = value, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 16, FontStyle.Bold), Padding = new Padding(12, 0, 0, 0) });
        parent.Controls.Add(panel);
    }

    private static void AddPayment(TableLayoutPanel panel, int column, string label, Control control)
    {
        panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, 0);
        panel.Controls.Add(control, column + 1, 0);
    }

    private static object CartRow(CartItem item) => new
    {
        item.Barcode,
        item.ProductName,
        item.Quantity,
        UnitPrice = item.UnitPrice,
        VAT = item.VatRate,
        Total = item.LineTotal
    };

    private static int RowInt(DataRow row, string column) => row[column] == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(row[column])) ? 0 : Convert.ToInt32(row[column]);
    private static object? EmptyToNull(object value) => value == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(value)) ? null : value;
    private static object EmptyToZero(object value) => value == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(value)) ? 0 : value;
    private static object EmptyToDefault(object value, object fallback) => value == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(value)) ? fallback : value;

    private static void ExportGrid(DataGridView grid)
    {
        using var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = "report.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var lines = new List<string>();
        lines.Add(string.Join(",", grid.Columns.Cast<DataGridViewColumn>().Select(c => Quote(c.HeaderText))));
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            lines.Add(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c => Quote(Convert.ToString(c.Value) ?? ""))));
        }
        File.WriteAllLines(dialog.FileName, lines);
    }

    private static string Quote(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private static void PrintGrid(DataGridView grid, string title)
    {
        var lines = new List<string> { title, new string('-', 80) };
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            lines.Add(string.Join(" | ", row.Cells.Cast<DataGridViewCell>().Select(c => Convert.ToString(c.Value))));
        }
        PrintText(string.Join(Environment.NewLine, lines), title);
    }

    private static void PrintText(string text, string title)
    {
        var doc = new PrintDocument { DocumentName = title };
        doc.PrintPage += (_, e) => e.Graphics?.DrawString(text, new Font("Consolas", 10), Brushes.Black, new RectangleF(20, 20, e.MarginBounds.Width, e.MarginBounds.Height));
        using var preview = new PrintPreviewDialog { Document = doc, Width = 900, Height = 700 };
        preview.ShowDialog();
    }

    private static IReadOnlyList<ColumnSpec> ProductColumns() => [new("ProductID", "ID", true)];
    private static IReadOnlyList<ColumnSpec> CategoryColumns() => [new("CategoryID", "ID", true)];
    private static IReadOnlyList<ColumnSpec> SupplierColumns() => [new("SupplierID", "ID", true)];
    private static IReadOnlyList<ColumnSpec> StaffColumns() => [new("StaffID", "ID", true)];

    private const string ProductQuery =
        """
        SELECT ProductID, Barcode, ProductName, CategoryID, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierID, VAT, Status
        FROM Products ORDER BY ProductName
        """;

    private const string StaffQuery =
        """
        SELECT StaffID, FirstName, LastName, RoleID, Phone, Email, Salary, WorkSchedule, Status, Username
        FROM Staff ORDER BY LastName, FirstName
        """;
}

public sealed record ColumnSpec(string Name, string Header, bool ReadOnly);
