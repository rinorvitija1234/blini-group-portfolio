using System.Data;
using System.Drawing.Printing;

namespace SupermarketManagementSystem;

public sealed class LoginForm : Form
{
    private readonly TextBox _username = Ui.TextBox("admin");
    private readonly TextBox _password = Ui.TextBox("admin123", password: true);

    public LoginForm()
    {
        Text = "Supermarket Management System - Login";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(540, 420);
        MinimumSize = Size;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Ui.PageBackground;

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 3,
            BackColor = Ui.PageBackground
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 270));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        Controls.Add(shell);

        var card = Ui.Card();
        card.Padding = new Padding(26);
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 7, ColumnCount = 1 };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(content);

        content.Controls.Add(Ui.Title("Supermarket Management"), 0, 0);
        content.Controls.Add(Ui.FieldLabel("Username"), 0, 1);
        content.Controls.Add(_username, 0, 2);
        content.Controls.Add(Ui.FieldLabel("Password"), 0, 3);
        content.Controls.Add(_password, 0, 4);

        var login = Ui.PrimaryButton("Login", (_, _) => SignIn());
        login.Dock = DockStyle.Fill;
        content.Controls.Add(login, 0, 5);
        content.Controls.Add(Ui.MutedLabel("Demo: admin/admin123, manager/manager123, cashier/cashier123"), 0, 6);
        shell.Controls.Add(card, 1, 1);
        AcceptButton = login;
    }

    private void SignIn()
    {
        var user = Database.Authenticate(_username.Text.Trim(), _password.Text);
        if (user is null)
        {
            MessageBox.Show("Username ose password gabim.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Hide();
        using var dashboard = new DashboardForm(user);
        dashboard.ShowDialog();
        Close();
    }
}

public sealed class DashboardForm : Form
{
    private readonly CurrentUser _user;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(22), BackColor = Ui.PageBackground };
    private readonly Label _moduleTitle = Ui.HeaderTitle("Dashboard");
    private readonly Label _moduleSubtitle = Ui.MutedLabel("");
    private Button? _activeButton;

    public DashboardForm(CurrentUser user)
    {
        _user = user;
        Text = $"Supermarket Management System - {_user.FullName} ({_user.Role})";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 760);
        BackColor = Ui.PageBackground;

        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        shell.Controls.Add(BuildSidebar(), 0, 0);
        shell.Controls.Add(BuildMainArea(), 1, 0);

        ShowDashboard();
    }

    private bool IsAdmin => _user.Role == "Admin";
    private bool IsManagerOrAdmin => _user.Role is "Admin" or "Manager";
    private bool CanManageProducts => _user.Role is "Admin" or "Manager";
    private bool CanManageStock => _user.Role is "Admin" or "Manager";

    private Control BuildSidebar()
    {
        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Sidebar };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(14, 18, 14, 14) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        sidebar.Controls.Add(layout);

        var brand = new Panel { Dock = DockStyle.Fill };
        brand.Controls.Add(new Label
        {
            Text = "SUPERMARKET",
            Dock = DockStyle.Top,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 15, FontStyle.Bold),
            Height = 34
        });
        brand.Controls.Add(new Label
        {
            Text = "Management System",
            Dock = DockStyle.Bottom,
            ForeColor = Color.FromArgb(181, 190, 204),
            Font = new Font("Segoe UI", 9),
            Height = 28
        });
        layout.Controls.Add(brand, 0, 0);

        var nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };
        layout.Controls.Add(nav, 0, 1);

        AddNav(nav, "Dashboard", "Pamje e pergjithshme", ShowDashboard);
        AddNav(nav, "POS / Shitje", "Faturim i shpejte", () => ShowModule("POS / Shitje", "Skano barkodin, shto produktet dhe perfundo pagesen.", new PosControl(_user)));
        AddNav(nav, "Produkte", "Cmimet dhe barkodet", () => ShowModule("Produkte", "Shto, edito dhe kontrollo produktet.", new ProductsControl()), CanManageProducts);
        AddNav(nav, "Kategori", "Grupet e produkteve", () => ShowModule("Kategori", "Menaxho kategorite e produkteve.", new SimpleTableControl("Categories", "CategoryID", new[] { "CategoryName", "Status" })), IsAdmin);
        AddNav(nav, "Stok", "Mbarim dhe skadim", () => ShowModule("Stok", "Kontrollo stokun, produktet e skaduara dhe historikun.", new StockControl()), CanManageStock);
        AddNav(nav, "Furnitore", "Kontaktet dhe kompanite", () => ShowModule("Furnitore", "Menaxho furnitoret e supermarketit.", new SimpleTableControl("Suppliers", "SupplierID", new[] { "SupplierName", "Phone", "Email", "Address", "CompanyName" })), CanManageProducts);
        AddNav(nav, "Staf", "Puntoret dhe rolet", () => ShowModule("Staf", "Menaxho punetoret, rolet dhe oraret.", new StaffControl()), IsManagerOrAdmin);
        AddNav(nav, "Raporte", "Shitjet dhe fitimi", () => ShowModule("Raporte", "Analizo shitjet, fitimin dhe performancen.", new ReportsControl()), IsManagerOrAdmin);
        AddNav(nav, "Settings", "Te dhenat e marketit", () => ShowModule("Settings", "Ndrysho emrin, adresen dhe numrin fiskal.", new SettingsControl()), IsAdmin);
        AddNav(nav, "Backup", "Ruajtje databaze", () => ShowModule("Backup", "Krijo kopje rezerve te databazes.", new BackupControl()), IsAdmin);

        var logout = Ui.SidebarButton("Logout", true);
        logout.Click += (_, _) => Close();
        layout.Controls.Add(logout, 0, 2);
        return sidebar;
    }

    private Control BuildMainArea()
    {
        var main = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = Ui.PageBackground };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(22, 14, 22, 10), BackColor = Color.White };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));

        var titleBlock = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        titleBlock.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        titleBlock.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        titleBlock.Controls.Add(_moduleTitle, 0, 0);
        titleBlock.Controls.Add(_moduleSubtitle, 0, 1);
        header.Controls.Add(titleBlock, 0, 0);

        var userBlock = new Label
        {
            Text = $"{_user.FullName}\n{_user.Role}",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 9),
            ForeColor = Ui.MutedText
        };
        header.Controls.Add(userBlock, 1, 0);

        main.Controls.Add(header, 0, 0);
        main.Controls.Add(_content, 0, 1);
        return main;
    }

    private void AddNav(Control menu, string text, string subtitle, Action action, bool allowed = true)
    {
        var button = Ui.SidebarButton(text, allowed);
        button.Tag = subtitle;
        button.Click += (_, _) =>
        {
            if (!allowed) return;
            SetActive(button);
            action();
        };
        menu.Controls.Add(button);
    }

    private void SetActive(Button button)
    {
        if (_activeButton is not null)
        {
            Ui.StyleSidebarButton(_activeButton, enabled: _activeButton.Enabled, active: false);
        }

        _activeButton = button;
        Ui.StyleSidebarButton(button, enabled: button.Enabled, active: true);
    }

    private void ShowDashboard()
    {
        _moduleTitle.Text = "Dashboard";
        _moduleSubtitle.Text = $"Mire se vini, {_user.FullName}. Roli: {_user.Role}.";

        var page = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, BackColor = Ui.PageBackground };
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        metrics.Controls.Add(Ui.Metric("Shitjet sot", $"{Database.Scalar("SELECT COALESCE(SUM(TotalAmount),0) FROM Sales WHERE date(SaleDate)=date('now','localtime')"):0.00} EUR", Color.FromArgb(22, 119, 255)), 0, 0);
        metrics.Controls.Add(Ui.Metric("Produkte", $"{Database.Scalar("SELECT COUNT(*) FROM Products")}", Color.FromArgb(18, 140, 126)), 1, 0);
        metrics.Controls.Add(Ui.Metric("Stok i ulet", $"{Database.Scalar("SELECT COUNT(*) FROM Products WHERE QuantityInStock <= 5")}", Color.FromArgb(214, 126, 0)), 2, 0);
        metrics.Controls.Add(Ui.Metric("Te skaduara", $"{Database.Scalar("SELECT COUNT(*) FROM Products WHERE ExpiryDate IS NOT NULL AND date(ExpiryDate) < date('now')")}", Color.FromArgb(196, 48, 43)), 3, 0);
        page.Controls.Add(metrics, 0, 0);

        var summary = Ui.Card();
        summary.Padding = new Padding(22);
        var text = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Zgjidh nje modul nga menuja ne te majte. POS perdoret per shitje, Produktet per cmime dhe barkode, Stoku per alarmet e mbarimit/skadimit, ndersa Raportet per shitjet dhe fitimin.",
            Font = Ui.BodyFont,
            ForeColor = Ui.TextColor
        };
        summary.Controls.Add(text);
        page.Controls.Add(summary, 0, 2);
        ShowContent(page);
    }

    private void ShowModule(string title, string subtitle, Control control)
    {
        _moduleTitle.Text = title;
        _moduleSubtitle.Text = subtitle;
        ShowContent(control);
    }

    private void ShowContent(Control control)
    {
        _content.Controls.Clear();
        control.Dock = DockStyle.Fill;
        _content.Controls.Add(control);
    }
}

