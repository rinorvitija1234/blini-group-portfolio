using Microsoft.Data.Sqlite;

namespace RestaurantPOS;

public sealed class MainForm : Form
{
    private static readonly Color Background = Color.FromArgb(241, 244, 248);
    private static readonly Color Sidebar = Color.FromArgb(17, 24, 39);
    private static readonly Color SidebarActive = Color.FromArgb(20, 184, 166);
    private static readonly Color Surface = Color.White;
    private static readonly Color Border = Color.FromArgb(218, 225, 235);
    private static readonly Color Ink = Color.FromArgb(23, 32, 42);
    private static readonly Color Muted = Color.FromArgb(90, 103, 121);
    private static readonly Color Accent = Color.FromArgb(15, 118, 110);
    private static readonly Color Warning = Color.FromArgb(180, 83, 9);
    private static readonly Color Danger = Color.FromArgb(180, 35, 24);

    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Padding = new Point(0, 0), Appearance = TabAppearance.FlatButtons, ItemSize = new Size(0, 1), SizeMode = TabSizeMode.Fixed };
    private readonly FlowLayoutPanel _nav = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 18, 12, 12), BackColor = Sidebar };
    private readonly Label _pageTitle = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold), ForeColor = Ink };
    private readonly TabPage _posTab = new("POS");
    private readonly TabPage _menuTab = new("Menu");
    private readonly TabPage _reportsTab = new("Raporte");
    private readonly TabPage _invoicesTab = new("Faturat");
    private readonly TabPage _logsTab = new("Log");
    private readonly TabPage _adminTab = new("Siguri/Backup");
    private readonly FlowLayoutPanel _tables = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), WrapContents = true };
    private readonly FlowLayoutPanel _items = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), WrapContents = true };
    private readonly DataGridView _orderLines = Grid();
    private readonly ComboBox _categories = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _moveTables = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly Label _orderTitle = new() { Text = "Zgjidh tavolinen", Font = new Font("Segoe UI", 13, FontStyle.Bold), Height = 38, Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _totals = new() { Height = 120, Dock = DockStyle.Bottom, Font = new Font("Segoe UI", 10), Padding = new Padding(8) };
    private readonly NumericUpDown _discount = MoneyInput();
    private readonly NumericUpDown _paid = MoneyInput();
    private readonly Timer _refreshTimer = new() { Interval = 5000 };
    private DataGridView? _menuGrid;
    private ComboBox? _menuCategory;
    private DataGridView? _reportGrid;
    private DateTimePicker? _reportStart;
    private DateTimePicker? _reportEnd;
    private DataGridView? _invoiceGrid;
    private DataGridView? _logGrid;
    private DataGridView? _staffGrid;
    private TextBox? _restaurantName;
    private TextBox? _restaurantAddress;
    private TextBox? _restaurantPhone;
    private ComboBox? _receiptPrinter;
    private ComboBox? _kitchenPrinter;
    private ComboBox? _barPrinter;
    private long? _currentOrderId;

    public MainForm()
    {
        Text = $"Restaurant POS - {Session.CurrentUser.FullName} ({Session.CurrentUser.Role})";
        Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        BackColor = Background;
        Width = 1440;
        Height = 860;
        MinimumSize = new Size(1150, 700);
        StartPosition = FormStartPosition.CenterScreen;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _tabs.TabPages.Add(_posTab);
        _tabs.TabPages.Add(_menuTab);
        if (Session.CurrentUser.CanManage)
        {
            _tabs.TabPages.Add(_reportsTab);
            _tabs.TabPages.Add(_invoicesTab);
            _tabs.TabPages.Add(_logsTab);
            if (Session.CurrentUser.IsAdmin) _tabs.TabPages.Add(_adminTab);
        }
        BuildShell();
        BuildPos();
        BuildMenu();
        BuildReports();
        BuildInvoices();
        BuildLogs();
        BuildAdmin();
        LoadAll();
        SelectPage(_posTab);
        _refreshTimer.Tick += (_, _) => RefreshCurrentPage();
        _refreshTimer.Start();
    }

    private void BuildShell()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Background };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var brand = new Label
        {
            Text = "Restaurant POS\nMenaxhim restoranti",
            Dock = DockStyle.Top,
            Height = 86,
            ForeColor = Color.White,
            BackColor = Sidebar,
            Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
            Padding = new Padding(18, 18, 12, 0)
        };
        var side = new Panel { Dock = DockStyle.Fill, BackColor = Sidebar };
        side.Controls.Add(_nav);
        side.Controls.Add(brand);
        root.Controls.Add(side, 0, 0);

        AddNav("POS", _posTab);
        AddNav("Menu", _menuTab);
        if (Session.CurrentUser.CanManage)
        {
            AddNav("Raporte", _reportsTab);
            AddNav("Faturat", _invoicesTab);
            AddNav("Log", _logsTab);
            if (Session.CurrentUser.IsAdmin) AddNav("Siguri/Backup", _adminTab);
        }

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = Background };
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(body, 1, 0);

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(18, 10, 18, 10), BackColor = Surface };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        var refreshSql = ActionButton("Rifresko SQL", Color.FromArgb(37, 99, 235), 118);
        var user = new Label
        {
            Text = $"{Session.CurrentUser.FullName}  |  {Session.CurrentUser.Role}",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 10F)
        };
        refreshSql.Click += (_, _) => RefreshCurrentPage();
        header.Controls.Add(_pageTitle, 0, 0);
        header.Controls.Add(refreshSql, 1, 0);
        header.Controls.Add(user, 2, 0);
        body.Controls.Add(header, 0, 0);
        body.Controls.Add(_tabs, 0, 1);
    }

    private void AddNav(string text, TabPage page)
    {
        var button = new Button
        {
            Text = text,
            Tag = page,
            Width = 198,
            Height = 46,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 8),
            FlatStyle = FlatStyle.Flat,
            BackColor = Sidebar,
            ForeColor = Color.FromArgb(226, 232, 240),
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold)
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(31, 41, 55);
        button.Click += (_, _) => SelectPage(page);
        _nav.Controls.Add(button);
    }

    private void SelectPage(TabPage page)
    {
        _tabs.SelectedTab = page;
        _pageTitle.Text = page.Text;
        foreach (Control control in _nav.Controls)
        {
            if (control is not Button button) continue;
            var active = ReferenceEquals(button.Tag, page);
            button.BackColor = active ? SidebarActive : Sidebar;
            button.ForeColor = active ? Color.White : Color.FromArgb(226, 232, 240);
        }
        RefreshCurrentPage();
    }

    private void RefreshCurrentPage()
    {
        try
        {
            if (_tabs.SelectedTab == _posTab)
            {
                LoadTables();
                LoadItems();
                if (_currentOrderId.HasValue)
                {
                    using var db = Database.Open();
                    var exists = Database.Rows(db, "SELECT id FROM orders WHERE id=$id AND status='open'", ("$id", _currentOrderId.Value)).Any();
                    if (exists) LoadOrder(_currentOrderId.Value);
                    else ClearCurrentOrder();
                }
            }
            else if (_tabs.SelectedTab == _menuTab) LoadMenuGrid();
            else if (_tabs.SelectedTab == _reportsTab) LoadReportGrid();
            else if (_tabs.SelectedTab == _invoicesTab) LoadInvoiceGrid();
            else if (_tabs.SelectedTab == _logsTab) LoadLogGrid();
            else if (_tabs.SelectedTab == _adminTab) { LoadStaffGrid(); LoadSettings(); }
        }
        catch
        {
            // UI refresh should never crash the cashier screen; explicit actions still show errors.
        }
    }

    private void BuildPos()
    {
        _posTab.BackColor = Background;
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(18),
            BackColor = Background
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _posTab.Controls.Add(layout);

        layout.Controls.Add(PanelWithTitle("Tavolinat", _tables), 0, 0);

        var itemPanel = new Panel { Dock = DockStyle.Fill };
        itemPanel.Controls.Add(_items);
        itemPanel.Controls.Add(new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(10, 8, 10, 4),
            Controls = { new Label { Text = "Kategori", AutoSize = true, ForeColor = Muted, Padding = new Padding(0, 8, 0, 0) }, _categories }
        });
        layout.Controls.Add(PanelWithTitle("Artikujt", itemPanel), 1, 0);

        var orderPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10), BackColor = Surface };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 122, Padding = new Padding(0, 12, 0, 0), WrapContents = true };
        var move = ActionButton("Nderro tavolinen", Warning, 158);
        var print = ActionButton("Printo faturen", Color.FromArgb(37, 99, 235), 142);
        var kitchen = ActionButton("Kuzhine", Color.FromArgb(79, 70, 229), 96);
        var bar = ActionButton("Bar", Color.FromArgb(8, 145, 178), 76);
        var close = ActionButton("Mbyll porosine", Accent, 142);
        var cancel = ActionButton("Anulo", Danger, 96);
        buttons.Controls.AddRange(new Control[] { _moveTables, move, print, kitchen, bar, close });
        if (Session.CurrentUser.CanManage) buttons.Controls.Add(cancel);
        var moneyPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(0, 12, 0, 0), WrapContents = false, BackColor = Surface };
        moneyPanel.Controls.AddRange(new Control[]
        {
            new Label { Text = "Zbritje", AutoSize = true, ForeColor = Muted, Padding = new Padding(0, 8, 0, 0) },
            _discount,
            new Label { Text = "Paguar", AutoSize = true, ForeColor = Muted, Padding = new Padding(12, 8, 0, 0) },
            _paid
        });
        orderPanel.Controls.Add(_orderLines);
        orderPanel.Controls.Add(buttons);
        orderPanel.Controls.Add(moneyPanel);
        orderPanel.Controls.Add(_totals);
        orderPanel.Controls.Add(_orderTitle);
        layout.Controls.Add(PanelWithTitle("Porosia", orderPanel), 2, 0);

        _categories.SelectedIndexChanged += (_, _) => LoadItems();
        _discount.ValueChanged += (_, _) => { if (_currentOrderId.HasValue) { Database.SetDiscount(_currentOrderId.Value, _discount.Value); LoadOrder(_currentOrderId.Value); } };
        _paid.ValueChanged += (_, _) => UpdateTotalsLabel();
        move.Click += (_, _) => MoveOrder();
        print.Click += (_, _) => PrintReceipt();
        kitchen.Click += (_, _) => PrintProductionTicket("kitchen");
        bar.Click += (_, _) => PrintProductionTicket("bar");
        close.Click += (_, _) => CloseOrder();
        cancel.Click += (_, _) => CancelOrder();
        _orderLines.CellEndEdit += (_, e) => UpdateQuantity(e.RowIndex);
        _orderLines.UserDeletingRow += (_, e) =>
        {
            if (_currentOrderId.HasValue && e.Row.Cells["id"].Value is not null)
                Database.DeleteOrderItem(_currentOrderId.Value, Convert.ToInt64(e.Row.Cells["id"].Value));
        };
    }

    private void BuildMenu()
    {
        _menuTab.BackColor = Background;
        var grid = Grid();
        _menuGrid = grid;
        grid.ReadOnly = false;
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 112, Padding = new Padding(12), BackColor = Surface, WrapContents = true };
        var category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        _menuCategory = category;
        var name = new TextBox { Width = 220 };
        var price = MoneyInput();
        var vat = MoneyInput();
        vat.Value = 0.18m;
        var add = ActionButton("Shto artikull", Accent, 130);
        var save = ActionButton("Ruaj editimin", Color.FromArgb(37, 99, 235), 132);
        var delete = ActionButton("Fshi artikull", Danger, 120);
        var newCategory = new TextBox { Width = 150 };
        var addCategory = ActionButton("Shto kategori", Warning, 125);
        top.Controls.AddRange(new Control[]
        {
            new Label { Text = "Kategori", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, category,
            new Label { Text = "Emri", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, name,
            new Label { Text = "Cmimi", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, price,
            new Label { Text = "TVSH", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, vat,
            add, save, delete,
            new Label { Text = "Kategori e re", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, newCategory, addCategory
        });
        _menuTab.Controls.Add(grid);
        _menuTab.Controls.Add(top);
        _menuTab.Enter += (_, _) => LoadMenuGrid();
        add.Click += (_, _) =>
        {
            using var db = Database.Open();
            Database.AddMenuItem(db, Convert.ToInt64(category.SelectedValue), name.Text.Trim(), price.Value);
            Database.Log(db, Session.CurrentUser.Id, "create_item", "menu_item", null, name.Text);
            name.Clear();
            price.Value = 0;
            vat.Value = 0.18m;
            LoadMenuGrid();
        };
        save.Click += (_, _) =>
        {
            if (grid.CurrentRow?.Cells["id"].Value is null) return;
            Database.UpdateMenuItem(
                Convert.ToInt64(grid.CurrentRow.Cells["id"].Value),
                Convert.ToInt64(grid.CurrentRow.Cells["category_id"].Value),
                grid.CurrentRow.Cells["name"].Value?.ToString() ?? "",
                Convert.ToDecimal(grid.CurrentRow.Cells["price"].Value),
                Convert.ToDecimal(grid.CurrentRow.Cells["vat_rate"].Value),
                Convert.ToInt32(grid.CurrentRow.Cells["active"].Value) == 1);
            LoadAll();
            LoadMenuGrid();
        };
        delete.Click += (_, _) =>
        {
            if (grid.CurrentRow?.Cells["id"].Value is null) return;
            Database.DeleteMenuItem(Convert.ToInt64(grid.CurrentRow.Cells["id"].Value));
            LoadAll();
            LoadMenuGrid();
        };
        addCategory.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(newCategory.Text)) return;
            Database.CreateCategory(newCategory.Text.Trim());
            newCategory.Clear();
            LoadAll();
            LoadMenuGrid();
        };
    }

    private void BuildReports()
    {
        _reportsTab.BackColor = Background;
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14), BackColor = Background };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(12), BackColor = Surface };
        var start = new DateTimePicker { Width = 130, Value = DateTime.Today };
        var end = new DateTimePicker { Width = 130, Value = DateTime.Today };
        _reportStart = start;
        _reportEnd = end;
        var load = ActionButton("Shfaq", Accent, 92);
        var today = ActionButton("Sot", Color.FromArgb(100, 116, 139), 72);
        var month = ActionButton("Muaji", Color.FromArgb(100, 116, 139), 82);
        var xlsx = ActionButton("Excel XLSX", Color.FromArgb(37, 99, 235), 112);
        var pdf = ActionButton("PDF", Warning, 82);
        var backup = ActionButton("Backup", Danger, 96);
        var reportGrid = Grid();
        _reportGrid = reportGrid;
        top.Controls.AddRange(new Control[] { new Label { Text = "Nga", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, start, new Label { Text = "Deri", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, end, today, month, load, xlsx, pdf });
        if (Session.CurrentUser.IsAdmin) top.Controls.Add(backup);
        panel.Controls.Add(reportGrid);
        panel.Controls.Add(top);
        _reportsTab.Controls.Add(panel);
        today.Click += (_, _) => { start.Value = DateTime.Today; end.Value = DateTime.Today; reportGrid.DataSource = ToDataTable(ReportRows(start.Value, end.Value)); };
        month.Click += (_, _) => { start.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); end.Value = DateTime.Today; reportGrid.DataSource = ToDataTable(ReportRows(start.Value, end.Value)); };
        load.Click += (_, _) => reportGrid.DataSource = ToDataTable(ReportRows(start.Value, end.Value));
        xlsx.Click += (_, _) => Exporter.SaveXlsx(ReportRows(start.Value, end.Value), "raporti.xlsx");
        pdf.Click += (_, _) => Exporter.SavePdf(ReportRows(start.Value, end.Value), "raporti.pdf");
        backup.Click += (_, _) => MessageBox.Show($"Backup u krijua:\n{Database.Backup()}");
    }

    private void BuildInvoices()
    {
        _invoicesTab.BackColor = Background;
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14), BackColor = Background };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(12), BackColor = Surface };
        var grid = Grid();
        _invoiceGrid = grid;
        var refresh = ActionButton("Rifresko", Accent, 100);
        var reprint = ActionButton("Printo kopje", Color.FromArgb(37, 99, 235), 125);
        top.Controls.AddRange(new Control[] { refresh, reprint });
        panel.Controls.Add(grid);
        panel.Controls.Add(top);
        _invoicesTab.Controls.Add(panel);
        _invoicesTab.Enter += (_, _) => LoadInvoiceGrid();
        refresh.Click += (_, _) => LoadInvoiceGrid();
        reprint.Click += (_, _) =>
        {
            if (grid.CurrentRow?.Cells["order_id"].Value is null) return;
            PrintReceiptDocument(Convert.ToInt64(grid.CurrentRow.Cells["order_id"].Value), grid.CurrentRow.Cells["invoice_no"].Value?.ToString() ?? "KOPJE");
        };

    }

    private void BuildLogs()
    {
        _logsTab.BackColor = Background;
        var grid = Grid();
        _logGrid = grid;
        grid.Margin = new Padding(14);
        _logsTab.Controls.Add(grid);
        _logsTab.Enter += (_, _) => LoadLogGrid();
    }

    private void BuildAdmin()
    {
        if (!Session.CurrentUser.IsAdmin) return;
        _adminTab.BackColor = Background;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(14), BackColor = Background };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        _adminTab.Controls.Add(layout);

        var staffGrid = Grid();
        _staffGrid = staffGrid;
        var staffPanel = new Panel { Dock = DockStyle.Fill };
        var staffTop = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 112, Padding = new Padding(10), BackColor = Surface, WrapContents = true };
        var username = new TextBox { Width = 130 };
        var fullName = new TextBox { Width = 170 };
        var role = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
        role.Items.AddRange(new object[] { "admin", "manager", "waiter" });
        role.SelectedIndex = 2;
        var password = new TextBox { Width = 130, UseSystemPasswordChar = true };
        var addStaff = ActionButton("Shto staf", Accent, 110);
        var deactivate = ActionButton("Caktivizo", Danger, 105);
        staffTop.Controls.AddRange(new Control[]
        {
            new Label { Text = "User", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, username,
            new Label { Text = "Emri", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, fullName,
            new Label { Text = "Roli", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, role,
            new Label { Text = "Pass", AutoSize = true, Padding = new Padding(8, 8, 0, 0) }, password,
            addStaff, deactivate
        });
        staffPanel.Controls.Add(staffGrid);
        staffPanel.Controls.Add(staffTop);
        layout.Controls.Add(PanelWithTitle("Stafi dhe rolet", staffPanel), 0, 0);

        var backupPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Surface };
        var restaurantName = new TextBox { Width = 220 };
        var restaurantAddress = new TextBox { Width = 220 };
        var restaurantPhone = new TextBox { Width = 160 };
        var receiptPrinter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        var kitchenPrinter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        var barPrinter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        _restaurantName = restaurantName;
        _restaurantAddress = restaurantAddress;
        _restaurantPhone = restaurantPhone;
        _receiptPrinter = receiptPrinter;
        _kitchenPrinter = kitchenPrinter;
        _barPrinter = barPrinter;
        var saveSettings = ActionButton("Ruaj konfigurimin", Accent, 165);
        var backupNow = ActionButton("Backup tani", Accent, 140);
        var restore = ActionButton("Rikthe backup", Warning, 150);
        var openFolder = ActionButton("Hap folderin", Color.FromArgb(37, 99, 235), 130);
        var settingsPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 218, Padding = new Padding(0, 0, 0, 8), WrapContents = true };
        settingsPanel.Controls.AddRange(new Control[]
        {
            FieldLabel("Emri restorantit"), restaurantName,
            FieldLabel("Adresa"), restaurantAddress,
            FieldLabel("Telefoni"), restaurantPhone,
            FieldLabel("Printer fature"), receiptPrinter,
            FieldLabel("Printer kuzhine"), kitchenPrinter,
            FieldLabel("Printer bar"), barPrinter,
            saveSettings
        });
        var info = new Label
        {
            Dock = DockStyle.Top,
            Height = 120,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 10F),
            Text = "Backup automatik krijohet nje here ne dite kur hapet programi.\nRikthimi krijon fillimisht nje kopje sigurie 'before-restore'.\nPer rrjet lokal/SQL Server perdor skripten database/sqlserver-schema.sql."
        };
        var backupButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(0, 8, 0, 0) };
        backupButtons.Controls.AddRange(new Control[] { backupNow, restore, openFolder });
        backupPanel.Controls.Add(info);
        backupPanel.Controls.Add(settingsPanel);
        backupPanel.Controls.Add(backupButtons);
        layout.Controls.Add(PanelWithTitle("Backup, restore dhe SQL", backupPanel), 1, 0);

        _adminTab.Enter += (_, _) => { LoadStaffGrid(); LoadSettings(); };
        addStaff.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(username.Text) || string.IsNullOrWhiteSpace(password.Text))
            {
                MessageBox.Show("Ploteso user dhe password.");
                return;
            }
            Database.CreateStaff(username.Text.Trim(), fullName.Text.Trim(), role.Text, password.Text);
            username.Clear();
            fullName.Clear();
            password.Clear();
            LoadStaffGrid();
        };
        deactivate.Click += (_, _) =>
        {
            if (staffGrid.CurrentRow?.Cells["id"].Value is null) return;
            var staffId = Convert.ToInt64(staffGrid.CurrentRow.Cells["id"].Value);
            if (staffId == Session.CurrentUser.Id)
            {
                MessageBox.Show("Nuk mund te caktivizosh veten.");
                return;
            }
            Database.SetStaffActive(staffId, false);
            LoadStaffGrid();
        };
        backupNow.Click += (_, _) => MessageBox.Show($"Backup u krijua:\n{Database.Backup()}");
        saveSettings.Click += (_, _) =>
        {
            Database.SaveSettings(new Dictionary<string, string>
            {
                ["restaurant_name"] = restaurantName.Text.Trim(),
                ["restaurant_address"] = restaurantAddress.Text.Trim(),
                ["restaurant_phone"] = restaurantPhone.Text.Trim(),
                ["receipt_printer"] = receiptPrinter.Text,
                ["kitchen_printer"] = kitchenPrinter.Text,
                ["bar_printer"] = barPrinter.Text,
                ["currency"] = "EUR"
            });
            MessageBox.Show("Konfigurimi u ruajt.");
        };
        restore.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "SQLite backup (*.sqlite3)|*.sqlite3|All files (*.*)|*.*", InitialDirectory = Database.BackupDirectory };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (MessageBox.Show("A je i sigurt? Databaza aktuale do zevendesohet.", "Rikthim backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Database.RestoreBackup(dialog.FileName);
            MessageBox.Show("Backup u rikthye. Mbylle dhe hape programin perseri.");
        };
        openFolder.Click += (_, _) =>
        {
            Directory.CreateDirectory(Database.BackupDirectory);
            System.Diagnostics.Process.Start("explorer.exe", Database.BackupDirectory);
        };

    }

    private void LoadAll()
    {
        using var db = Database.Open();
        BindCombo(_categories, Database.Rows(db, "SELECT id,name FROM categories ORDER BY name"), "name", "id");
        LoadTables();
        LoadItems();
    }

    private void LoadMenuGrid()
    {
        if (_menuGrid is null || _menuCategory is null) return;
        using var db = Database.Open();
        var selected = _menuCategory.SelectedValue;
        BindCombo(_menuCategory, Database.Rows(db, "SELECT id,name FROM categories ORDER BY name"), "name", "id");
        if (selected is not null) _menuCategory.SelectedValue = selected;
        _menuGrid.DataSource = ToDataTable(Database.Rows(db, "SELECT m.id,m.category_id,c.name AS category,m.name,m.price,m.vat_rate,m.active FROM menu_items m JOIN categories c ON c.id=m.category_id ORDER BY c.name,m.name"));
        if (_menuGrid.Columns.Contains("id")) _menuGrid.Columns["id"].ReadOnly = true;
        if (_menuGrid.Columns.Contains("category")) _menuGrid.Columns["category"].ReadOnly = true;
    }

    private void LoadReportGrid()
    {
        if (_reportGrid is null || _reportStart is null || _reportEnd is null) return;
        _reportGrid.DataSource = ToDataTable(ReportRows(_reportStart.Value, _reportEnd.Value));
    }

    private void LoadInvoiceGrid()
    {
        if (_invoiceGrid is null) return;
        using var db = Database.Open();
        _invoiceGrid.DataSource = ToDataTable(Database.Rows(db, """
SELECT i.invoice_no, i.order_id, i.created_at, t.name table_name, s.full_name waiter_name, o.total, o.paid_amount, o.change_amount
FROM invoices i
JOIN orders o ON o.id=i.order_id
JOIN dining_tables t ON t.id=o.table_id
JOIN staff s ON s.id=o.waiter_id
ORDER BY i.id DESC
"""));
    }

    private void LoadLogGrid()
    {
        if (_logGrid is null) return;
        using var db = Database.Open();
        _logGrid.DataSource = ToDataTable(Database.Rows(db, "SELECT l.created_at,s.full_name,l.action,l.entity,l.entity_id,l.details FROM audit_logs l LEFT JOIN staff s ON s.id=l.staff_id ORDER BY l.id DESC LIMIT 300"));
    }

    private void LoadStaffGrid()
    {
        if (_staffGrid is null) return;
        using var db = Database.Open();
        _staffGrid.DataSource = ToDataTable(Database.Rows(db, "SELECT id,username,full_name,role,active,created_at FROM staff ORDER BY role,username"));
    }

    private void LoadSettings()
    {
        if (_restaurantName is null || _restaurantAddress is null || _restaurantPhone is null || _receiptPrinter is null || _kitchenPrinter is null || _barPrinter is null) return;
        var printers = PrinterSettings.InstalledPrinters.Cast<string>().Prepend("").ToArray();
        BindPrinter(_receiptPrinter, printers);
        BindPrinter(_kitchenPrinter, printers);
        BindPrinter(_barPrinter, printers);
        var settings = Database.Settings();
        _restaurantName.Text = Setting(settings, "restaurant_name", "Restaurant POS");
        _restaurantAddress.Text = Setting(settings, "restaurant_address", "");
        _restaurantPhone.Text = Setting(settings, "restaurant_phone", "");
        _receiptPrinter.Text = Setting(settings, "receipt_printer", "");
        _kitchenPrinter.Text = Setting(settings, "kitchen_printer", "");
        _barPrinter.Text = Setting(settings, "bar_printer", "");
    }

    private static void BindPrinter(ComboBox combo, string[] printers)
    {
        combo.Items.Clear();
        combo.Items.AddRange(printers);
    }

    private void LoadTables()
    {
        _tables.Controls.Clear();
        using var db = Database.Open();
        foreach (var row in Database.Rows(db, "SELECT * FROM dining_tables ORDER BY id"))
        {
            var id = Convert.ToInt64(row["id"]);
            var occupied = row["status"]?.ToString() == "occupied";
            var button = TileButton($"{row["name"]}\n{(occupied ? "E zene" : "E lire")}", occupied ? Color.FromArgb(255, 247, 237) : Color.FromArgb(240, 253, 244), occupied ? Warning : Accent, 138, 88);
            button.Tag = id;
            button.Click += (_, _) => SelectTable(id);
            _tables.Controls.Add(button);
        }
        long preserve = -1;
        if (_currentOrderId.HasValue)
        {
            var ord = Database.Rows(db, "SELECT table_id FROM orders WHERE id=$id", ("$id", _currentOrderId.Value)).FirstOrDefault();
            if (ord is not null && ord["table_id"] is not null) preserve = Convert.ToInt64(ord["table_id"]);
        }
        BindCombo(_moveTables, Database.Rows(db, "SELECT id,name FROM dining_tables WHERE status='free' OR id=$c ORDER BY id", ("$c", preserve)), "name", "id");
    }

    private void LoadItems()
    {
        _items.Controls.Clear();
        if (_categories.SelectedValue is null) return;
        using var db = Database.Open();
        foreach (var row in Database.Rows(db, "SELECT * FROM menu_items WHERE active=1 AND category_id=$c ORDER BY name", ("$c", _categories.SelectedValue)))
        {
            var id = Convert.ToInt64(row["id"]);
            var button = TileButton($"{row["name"]}\n{Convert.ToDecimal(row["price"]):0.00} EUR", Color.White, Color.FromArgb(37, 99, 235), 178, 92);
            button.Tag = id;
            button.Click += (_, _) => { if (_currentOrderId.HasValue) { Database.AddOrderItem(_currentOrderId.Value, id, 1); LoadOrder(_currentOrderId.Value); } };
            _items.Controls.Add(button);
        }
    }

    private void SelectTable(long tableId)
    {
        using var db = Database.Open();
        var order = Database.Rows(db, "SELECT id FROM orders WHERE table_id=$t AND status='open'", ("$t", tableId)).FirstOrDefault();
        var orderId = order is null ? Database.OpenOrder(tableId) : Convert.ToInt64(order["id"]);
        LoadTables();
        LoadOrder(orderId);
    }

    private void LoadOrder(long orderId)
    {
        _currentOrderId = orderId;
        using var db = Database.Open();
        var order = Database.Rows(db, "SELECT o.*,t.name table_name FROM orders o JOIN dining_tables t ON t.id=o.table_id WHERE o.id=$id", ("$id", orderId)).First();
        _orderTitle.Text = $"Porosia #{orderId} - {order["table_name"]}";
        _discount.Value = Math.Min(_discount.Maximum, Convert.ToDecimal(order["discount"]));
        _paid.Value = Math.Min(_paid.Maximum, Math.Max(0, Convert.ToDecimal(order["total"])));
        _orderLines.DataSource = ToDataTable(Database.Rows(db, "SELECT id,name,unit_price,quantity,discount,ROUND((unit_price*quantity)-discount,2) AS total FROM order_items WHERE order_id=$id", ("$id", orderId)));
        HideTechnicalColumns();
        UpdateTotalsLabel();
    }

    private void ClearCurrentOrder()
    {
        _currentOrderId = null;
        _orderLines.DataSource = null;
        _orderTitle.Text = "Zgjidh tavolinen";
        _totals.Text = "";
        _discount.Value = 0;
        _paid.Value = 0;
        LoadTables();
    }

    private void UpdateTotalsLabel()
    {
        if (!_currentOrderId.HasValue) return;
        using var db = Database.Open();
        var order = Database.Rows(db, "SELECT subtotal,discount,vat,total FROM orders WHERE id=$id", ("$id", _currentOrderId.Value)).First();
        var total = Convert.ToDecimal(order["total"]);
        _totals.Text = $"Nentotali     {Convert.ToDecimal(order["subtotal"]):0.00} EUR\nZbritje       {Convert.ToDecimal(order["discount"]):0.00} EUR\nTVSH          {Convert.ToDecimal(order["vat"]):0.00} EUR\nTotali        {total:0.00} EUR\nKusuri        {_paid.Value - total:0.00} EUR";
    }

    private void UpdateQuantity(int rowIndex)
    {
        if (!_currentOrderId.HasValue || rowIndex < 0) return;
        var row = _orderLines.Rows[rowIndex];
        Database.UpdateOrderItem(_currentOrderId.Value, Convert.ToInt64(row.Cells["id"].Value), Convert.ToInt32(row.Cells["quantity"].Value));
        LoadOrder(_currentOrderId.Value);
    }

    private void MoveOrder()
    {
        if (!_currentOrderId.HasValue) return;
        if (_moveTables.SelectedValue is null)
        {
            MessageBox.Show("Zgjidh tavolinen e synuar.", "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var newTableId = Convert.ToInt64(_moveTables.SelectedValue);
        try
        {
            // quick client-side check to avoid calling DB when not needed
            using (var db = Database.Open())
            {
                var ord = Database.Rows(db, "SELECT table_id FROM orders WHERE id=$id", ("$id", _currentOrderId.Value)).FirstOrDefault();
                if (ord is not null && ord["table_id"] is not null && Convert.ToInt64(ord["table_id"]) == newTableId)
                {
                    MessageBox.Show("Tavolina e zgjedhur eshte e njejte.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            Database.MoveOrder(_currentOrderId.Value, newTableId);
            LoadTables();
            LoadOrder(_currentOrderId.Value);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ndodhi gabim: {ex.Message}", "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CloseOrder()
    {
        if (!_currentOrderId.HasValue) return;
        var result = Database.CloseOrder(_currentOrderId.Value, _paid.Value);
        MessageBox.Show($"Fatura: {result.InvoiceNo}\nKusuri: {result.Change:0.00} EUR");
        if (MessageBox.Show("A deshiron ta printosh faturen tani?", "Printim fature", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            PrintReceiptDocument(_currentOrderId.Value, result.InvoiceNo);
        _currentOrderId = null;
        _orderLines.DataSource = null;
        _orderTitle.Text = "Zgjidh tavolinen";
        LoadTables();
    }

    private void CancelOrder()
    {
        if (!_currentOrderId.HasValue) return;
        Database.CancelOrder(_currentOrderId.Value);
        _currentOrderId = null;
        _orderLines.DataSource = null;
        LoadTables();
    }

    private void PrintReceipt()
    {
        if (!_currentOrderId.HasValue)
        {
            MessageBox.Show("Zgjidh nje porosi per printim.", "Printim", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        PrintReceiptDocument(_currentOrderId.Value, "PARA-FATURE");
    }

    private void PrintProductionTicket(string destination)
    {
        if (!_currentOrderId.HasValue)
        {
            MessageBox.Show("Zgjidh nje porosi per printim.", "Printim", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var receipt = LoadReceipt(_currentOrderId.Value, destination == "bar" ? "BAR" : "KUZHINE");
        var filtered = receipt.Lines.Where(line =>
        {
            var category = line.ContainsKey("category") ? line["category"]?.ToString() ?? "" : "";
            var isBar = category is "Pije" or "Kafe" or "Bar";
            return destination == "bar" ? isBar : !isBar;
        }).ToList();
        if (filtered.Count == 0)
        {
            MessageBox.Show(destination == "bar" ? "Nuk ka artikuj per bar." : "Nuk ka artikuj per kuzhine.", "Printim", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        receipt = new ReceiptData(receipt.Order, filtered, receipt.InvoiceNo, receipt.Settings);
        using var document = new PrintDocument();
        ApplyConfiguredPrinter(document, destination == "bar" ? "bar_printer" : "kitchen_printer");
        document.DocumentName = receipt.InvoiceNo;
        document.DefaultPageSettings.Margins = new Margins(8, 8, 8, 8);
        document.DefaultPageSettings.PaperSize = new PaperSize("Ticket 80mm", 315, 700);
        document.PrintPage += (_, e) => DrawProductionTicket(e.Graphics, e.MarginBounds, receipt);
        using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) document.Print();
    }

    private void PrintReceiptDocument(long orderId, string invoiceNo)
    {
        var receipt = LoadReceipt(orderId, invoiceNo);
        using var document = new PrintDocument();
        ApplyConfiguredPrinter(document, "receipt_printer");
        document.DocumentName = $"Fatura {invoiceNo}";
        document.DefaultPageSettings.Margins = new Margins(8, 8, 8, 8);
        document.DefaultPageSettings.PaperSize = new PaperSize("Receipt 80mm", 315, 900);
        document.PrintPage += (_, e) => DrawReceipt(e.Graphics, e.MarginBounds, receipt);

        using var preview = new PrintPreviewDialog { Document = document, Width = 900, Height = 720, StartPosition = FormStartPosition.CenterParent };
        using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
        preview.ShowDialog(this);
        if (MessageBox.Show("Dergoje faturen ne printer?", "Printim", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes && dialog.ShowDialog(this) == DialogResult.OK)
            document.Print();
    }

    private static void ApplyConfiguredPrinter(PrintDocument document, string settingKey)
    {
        var settings = Database.Settings();
        var printerName = Setting(settings, settingKey, "");
        if (!string.IsNullOrWhiteSpace(printerName) && PrinterSettings.InstalledPrinters.Cast<string>().Contains(printerName))
            document.PrinterSettings.PrinterName = printerName;
    }

    private static List<Dictionary<string, object?>> ReportRows(DateTime start, DateTime end)
    {
        using var db = Database.Open();
        return Database.Rows(db, """
SELECT 'Shitje ditore' section, DATE(closed_at) label, COUNT(*) qty, ROUND(SUM(total),2) total
FROM orders WHERE status='closed' AND closed_at BETWEEN $s AND $e GROUP BY DATE(closed_at)
UNION ALL
SELECT 'Sipas kamarierit', st.full_name, COUNT(o.id), ROUND(SUM(o.total),2)
FROM orders o JOIN staff st ON st.id=o.waiter_id WHERE o.status='closed' AND o.closed_at BETWEEN $s AND $e GROUP BY st.id
UNION ALL
SELECT 'Artikuj me te shitur', oi.name, SUM(oi.quantity), ROUND(SUM((oi.unit_price*oi.quantity)-oi.discount),2)
FROM order_items oi JOIN orders o ON o.id=oi.order_id WHERE o.status='closed' AND o.closed_at BETWEEN $s AND $e GROUP BY oi.name
UNION ALL
SELECT 'Anulime/Ndryshime', action, COUNT(*), 0
FROM audit_logs WHERE created_at BETWEEN $s AND $e AND action IN ('cancel_order','edit_order_item','delete_order_item','move_order','discount_order') GROUP BY action
""", ("$s", start.Date.ToString("s")), ("$e", end.Date.AddDays(1).AddSeconds(-1).ToString("s")));
    }

    private static Panel PanelWithTitle(string title, Control content)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(8), BackColor = Surface };
        panel.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, panel.ClientRectangle, Border, ButtonBorderStyle.Solid);
        var label = new Label { Text = title, Dock = DockStyle.Top, Height = 38, Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold), ForeColor = Ink };
        panel.Controls.Add(content);
        panel.Controls.Add(label);
        return panel;
    }

    private static Button ActionButton(string text, Color color, int width) => new()
    {
        Text = text,
        Width = width,
        Height = 40,
        BackColor = color,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
        Margin = new Padding(4)
    };

    private static Button TileButton(string text, Color backColor, Color borderColor, int width, int height)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = backColor,
            ForeColor = Ink,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(7),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = borderColor;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 242, 247);
        return button;
    }

    private void HideTechnicalColumns()
    {
        foreach (DataGridViewColumn column in _orderLines.Columns)
        {
            column.HeaderText = column.Name switch
            {
                "name" => "Artikulli",
                "unit_price" => "Cmimi",
                "quantity" => "Sasia",
                "discount" => "Zbritje",
                "total" => "Totali",
                _ => column.HeaderText
            };
        }
        if (_orderLines.Columns.Contains("id")) _orderLines.Columns["id"].Visible = false;
        if (_orderLines.Columns.Contains("name")) _orderLines.Columns["name"].ReadOnly = true;
        if (_orderLines.Columns.Contains("unit_price")) _orderLines.Columns["unit_price"].ReadOnly = true;
        if (_orderLines.Columns.Contains("discount")) _orderLines.Columns["discount"].ReadOnly = true;
        if (_orderLines.Columns.Contains("total")) _orderLines.Columns["total"].ReadOnly = true;
    }

    private ReceiptData LoadReceipt(long orderId, string invoiceNo)
    {
        using var db = Database.Open();
        var order = Database.Rows(db, """
SELECT o.*, t.name table_name, s.full_name waiter_name
FROM orders o
JOIN dining_tables t ON t.id=o.table_id
JOIN staff s ON s.id=o.waiter_id
WHERE o.id=$id
""", ("$id", orderId)).First();
        var lines = Database.Rows(db, """
SELECT oi.name, oi.unit_price, oi.quantity, oi.discount, ROUND((oi.unit_price*oi.quantity)-oi.discount,2) total, c.name category
FROM order_items oi
JOIN menu_items mi ON mi.id=oi.menu_item_id
JOIN categories c ON c.id=mi.category_id
WHERE oi.order_id=$id
""", ("$id", orderId));
        return new ReceiptData(order, lines, invoiceNo, Database.Settings());
    }

    private static void DrawReceipt(Graphics g, Rectangle bounds, ReceiptData receipt)
    {
        g.Clear(Color.White);
        using var titleFont = new Font("Consolas", 12F, FontStyle.Bold);
        using var boldFont = new Font("Consolas", 9F, FontStyle.Bold);
        using var font = new Font("Consolas", 8.5F);
        using var smallFont = new Font("Consolas", 7.5F);
        using var pen = new Pen(Color.Black, 1);

        var y = bounds.Top;
        void Text(string value, Font f, int height = 18, StringAlignment align = StringAlignment.Near)
        {
            using var format = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center };
            g.DrawString(value, f, Brushes.Black, new RectangleF(bounds.Left, y, bounds.Width, height), format);
            y += height;
        }
        void Rule()
        {
            y += 4;
            g.DrawLine(pen, bounds.Left, y, bounds.Right, y);
            y += 6;
        }

        Text(receipt.Setting("restaurant_name", "RESTAURANT POS"), titleFont, 26, StringAlignment.Center);
        Text(receipt.Setting("restaurant_address", ""), smallFont, 14, StringAlignment.Center);
        Text(receipt.Setting("restaurant_phone", ""), smallFont, 14, StringAlignment.Center);
        Text(receipt.InvoiceNo, boldFont, 18, StringAlignment.Center);
        Text($"Data: {DateTime.Now:dd.MM.yyyy HH:mm}", smallFont);
        Text($"Tavolina: {receipt.Text("table_name")}", smallFont);
        Text($"Kamarier: {receipt.Text("waiter_name")}", smallFont);
        Rule();
        Text("Artikulli              S  Cmimi   Tot", boldFont);
        Rule();

        foreach (var line in receipt.Lines)
        {
            var name = (line["name"]?.ToString() ?? "").PadRight(20);
            if (name.Length > 20) name = name.Substring(0, 20);
            var qty = Convert.ToDecimal(line["quantity"]).ToString("0").PadLeft(2);
            var price = Convert.ToDecimal(line["unit_price"]).ToString("0.00").PadLeft(6);
            var total = Convert.ToDecimal(line["total"]).ToString("0.00").PadLeft(6);
            Text($"{name} {qty} {price} {total}", font);
        }

        Rule();
        Text($"Nentotali: {receipt.Decimal("subtotal"),17:0.00} EUR", boldFont);
        Text($"Zbritje:   {receipt.Decimal("discount"),17:0.00} EUR", boldFont);
        Text($"TVSH:      {receipt.Decimal("vat"),17:0.00} EUR", boldFont);
        Text($"TOTALI:    {receipt.Decimal("total"),17:0.00} EUR", titleFont, 24);
        if (receipt.Order.ContainsKey("paid_amount") && receipt.Order["paid_amount"] is not null)
        {
            Text($"Paguar:    {receipt.Decimal("paid_amount"),17:0.00} EUR", boldFont);
            Text($"Kusuri:    {receipt.Decimal("change_amount"),17:0.00} EUR", boldFont);
        }
        Rule();
        Text("Faleminderit!", boldFont, 22, StringAlignment.Center);
    }

    private static void DrawProductionTicket(Graphics g, Rectangle bounds, ReceiptData receipt)
    {
        g.Clear(Color.White);
        using var titleFont = new Font("Consolas", 14F, FontStyle.Bold);
        using var boldFont = new Font("Consolas", 10F, FontStyle.Bold);
        using var font = new Font("Consolas", 9.5F);
        using var pen = new Pen(Color.Black, 1);

        var y = bounds.Top;
        void Text(string value, Font f, int height = 22, StringAlignment align = StringAlignment.Near)
        {
            using var format = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center };
            g.DrawString(value, f, Brushes.Black, new RectangleF(bounds.Left, y, bounds.Width, height), format);
            y += height;
        }
        void Rule()
        {
            y += 5;
            g.DrawLine(pen, bounds.Left, y, bounds.Right, y);
            y += 8;
        }

        Text(receipt.InvoiceNo, titleFont, 30, StringAlignment.Center);
        Text($"Porosia #{receipt.Text("id")}  {receipt.Text("table_name")}", boldFont);
        Text($"Ora: {DateTime.Now:HH:mm}  Kamarier: {receipt.Text("waiter_name")}", font);
        Rule();
        foreach (var line in receipt.Lines)
        {
            Text($"{Convert.ToDecimal(line["quantity"]):0} x {line["name"]}", boldFont, 24);
        }
        Rule();
        Text("PERGATITJE", titleFont, 30, StringAlignment.Center);
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        GridColor = Border,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowTemplate = { Height = 42 },
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 42,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252), ForeColor = Ink, Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold) },
        DefaultCellStyle = new DataGridViewCellStyle { Font = new Font("Segoe UI", 10F), SelectionBackColor = Color.FromArgb(219, 234, 254), SelectionForeColor = Ink }
    };

    private static NumericUpDown MoneyInput() => new() { DecimalPlaces = 2, Maximum = 1_000_000, Width = 112, Height = 34, Font = new Font("Segoe UI", 10F) };

    private static Label FieldLabel(string text) => new()
    {
        Text = text,
        Width = 118,
        Height = 34,
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = Muted,
        Font = new Font("Segoe UI", 9F)
    };

    private static string Setting(Dictionary<string, string> settings, string key, string fallback)
        => settings.TryGetValue(key, out var value) ? value : fallback;

    private static void BindCombo(ComboBox combo, List<Dictionary<string, object?>> rows, string display, string value)
    {
        combo.DataSource = ToDataTable(rows);
        combo.DisplayMember = display;
        combo.ValueMember = value;
    }

    private static System.Data.DataTable ToDataTable(List<Dictionary<string, object?>> rows)
    {
        var table = new System.Data.DataTable();
        if (rows.Count == 0) return table;
        foreach (var key in rows[0].Keys) table.Columns.Add(key);
        foreach (var row in rows) table.Rows.Add(row.Values.Select(v => v ?? "").ToArray());
        return table;
    }

    private sealed class ReceiptData
    {
        public ReceiptData(Dictionary<string, object?> order, List<Dictionary<string, object?>> lines, string invoiceNo, Dictionary<string, string> settings)
        {
            Order = order;
            Lines = lines;
            InvoiceNo = invoiceNo;
            Settings = settings;
        }

        public Dictionary<string, object?> Order { get; }
        public List<Dictionary<string, object?>> Lines { get; }
        public string InvoiceNo { get; }
        public Dictionary<string, string> Settings { get; }
        public string Text(string key) => Order[key]?.ToString() ?? "";
        public decimal Decimal(string key) => Order[key] is null ? 0 : Convert.ToDecimal(Order[key]);
        public string Setting(string key, string fallback) => Settings.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;
    }
}