public sealed class ProductsControl : UserControl
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _search = Ui.TextBox();

    public ProductsControl()
    {
        var page = Ui.Page();
        Controls.Add(page);

        _search.Width = 310;
        _search.PlaceholderText = "Kerko me emer ose barkod";
        var toolbar = Ui.Toolbar();
        toolbar.Controls.Add(_search);
        toolbar.Controls.Add(Ui.SecondaryButton("Kerko", (_, _) => LoadData()));
        toolbar.Controls.Add(Ui.SecondaryButton("Rifresko", (_, _) => LoadData()));
        toolbar.Controls.Add(Ui.PrimaryButton("Shto", (_, _) => EditProduct()));
        toolbar.Controls.Add(Ui.SecondaryButton("Edito", (_, _) => EditSelected()));
        toolbar.Controls.Add(Ui.DangerButton("Fshij", (_, _) => DeleteSelected()));
        page.Controls.Add(toolbar, 0, 0);
        page.Controls.Add(Ui.GridPanel(_grid), 0, 1);
        VisibleChanged += (_, _) => { if (Visible) LoadData(); };
        LoadData();
    }

    private void LoadData()
    {
        _grid.DataSource = Database.Query("""
            SELECT p.ProductID, p.Barcode, p.ProductName, c.CategoryName AS Category, p.PurchasePrice, p.SellingPrice,
                   p.QuantityInStock, p.Unit, p.ExpiryDate, s.SupplierName AS Supplier, p.VAT, p.Status
            FROM Products p
            LEFT JOIN Categories c ON c.CategoryID = p.CategoryID
            LEFT JOIN Suppliers s ON s.SupplierID = p.SupplierID
            WHERE p.ProductName LIKE '%' || @search || '%' OR p.Barcode LIKE '%' || @search || '%'
            ORDER BY p.ProductName;
            """, ("@search", _search.Text.Trim()));
    }

    private int? SelectedId() => _grid.CurrentRow?.Cells["ProductID"].Value is null ? null : Convert.ToInt32(_grid.CurrentRow.Cells["ProductID"].Value);

    private void EditSelected()
    {
        var id = SelectedId();
        if (id is not null) EditProduct(id.Value);
    }

    private void DeleteSelected()
    {
        var id = SelectedId();
        if (id is null) return;
        if (MessageBox.Show("A deshironi ta fshini produktin?", "Produkte", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            Database.Execute("DELETE FROM Products WHERE ProductID=@id", ("@id", id.Value));
            LoadData();
        }
    }

    private void EditProduct(int? id = null)
    {
        using var form = new ProductEditorForm(id);
        if (form.ShowDialog() == DialogResult.OK) LoadData();
    }
}

public sealed class ProductEditorForm : Form
{
    private readonly int? _id;
    private readonly TextBox _barcode = Ui.TextBox();
    private readonly TextBox _name = Ui.TextBox();
    private readonly ComboBox _category = Ui.Combo();
    private readonly NumericUpDown _purchase = Ui.Money();
    private readonly NumericUpDown _selling = Ui.Money();
    private readonly NumericUpDown _quantity = Ui.Money(999999);
    private readonly ComboBox _unit = Ui.Combo();
    private readonly DateTimePicker _expiry = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 240 };
    private readonly ComboBox _supplier = Ui.Combo();
    private readonly NumericUpDown _vat = Ui.Money(100);
    private readonly ComboBox _status = Ui.Combo();

    public ProductEditorForm(int? id)
    {
        _id = id;
        Text = id is null ? "Shto produkt" : "Edito produkt";
        Size = new Size(620, 640);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Ui.PageBackground;

        var shell = Ui.DialogLayout();
        Controls.Add(shell);
        shell.Controls.Add(Ui.Title(Text), 0, 0);

        var form = Ui.FormGrid();
        shell.Controls.Add(form, 0, 1);

        LoadLookups();
        Ui.AddField(form, "Barkodi", _barcode, 0);
        Ui.AddField(form, "Emri", _name, 1);
        Ui.AddField(form, "Kategoria", _category, 2);
        Ui.AddField(form, "Cmimi blerjes", _purchase, 3);
        Ui.AddField(form, "Cmimi shitjes", _selling, 4);
        Ui.AddField(form, "Sasia ne stok", _quantity, 5);
        Ui.AddField(form, "Njesia", _unit, 6);
        Ui.AddField(form, "Data skadimit", _expiry, 7);
        Ui.AddField(form, "Furnitori", _supplier, 8);
        Ui.AddField(form, "TVSH %", _vat, 9);
        Ui.AddField(form, "Status", _status, 10);

        var actions = Ui.DialogActions();
        actions.Controls.Add(Ui.SecondaryButton("Anulo", (_, _) => DialogResult = DialogResult.Cancel));
        actions.Controls.Add(Ui.PrimaryButton("Ruaj", (_, _) => Save()));
        shell.Controls.Add(actions, 0, 2);

        if (_id is not null) LoadProduct();
    }

    private void LoadLookups()
    {
        _unit.Items.AddRange(new object[] { "cope", "kg", "liter", "pakete" });
        _unit.SelectedIndex = 0;
        _status.Items.AddRange(new object[] { "Aktiv", "Joaktiv" });
        _status.SelectedIndex = 0;

        _category.DataSource = Database.Query("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName");
        _category.DisplayMember = "CategoryName";
        _category.ValueMember = "CategoryID";
        _supplier.DataSource = Database.Query("SELECT SupplierID, SupplierName FROM Suppliers ORDER BY SupplierName");
        _supplier.DisplayMember = "SupplierName";
        _supplier.ValueMember = "SupplierID";
        _vat.Value = 18;
    }

    private void LoadProduct()
    {
        var table = Database.Query("SELECT * FROM Products WHERE ProductID=@id", ("@id", _id));
        if (table.Rows.Count == 0) return;
        var row = table.Rows[0];
        _barcode.Text = row["Barcode"].ToString();
        _name.Text = row["ProductName"].ToString();
        _category.SelectedValue = Convert.ToInt32(row["CategoryID"]);
        _purchase.Value = Convert.ToDecimal(row["PurchasePrice"]);
        _selling.Value = Convert.ToDecimal(row["SellingPrice"]);
        _quantity.Value = Convert.ToDecimal(row["QuantityInStock"]);
        _unit.Text = row["Unit"].ToString();
        _expiry.Checked = row["ExpiryDate"] != DBNull.Value;
        if (_expiry.Checked) _expiry.Value = Convert.ToDateTime(row["ExpiryDate"]);
        _supplier.SelectedValue = Convert.ToInt32(row["SupplierID"]);
        _vat.Value = Convert.ToDecimal(row["VAT"]);
        _status.Text = row["Status"].ToString();
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_barcode.Text) || string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show("Barkodi dhe emri jane te detyrueshem.", "Produkte", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var sql = _id is null
            ? """
              INSERT INTO Products(Barcode, ProductName, CategoryID, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierID, VAT, Status)
              VALUES(@barcode,@name,@category,@purchase,@selling,@quantity,@unit,@expiry,@supplier,@vat,@status)
              """
            : """
              UPDATE Products SET Barcode=@barcode, ProductName=@name, CategoryID=@category, PurchasePrice=@purchase,
              SellingPrice=@selling, QuantityInStock=@quantity, Unit=@unit, ExpiryDate=@expiry, SupplierID=@supplier, VAT=@vat, Status=@status
              WHERE ProductID=@id
              """;
        Database.Execute(sql,
            ("@id", _id), ("@barcode", _barcode.Text.Trim()), ("@name", _name.Text.Trim()),
            ("@category", _category.SelectedValue), ("@purchase", _purchase.Value), ("@selling", _selling.Value),
            ("@quantity", _quantity.Value), ("@unit", _unit.Text), ("@expiry", _expiry.Checked ? _expiry.Value.Date : null),
            ("@supplier", _supplier.SelectedValue), ("@vat", _vat.Value), ("@status", _status.Text));
        DialogResult = DialogResult.OK;
    }
}

public sealed class PosControl : UserControl
{
    private readonly CurrentUser _user;
    private readonly TextBox _term = Ui.TextBox();
    private readonly NumericUpDown _quantity = Ui.Money(9999);
    private readonly BindingSource _cartSource = new();
    private readonly List<CartItem> _cart = new();
    private readonly Label _total = Ui.AmountLabel("0.00 EUR");
    private readonly ComboBox _method = Ui.Combo();
    private readonly NumericUpDown _paid = Ui.Money(999999);
    private readonly Label _change = Ui.AmountLabel("0.00 EUR");
    private int _lastSaleId;

    public PosControl(CurrentUser user)
    {
        _user = user;
        _quantity.Value = 1;
        _method.Items.AddRange(new object[] { "Cash", "Karte bankare", "Kombinuar" });
        _method.SelectedIndex = 0;
        _term.PlaceholderText = "Skano barkodin ose kerko produktin";
        _term.Width = 360;

        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Ui.PageBackground };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        Controls.Add(shell);

        var left = Ui.Page();
        var scan = Ui.Toolbar();
        scan.Controls.Add(_term);
        scan.Controls.Add(Ui.FieldLabel("Sasia"));
        scan.Controls.Add(_quantity);
        scan.Controls.Add(Ui.PrimaryButton("Shto", (_, _) => AddProduct()));
        scan.Controls.Add(Ui.DangerButton("Hiq", (_, _) => RemoveSelected()));
        left.Controls.Add(scan, 0, 0);

        var grid = Ui.Grid();
        grid.DataSource = _cartSource;
        left.Controls.Add(Ui.GridPanel(grid), 0, 1);
        shell.Controls.Add(left, 0, 0);

        var payment = Ui.Card();
        payment.Margin = new Padding(16, 0, 0, 0);
        payment.Padding = new Padding(20);
        var payLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 9, ColumnCount = 1 };
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        payLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        payment.Controls.Add(payLayout);

        payLayout.Controls.Add(Ui.SectionTitle("Pagesa"), 0, 0);
        payLayout.Controls.Add(_total, 0, 1);
        payLayout.Controls.Add(Ui.FieldLabel("Menyra e pageses"), 0, 2);
        payLayout.Controls.Add(_method, 0, 3);
        payLayout.Controls.Add(Ui.FieldLabel("Shuma e dhene"), 0, 4);
        payLayout.Controls.Add(_paid, 0, 5);
        payLayout.Controls.Add(_change, 0, 6);
        payLayout.Controls.Add(Ui.PrimaryButton("Paguaj", (_, _) => Pay()), 0, 7);
        payLayout.Controls.Add(Ui.SecondaryButton("Printo faturen", (_, _) => PrintReceipt()), 0, 8);
        shell.Controls.Add(payment, 1, 0);

        _paid.ValueChanged += (_, _) => RefreshTotals();
        _term.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) AddProduct(); };
        RefreshCart();
    }

    private void AddProduct()
    {
        var product = Database.FindProduct(_term.Text.Trim());
        if (product is null)
        {
            MessageBox.Show("Produkti nuk u gjet.", "POS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var requested = _quantity.Value;
        var existingQuantity = _cart.Where(i => i.ProductID == product.ProductID).Sum(i => i.Quantity);
        if (product.QuantityInStock < existingQuantity + requested)
        {
            MessageBox.Show("Nuk ka stok te mjaftueshem.", "POS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var existing = _cart.FirstOrDefault(i => i.ProductID == product.ProductID);
        if (existing is null)
        {
            _cart.Add(new CartItem { ProductID = product.ProductID, Barcode = product.Barcode, ProductName = product.ProductName, Quantity = requested, UnitPrice = product.SellingPrice, VAT = product.VAT });
        }
        else
        {
            existing.Quantity += requested;
        }

        _term.Clear();
        _quantity.Value = 1;
        RefreshCart();
    }

    private void RemoveSelected()
    {
        if (_cartSource.Current is CartItem item)
        {
            _cart.Remove(item);
            RefreshCart();
        }
    }

    private void Pay()
    {
        if (_cart.Count == 0) return;
        var total = _cart.Sum(i => i.LineTotal);
        if (_method.Text == "Cash" && _paid.Value < total)
        {
            MessageBox.Show("Shuma e paguar eshte me e vogel se totali.", "POS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _lastSaleId = Database.SaveSale(_user, _cart, _method.Text, _paid.Value, Math.Max(0, _paid.Value - total));
        MessageBox.Show($"Fatura u ruajt. Numri: {_lastSaleId}", "POS", MessageBoxButtons.OK, MessageBoxIcon.Information);
        _cart.Clear();
        _paid.Value = 0;
        RefreshCart();
    }

    private void PrintReceipt()
    {
        if (_lastSaleId == 0)
        {
            MessageBox.Show("Nuk ka fature te fundit per printim.", "POS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var document = new PrintDocument();
        document.PrintPage += (_, e) =>
        {
            var sale = Database.Query("""
                SELECT s.*, st.FirstName || ' ' || st.LastName AS Cashier FROM Sales s
                JOIN Staff st ON st.StaffID = s.CashierID WHERE s.SaleID=@id
                """, ("@id", _lastSaleId)).Rows[0];
            var items = Database.Query("""
                SELECT p.ProductName, si.Quantity, si.UnitPrice, si.LineTotal FROM SaleItems si
                JOIN Products p ON p.ProductID = si.ProductID WHERE si.SaleID=@id
                """, ("@id", _lastSaleId));
            var name = Database.Scalar("SELECT Value FROM Settings WHERE Key='SupermarketName'")?.ToString();
            var y = 20;
            e.Graphics!.DrawString(name, new Font("Arial", 14, FontStyle.Bold), Brushes.Black, 20, y);
            y += 28;
            e.Graphics.DrawString($"Fatura #{sale["ReceiptNumber"]}  {sale["SaleDate"]}", new Font("Arial", 9), Brushes.Black, 20, y);
            y += 20;
            e.Graphics.DrawString($"Arketari: {sale["Cashier"]}", new Font("Arial", 9), Brushes.Black, 20, y);
            y += 25;
            foreach (DataRow row in items.Rows)
            {
                e.Graphics.DrawString($"{row["ProductName"]}  x{row["Quantity"]}  {row["LineTotal"]:0.00}", new Font("Arial", 9), Brushes.Black, 20, y);
                y += 18;
            }
            y += 10;
            e.Graphics.DrawString($"Totali: {sale["TotalAmount"]:0.00} EUR", new Font("Arial", 11, FontStyle.Bold), Brushes.Black, 20, y);
            y += 20;
            e.Graphics.DrawString($"TVSH: {sale["VATAmount"]:0.00}  Paguar: {sale["PaidAmount"]:0.00}  Kusuri: {sale["ChangeAmount"]:0.00}", new Font("Arial", 9), Brushes.Black, 20, y);
        };
        using var preview = new PrintPreviewDialog { Document = document, Width = 900, Height = 700 };
        preview.ShowDialog();
    }

    private void RefreshCart()
    {
        _cartSource.DataSource = null;
        _cartSource.DataSource = _cart;
        RefreshTotals();
    }

    private void RefreshTotals()
    {
        var total = _cart.Sum(i => i.LineTotal);
        _total.Text = $"{total:0.00} EUR";
        _change.Text = $"Kusuri\n{Math.Max(0, _paid.Value - total):0.00} EUR";
    }
}

public sealed class StockControl : UserControl
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly ComboBox _filter = Ui.Combo();

    public StockControl()
    {
        var page = Ui.Page();
        Controls.Add(page);
        _filter.Width = 240;
        _filter.Items.AddRange(new object[] { "Stoku i plote", "Afer mbarimit", "Mbaruar", "Afer skadimit", "Skaduar", "Historiku" });
        _filter.SelectedIndex = 0;
        _filter.SelectedIndexChanged += (_, _) => LoadData();
        var toolbar = Ui.Toolbar();
        toolbar.Controls.Add(Ui.FieldLabel("Filtri"));
        toolbar.Controls.Add(_filter);
        toolbar.Controls.Add(Ui.SecondaryButton("Rifresko", (_, _) => LoadData()));
        page.Controls.Add(toolbar, 0, 0);
        page.Controls.Add(Ui.GridPanel(_grid), 0, 1);
        VisibleChanged += (_, _) => { if (Visible) LoadData(); };
        LoadData();
    }

    private void LoadData()
    {
        _grid.DataSource = _filter.Text switch
        {
            "Afer mbarimit" => Database.Query("SELECT Barcode, ProductName, QuantityInStock, Unit FROM Products WHERE QuantityInStock > 0 AND QuantityInStock <= 5 ORDER BY QuantityInStock"),
            "Mbaruar" => Database.Query("SELECT Barcode, ProductName, QuantityInStock, Unit FROM Products WHERE QuantityInStock <= 0 ORDER BY ProductName"),
            "Afer skadimit" => Database.Query("SELECT Barcode, ProductName, QuantityInStock, ExpiryDate FROM Products WHERE ExpiryDate IS NOT NULL AND date(ExpiryDate) BETWEEN date('now') AND date('now','+30 day') ORDER BY ExpiryDate"),
            "Skaduar" => Database.Query("SELECT Barcode, ProductName, QuantityInStock, ExpiryDate FROM Products WHERE ExpiryDate IS NOT NULL AND date(ExpiryDate) < date('now') ORDER BY ExpiryDate"),
            "Historiku" => Database.Query("SELECT sm.MovementDate, p.ProductName, sm.MovementType, sm.Quantity, sm.Notes FROM StockMovements sm JOIN Products p ON p.ProductID=sm.ProductID ORDER BY sm.MovementDate DESC"),
            _ => Database.Query("SELECT Barcode, ProductName, QuantityInStock, Unit, ExpiryDate FROM Products ORDER BY ProductName")
        };
    }
}

public sealed class ReportsControl : UserControl
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly ComboBox _report = Ui.Combo();

    public ReportsControl()
    {
        var page = Ui.Page();
        Controls.Add(page);
        _report.Width = 280;
        _report.Items.AddRange(new object[] { "Shitjet ditore", "Shitjet mujore", "Shitjet vjetore", "Produktet me te shitura", "Produktet qe shiten pak", "Fitimi", "Shitjet sipas arketarit", "Pagesat cash/karte" });
        _report.SelectedIndex = 0;
        _report.SelectedIndexChanged += (_, _) => LoadData();
        var toolbar = Ui.Toolbar();
        toolbar.Controls.Add(_report);
        toolbar.Controls.Add(Ui.SecondaryButton("Rifresko", (_, _) => LoadData()));
        toolbar.Controls.Add(Ui.SecondaryButton("Printo", (_, _) => Ui.PrintGrid(_grid, _report.Text)));
        toolbar.Controls.Add(Ui.SecondaryButton("Eksporto CSV", (_, _) => Ui.ExportCsv(_grid)));
        page.Controls.Add(toolbar, 0, 0);
        page.Controls.Add(Ui.GridPanel(_grid), 0, 1);
        VisibleChanged += (_, _) => { if (Visible) LoadData(); };
        LoadData();
    }

    private void LoadData()
    {
        _grid.DataSource = _report.Text switch
        {
            "Shitjet mujore" => Database.Query("SELECT strftime('%Y-%m', SaleDate) AS Muaji, COUNT(*) AS Fatura, SUM(TotalAmount) AS Total FROM Sales GROUP BY Muaji ORDER BY Muaji DESC"),
            "Shitjet vjetore" => Database.Query("SELECT strftime('%Y', SaleDate) AS Viti, COUNT(*) AS Fatura, SUM(TotalAmount) AS Total FROM Sales GROUP BY Viti ORDER BY Viti DESC"),
            "Produktet me te shitura" => Database.Query("SELECT p.ProductName, SUM(si.Quantity) AS Sasia, SUM(si.LineTotal) AS Total FROM SaleItems si JOIN Products p ON p.ProductID=si.ProductID GROUP BY p.ProductID ORDER BY Sasia DESC LIMIT 20"),
            "Produktet qe shiten pak" => Database.Query("SELECT p.ProductName, COALESCE(SUM(si.Quantity),0) AS Sasia FROM Products p LEFT JOIN SaleItems si ON si.ProductID=p.ProductID GROUP BY p.ProductID ORDER BY Sasia ASC LIMIT 20"),
            "Fitimi" => Database.Query("SELECT p.ProductName, SUM(si.Quantity) AS Sasia, SUM((si.UnitPrice - p.PurchasePrice) * si.Quantity) AS Fitimi FROM SaleItems si JOIN Products p ON p.ProductID=si.ProductID GROUP BY p.ProductID ORDER BY Fitimi DESC"),
            "Shitjet sipas arketarit" => Database.Query("SELECT st.FirstName || ' ' || st.LastName AS Arketari, COUNT(s.SaleID) AS Fatura, SUM(s.TotalAmount) AS Total FROM Sales s JOIN Staff st ON st.StaffID=s.CashierID GROUP BY st.StaffID ORDER BY Total DESC"),
            "Pagesat cash/karte" => Database.Query("SELECT PaymentMethod, COUNT(*) AS Numri, SUM(Amount) AS Total FROM Payments GROUP BY PaymentMethod"),
            _ => Database.Query("SELECT date(SaleDate) AS Dita, COUNT(*) AS Fatura, SUM(TotalAmount) AS Total, SUM(VATAmount) AS TVSH FROM Sales GROUP BY Dita ORDER BY Dita DESC")
        };
    }
}

public sealed class StaffControl : SimpleTableControl
{
    public StaffControl() : base("Staff", "StaffID", new[] { "FirstName", "LastName", "Role", "Phone", "Email", "Salary", "WorkSchedule", "Status", "Username" })
    {
    }
}

public class SimpleTableControl : UserControl
{
    private readonly string _table;
    private readonly string _key;
    private readonly string[] _columns;
    private readonly DataGridView _grid = Ui.Grid();

    public SimpleTableControl(string table, string key, string[] columns)
    {
        _table = table;
        _key = key;
        _columns = columns;

        var page = Ui.Page();
        Controls.Add(page);
        var toolbar = Ui.Toolbar();
        toolbar.Controls.Add(Ui.PrimaryButton("Shto", (_, _) => Edit()));
        toolbar.Controls.Add(Ui.SecondaryButton("Edito", (_, _) => { if (SelectedId() is int id) Edit(id); }));
        toolbar.Controls.Add(Ui.DangerButton("Fshij", (_, _) => Delete()));
        toolbar.Controls.Add(Ui.SecondaryButton("Rifresko", (_, _) => LoadData()));
        page.Controls.Add(toolbar, 0, 0);
        page.Controls.Add(Ui.GridPanel(_grid), 0, 1);
        VisibleChanged += (_, _) => { if (Visible) LoadData(); };
        LoadData();
    }

    private void LoadData() => _grid.DataSource = Database.Query($"SELECT * FROM {_table} ORDER BY {_key} DESC");
    private int? SelectedId() => _grid.CurrentRow?.Cells[_key].Value is null ? null : Convert.ToInt32(_grid.CurrentRow.Cells[_key].Value);

    private void Edit(int? id = null)
    {
        using var form = new SimpleEditForm(_table, _key, _columns, id);
        if (form.ShowDialog() == DialogResult.OK) LoadData();
    }

    private void Delete()
    {
        var id = SelectedId();
        if (id is null) return;
        if (MessageBox.Show("A deshironi ta fshini rreshtin?", "Fshirje", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Database.Execute($"DELETE FROM {_table} WHERE {_key}=@id", ("@id", id.Value));
        LoadData();
    }
}

public sealed class SimpleEditForm : Form
{
    private readonly string _table;
    private readonly string _key;
    private readonly string[] _columns;
    private readonly int? _id;
    private readonly Dictionary<string, TextBox> _inputs = new();

    public SimpleEditForm(string table, string key, string[] columns, int? id)
    {
        _table = table;
        _key = key;
        _columns = columns;
        _id = id;
        Text = id is null ? "Shto" : "Edito";
        Size = new Size(560, 620);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Ui.PageBackground;

        var shell = Ui.DialogLayout();
        Controls.Add(shell);
        shell.Controls.Add(Ui.Title(Text), 0, 0);

        var form = Ui.FormGrid();
        shell.Controls.Add(form, 0, 1);

        for (var i = 0; i < columns.Length; i++)
        {
            var input = Ui.TextBox();
            _inputs[columns[i]] = input;
            Ui.AddField(form, columns[i], input, i);
        }

        var actions = Ui.DialogActions();
        actions.Controls.Add(Ui.SecondaryButton("Anulo", (_, _) => DialogResult = DialogResult.Cancel));
        actions.Controls.Add(Ui.PrimaryButton("Ruaj", (_, _) => Save()));
        shell.Controls.Add(actions, 0, 2);

        if (id is not null) LoadData();
    }

    private void LoadData()
    {
        var table = Database.Query($"SELECT * FROM {_table} WHERE {_key}=@id", ("@id", _id));
        if (table.Rows.Count == 0) return;
        foreach (var column in _columns)
        {
            _inputs[column].Text = table.Rows[0][column]?.ToString();
        }
    }

    private void Save()
    {
        if (_table == "Staff" && _id is null)
        {
            var cols = string.Join(",", _columns.Concat(new[] { "PasswordHash" }));
            var names = string.Join(",", _columns.Select(c => "@" + c).Concat(new[] { "@PasswordHash" }));
            var parameters = _columns.Select(c => ("@" + c, (object?)_inputs[c].Text)).Append(("@PasswordHash", Database.HashPassword("123456"))).ToArray();
            Database.Execute($"INSERT INTO Staff({cols}) VALUES({names})", parameters);
        }
        else if (_id is null)
        {
            var cols = string.Join(",", _columns);
            var names = string.Join(",", _columns.Select(c => "@" + c));
            Database.Execute($"INSERT INTO {_table}({cols}) VALUES({names})", _columns.Select(c => ("@" + c, (object?)_inputs[c].Text)).ToArray());
        }
        else
        {
            var set = string.Join(",", _columns.Select(c => $"{c}=@{c}"));
            var parameters = _columns.Select(c => ("@" + c, (object?)_inputs[c].Text)).Append(("@id", (object?)_id)).ToArray();
            Database.Execute($"UPDATE {_table} SET {set} WHERE {_key}=@id", parameters);
        }
        DialogResult = DialogResult.OK;
    }
}

public sealed class SettingsControl : UserControl
{
    private readonly TextBox _name = Ui.TextBox();
    private readonly TextBox _address = Ui.TextBox();
    private readonly TextBox _fiscal = Ui.TextBox();

    public SettingsControl()
    {
        var page = Ui.Page();
        Controls.Add(page);

        var card = Ui.Card();
        card.Padding = new Padding(22);
        var shell = new TableLayoutPanel { Dock = DockStyle.Top, RowCount = 5, ColumnCount = 1, Height = 270 };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(shell);

        shell.Controls.Add(Ui.LabeledControl("Emri", _name), 0, 0);
        shell.Controls.Add(Ui.LabeledControl("Adresa", _address), 0, 1);
        shell.Controls.Add(Ui.LabeledControl("Numri fiskal", _fiscal), 0, 2);
        shell.Controls.Add(Ui.PrimaryButton("Ruaj", (_, _) => Save()), 0, 3);

        page.Controls.Add(card, 0, 0);
        page.SetRowSpan(card, 2);
        _name.Text = Get("SupermarketName");
        _address.Text = Get("Address");
        _fiscal.Text = Get("FiscalNumber");
    }

    private static string Get(string key) => Database.Scalar("SELECT Value FROM Settings WHERE Key=@key", ("@key", key))?.ToString() ?? "";
    private static void Set(string key, string value) => Database.Execute("INSERT INTO Settings(Key,Value) VALUES(@key,@value) ON CONFLICT(Key) DO UPDATE SET Value=@value", ("@key", key), ("@value", value));
    private void Save()
    {
        Set("SupermarketName", _name.Text);
        Set("Address", _address.Text);
        Set("FiscalNumber", _fiscal.Text);
        MessageBox.Show("Settings u ruajten.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

public sealed class BackupControl : UserControl
{
    public BackupControl()
    {
        var page = Ui.Page();
        Controls.Add(page);

        var card = Ui.Card();
        card.Padding = new Padding(22);
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, RowCount = 3, ColumnCount = 1, Height = 180 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        card.Controls.Add(layout);

        layout.Controls.Add(Ui.SectionTitle("Backup databaze"), 0, 0);
        layout.Controls.Add(Ui.MutedLabel($"Databaza: {Database.DbPath}"), 0, 1);
        layout.Controls.Add(Ui.PrimaryButton("Krijo backup", (_, _) =>
        {
            using var dialog = new FolderBrowserDialog();
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                Database.BackupDatabase(dialog.SelectedPath);
                MessageBox.Show("Backup u krijua me sukses.", "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }), 0, 2);
        page.Controls.Add(card, 0, 0);
        page.SetRowSpan(card, 2);
    }
}

public static class Ui
{
    public static readonly Color PageBackground = Color.FromArgb(244, 247, 251);
    public static readonly Color Sidebar = Color.FromArgb(25, 34, 48);
    public static readonly Color SidebarHover = Color.FromArgb(37, 49, 68);
    public static readonly Color Primary = Color.FromArgb(15, 98, 254);
    public static readonly Color Danger = Color.FromArgb(190, 30, 45);
    public static readonly Color TextColor = Color.FromArgb(28, 35, 45);
    public static readonly Color MutedText = Color.FromArgb(101, 112, 128);
    public static readonly Color Border = Color.FromArgb(220, 226, 235);
    public static readonly Font BodyFont = new("Segoe UI", 9.5f);
    public static readonly Font LabelFont = new("Segoe UI Semibold", 9f, FontStyle.Bold);

    public static TableLayoutPanel Page()
    {
        var page = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = PageBackground };
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return page;
    }

    public static Panel Card() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };

    public static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        Padding = new Padding(0, 8, 0, 8),
        BackColor = PageBackground
    };

    public static Panel GridPanel(DataGridView grid)
    {
        var panel = Card();
        panel.Padding = new Padding(1);
        grid.Dock = DockStyle.Fill;
        panel.Controls.Add(grid);
        return panel;
    }

    public static DataGridView Grid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            Font = BodyFont,
            ColumnHeadersHeight = 38,
            RowTemplate = { Height = 34 }
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 241, 248);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextColor;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(222, 235, 255);
        grid.DefaultCellStyle.SelectionForeColor = TextColor;
        grid.GridColor = Color.FromArgb(229, 234, 242);
        return grid;
    }

    public static TextBox TextBox(string text = "", bool password = false) => new()
    {
        Text = text,
        UseSystemPasswordChar = password,
        Width = 240,
        Height = 34,
        Font = BodyFont,
        BorderStyle = BorderStyle.FixedSingle
    };

    public static ComboBox Combo() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 220,
        Height = 34,
        Font = BodyFont
    };

    public static NumericUpDown Money(decimal max = 99999) => new()
    {
        DecimalPlaces = 2,
        Maximum = max,
        Width = 120,
        Height = 34,
        Font = BodyFont
    };

    public static Label Title(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 17, FontStyle.Bold),
        ForeColor = TextColor,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public static Label HeaderTitle(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 18, FontStyle.Bold),
        ForeColor = TextColor,
        TextAlign = ContentAlignment.BottomLeft
    };

    public static Label SectionTitle(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
        ForeColor = TextColor,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public static Label FieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = false,
        Width = 120,
        Height = 30,
        Font = LabelFont,
        ForeColor = MutedText,
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(4, 4, 4, 4)
    };

    public static Label MutedLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9),
        ForeColor = MutedText,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public static Label AmountLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 22, FontStyle.Bold),
        ForeColor = TextColor,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public static Button PrimaryButton(string text, EventHandler click) => Button(text, click, Primary, Color.White);
    public static Button SecondaryButton(string text, EventHandler click) => Button(text, click, Color.White, TextColor, Border);
    public static Button DangerButton(string text, EventHandler click) => Button(text, click, Danger, Color.White);

    private static Button Button(string text, EventHandler click, Color back, Color fore, Color? border = null)
    {
        var button = new Button
        {
            Text = text,
            Width = 126,
            Height = 36,
            BackColor = back,
            ForeColor = fore,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold),
            Margin = new Padding(4)
        };
        button.FlatAppearance.BorderSize = border is null ? 0 : 1;
        if (border is not null) button.FlatAppearance.BorderColor = border.Value;
        button.Click += click;
        return button;
    }

    public static Button SidebarButton(string text, bool enabled)
    {
        var button = new Button
        {
            Text = text,
            Width = 198,
            Height = 40,
            Enabled = enabled,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(14, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 8),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold)
        };
        StyleSidebarButton(button, enabled, active: false);
        return button;
    }

    public static void StyleSidebarButton(Button button, bool enabled, bool active)
    {
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = active ? Primary : SidebarHover;
        button.ForeColor = enabled ? Color.White : Color.FromArgb(125, 137, 153);
    }

    public static Panel Metric(string title, string value, Color accent)
    {
        var panel = Card();
        panel.Margin = new Padding(0, 0, 14, 0);
        panel.Padding = new Padding(16);

        var accentBar = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accent };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(14, 0, 0, 0) };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, Font = LabelFont, ForeColor = MutedText, TextAlign = ContentAlignment.BottomLeft }, 0, 0);
        layout.Controls.Add(new Label { Text = value, Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 19, FontStyle.Bold), ForeColor = TextColor, TextAlign = ContentAlignment.TopLeft }, 0, 1);

        panel.Controls.Add(layout);
        panel.Controls.Add(accentBar);
        return panel;
    }

    public static TableLayoutPanel DialogLayout()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(24), BackColor = PageBackground };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        return layout;
    }

    public static TableLayoutPanel FormGrid()
    {
        var form = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 12, BackColor = Color.White, Padding = new Padding(16) };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 12; i++) form.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        return form;
    }

    public static void AddField(TableLayoutPanel form, string label, Control input, int row)
    {
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(4, 4, 4, 4);
        form.Controls.Add(FieldLabel(label), 0, row);
        form.Controls.Add(input, 1, row);
    }

    public static FlowLayoutPanel DialogActions() => new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.RightToLeft,
        WrapContents = false,
        Padding = new Padding(0, 10, 0, 0)
    };

    public static Control LabeledControl(string label, Control input)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        input.Dock = DockStyle.Fill;
        layout.Controls.Add(FieldLabel(label), 0, 0);
        layout.Controls.Add(input, 1, 0);
        return layout;
    }

    public static void ExportCsv(DataGridView grid)
    {
        using var dialog = new SaveFileDialog { Filter = "CSV file|*.csv", FileName = "report.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var lines = new List<string>
        {
            string.Join(",", grid.Columns.Cast<DataGridViewColumn>().Select(c => Escape(c.HeaderText)))
        };
        foreach (DataGridViewRow row in grid.Rows)
        {
            lines.Add(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c => Escape(c.Value?.ToString() ?? ""))));
        }
        File.WriteAllLines(dialog.FileName, lines);
        MessageBox.Show("Raporti u eksportua.", "Raporte", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static void PrintGrid(DataGridView grid, string title)
    {
        var document = new PrintDocument();
        document.PrintPage += (_, e) =>
        {
            var y = 20;
            e.Graphics!.DrawString(title, new Font("Arial", 14, FontStyle.Bold), Brushes.Black, 20, y);
            y += 35;
            foreach (DataGridViewRow row in grid.Rows)
            {
                var text = string.Join(" | ", row.Cells.Cast<DataGridViewCell>().Select(c => c.Value?.ToString()));
                e.Graphics.DrawString(text, new Font("Arial", 8), Brushes.Black, 20, y);
                y += 18;
                if (y > e.MarginBounds.Bottom) break;
            }
        };
        using var preview = new PrintPreviewDialog { Document = document, Width = 900, Height = 700 };
        preview.ShowDialog();
    }

    private static string Escape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
