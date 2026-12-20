using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SmartAssetManager;

public sealed class DashboardForm : Form
{
    private readonly CurrentUser user;
    private readonly Panel content = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly Label title = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 16F), ForeColor = Color.FromArgb(31, 53, 78) };

    public DashboardForm(CurrentUser currentUser)
    {
        user = currentUser;
        Text = "Smart Asset Manager";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1120, 720);
        Font = new Font("Segoe UI", 9.5F);

        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 210,
            BackColor = Color.FromArgb(31, 53, 78),
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(12),
            WrapContents = false
        };
        sidebar.Controls.Add(new Label
        {
            Text = "Smart Asset\nManager",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 17F),
            Height = 78,
            Width = 176
        });
        AddNav(sidebar, "Dashboard", () => ShowPage("Dashboard", new DashboardHome()));
        AddNav(sidebar, "Categories", () => ShowPage("Categories", new CategoriesPage()));
        AddNav(sidebar, "Assets", () => ShowPage("Assets", new AssetsPage()));
        AddNav(sidebar, "Borrowers", () => ShowPage("Borrowers", new BorrowersPage()));
        AddNav(sidebar, "Loans", () => ShowPage("Loans", new LoansPage(user)));
        AddNav(sidebar, "Returns", () => ShowPage("Returns", new ReturnsPage()));
        AddNav(sidebar, "Maintenance", () => ShowPage("Maintenance", new MaintenancePage(user)));
        AddNav(sidebar, "Reports", () => ShowPage("Reports", new ReportsPage()));
        AddNav(sidebar, "Logout", Close);

        var header = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Color.WhiteSmoke, Padding = new Padding(18, 14, 18, 8) };
        title.Text = "Dashboard";
        var userLabel = new Label { Dock = DockStyle.Right, Width = 360, TextAlign = ContentAlignment.MiddleRight, Text = $"{user.FullName} ({user.Role})" };
        header.Controls.Add(userLabel);
        header.Controls.Add(title);

        Controls.Add(content);
        Controls.Add(header);
        Controls.Add(sidebar);
        ShowPage("Dashboard", new DashboardHome());
    }

    private static void AddNav(FlowLayoutPanel sidebar, string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            Width = 176,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(42, 69, 101),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            Margin = new Padding(0, 3, 0, 3)
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => action();
        sidebar.Controls.Add(button);
    }

    private void ShowPage(string pageTitle, Control page)
    {
        title.Text = pageTitle;
        content.Controls.Clear();
        page.Dock = DockStyle.Fill;
        content.Controls.Add(page);
    }
}

public sealed class DashboardHome : UserControl
{
    private readonly DatabaseConnection db = new();

    public DashboardHome()
    {
        Padding = new Padding(18);
        Load += (_, _) => RefreshStats();
    }

    private void RefreshStats()
    {
        Controls.Clear();
        var grid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 260, ColumnCount = 3, RowCount = 2 };
        for (var i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        AddCard(grid, "Total assets", Count("SELECT COUNT(*) FROM Assets"), Color.FromArgb(31, 107, 166));
        AddCard(grid, "Available", Count("SELECT COUNT(*) FROM Assets WHERE Status='Available'"), Color.FromArgb(29, 128, 94));
        AddCard(grid, "Borrowed", Count("SELECT COUNT(*) FROM Assets WHERE Status='Borrowed'"), Color.FromArgb(189, 112, 32));
        AddCard(grid, "In maintenance", Count("SELECT COUNT(*) FROM Assets WHERE Status='In Maintenance'"), Color.FromArgb(127, 92, 166));
        AddCard(grid, "Damaged", Count("SELECT COUNT(*) FROM Assets WHERE Status='Damaged'"), Color.FromArgb(177, 61, 68));
        AddCard(grid, "Overdue loans", Count("SELECT COUNT(*) FROM Loans WHERE LoanStatus='Active' AND ExpectedReturnDate < CAST(GETDATE() AS DATE)"), Color.FromArgb(97, 97, 97));
        Controls.Add(grid);
    }

    private int Count(string sql) => Convert.ToInt32(db.Scalar(sql) ?? 0);

    private static void AddCard(TableLayoutPanel grid, string label, int value, Color color)
    {
        var card = new Panel { BackColor = color, Margin = new Padding(8), Padding = new Padding(16) };
        card.Controls.Add(new Label { Text = value.ToString(), ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 28F), Dock = DockStyle.Top, Height = 58 });
        card.Controls.Add(new Label { Text = label, ForeColor = Color.WhiteSmoke, Font = new Font("Segoe UI", 11F), Dock = DockStyle.Bottom, Height = 32 });
        grid.Controls.Add(card);
    }
}

public abstract class DataPage : UserControl
{
    protected readonly DatabaseConnection Db = new();
    protected readonly DataGridView Grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White
    };

    protected DataPage()
    {
        Padding = new Padding(14);
    }

    protected static TextBox TextBox(int width = 180) => new() { Width = width };
    protected static ComboBox Combo(params string[] items)
    {
        var c = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        c.Items.AddRange(items);
        if (items.Length > 0) c.SelectedIndex = 0;
        return c;
    }

    protected static DateTimePicker DatePicker() => new() { Width = 180, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    protected static NumericUpDown MoneyBox() => new() { Width = 180, DecimalPlaces = 2, Maximum = 1000000, Minimum = 0 };
    protected static Button ActionButton(string text, EventHandler handler)
    {
        var b = new Button { Text = text, Width = 88, Height = 31, Margin = new Padding(4), BackColor = Color.FromArgb(31, 107, 166), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        b.FlatAppearance.BorderSize = 0;
        b.Click += handler;
        return b;
    }

    protected static void AddField(TableLayoutPanel panel, string label, Control control)
    {
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 8, 4, 4) });
        panel.Controls.Add(control);
    }

    protected int SelectedId(string columnName)
    {
        if (Grid.CurrentRow?.DataBoundItem is DataRowView row)
            return Convert.ToInt32(row[columnName]);
        return 0;
    }

    protected static SqlParameter P(string name, object? value) => new(name, value ?? DBNull.Value);

    protected void ShowError(Exception ex) => MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
}

public sealed class CategoriesPage : DataPage
{
    private readonly TextBox name = TextBox();
    private readonly TextBox desc = TextBox(300);

    public CategoriesPage()
    {
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 92, ColumnCount = 6 };
        AddField(form, "Name", name);
        AddField(form, "Description", desc);
        form.Controls.Add(ActionButton("Add", (_, _) => Add()));
        form.Controls.Add(ActionButton("Update", (_, _) => UpdateRow()));
        form.Controls.Add(ActionButton("Delete", (_, _) => Delete()));
        Grid.SelectionChanged += (_, _) => Fill();
        Controls.Add(Grid);
        Controls.Add(form);
        Load += (_, _) => LoadData();
    }

    private void LoadData() => Grid.DataSource = Db.GetTable("SELECT CategoryID, CategoryName, Description FROM Categories ORDER BY CategoryName");
    private void Fill()
    {
        if (Grid.CurrentRow?.DataBoundItem is not DataRowView r) return;
        name.Text = r["CategoryName"].ToString();
        desc.Text = r["Description"].ToString();
    }
    private void Add()
    {
        if (string.IsNullOrWhiteSpace(name.Text)) { MessageBox.Show("Category name is required."); return; }
        try { Db.Execute("INSERT INTO Categories (CategoryName, Description) VALUES (@n,@d)", P("@n", name.Text.Trim()), P("@d", desc.Text.Trim())); LoadData(); }
        catch (Exception ex) { ShowError(ex); }
    }
    private void UpdateRow()
    {
        var id = SelectedId("CategoryID"); if (id == 0) return;
        try { Db.Execute("UPDATE Categories SET CategoryName=@n, Description=@d WHERE CategoryID=@id", P("@n", name.Text.Trim()), P("@d", desc.Text.Trim()), P("@id", id)); LoadData(); }
        catch (Exception ex) { ShowError(ex); }
    }
    private void Delete()
    {
        var id = SelectedId("CategoryID"); if (id == 0) return;
        try { Db.Execute("DELETE FROM Categories WHERE CategoryID=@id", P("@id", id)); LoadData(); }
        catch (Exception ex) { ShowError(ex); }
    }
}

public sealed class AssetsPage : DataPage
{
    private readonly TextBox search = TextBox(240);
    private readonly TextBox assetName = TextBox();
    private readonly ComboBox category = new() { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox serial = TextBox();
    private readonly TextBox brand = TextBox();
    private readonly TextBox model = TextBox();
    private readonly DateTimePicker purchaseDate = DatePicker();
    private readonly NumericUpDown price = MoneyBox();
    private readonly TextBox location = TextBox();
    private readonly ComboBox status = Combo("Available", "Borrowed", "In Maintenance", "Damaged");
    private readonly TextBox notes = TextBox(300);

    public AssetsPage()
    {
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 164, ColumnCount = 8 };
        AddField(form, "Name", assetName); AddField(form, "Category", category); AddField(form, "Serial", serial); AddField(form, "Brand", brand);
        AddField(form, "Model", model); AddField(form, "Purchase date", purchaseDate); AddField(form, "Price", price); AddField(form, "Location", location);
        AddField(form, "Status", status); AddField(form, "Notes", notes); AddField(form, "Search", search);
        form.Controls.Add(ActionButton("Search", (_, _) => LoadData()));
        form.Controls.Add(ActionButton("Add", (_, _) => Add()));
        form.Controls.Add(ActionButton("Update", (_, _) => UpdateRow()));
        form.Controls.Add(ActionButton("Delete", (_, _) => Delete()));
        Grid.SelectionChanged += (_, _) => Fill();
        Controls.Add(Grid);
        Controls.Add(form);
        Load += (_, _) => { LoadCategories(); LoadData(); };
    }

    private void LoadCategories()
    {
        category.DisplayMember = "CategoryName";
        category.ValueMember = "CategoryID";
        category.DataSource = Db.GetTable("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName");
    }
    private void LoadData()
    {
        Grid.DataSource = Db.GetTable("""
SELECT a.AssetID, a.AssetName, c.CategoryName, a.CategoryID, a.SerialNumber, a.Brand, a.Model, a.PurchaseDate, a.PurchasePrice, a.Location, a.Status, a.Notes
FROM Assets a JOIN Categories c ON a.CategoryID=c.CategoryID
WHERE @s='' OR a.AssetName LIKE '%' + @s + '%' OR a.SerialNumber LIKE '%' + @s + '%' OR a.Status LIKE '%' + @s + '%'
ORDER BY a.AssetID DESC
""", P("@s", search.Text.Trim()));
        if (Grid.Columns.Contains("CategoryID")) Grid.Columns["CategoryID"]!.Visible = false;
    }
    private bool ValidateAsset()
    {
        if (string.IsNullOrWhiteSpace(assetName.Text) || string.IsNullOrWhiteSpace(serial.Text)) { MessageBox.Show("Asset name and serial number are required."); return false; }
        if (purchaseDate.Value.Date > DateTime.Today) { MessageBox.Show("Purchase date cannot be in the future."); return false; }
        return true;
    }
    private void Fill()
    {
        if (Grid.CurrentRow?.DataBoundItem is not DataRowView r) return;
        assetName.Text = r["AssetName"].ToString(); category.SelectedValue = r["CategoryID"]; serial.Text = r["SerialNumber"].ToString();
        brand.Text = r["Brand"].ToString(); model.Text = r["Model"].ToString(); location.Text = r["Location"].ToString(); status.Text = r["Status"].ToString(); notes.Text = r["Notes"].ToString();
        purchaseDate.Value = r["PurchaseDate"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(r["PurchaseDate"]);
        price.Value = r["PurchasePrice"] == DBNull.Value ? 0 : Convert.ToDecimal(r["PurchasePrice"]);
    }
    private SqlParameter[] AssetParams(int? id = null) => new[]
    {
        P("@id", id), P("@n", assetName.Text.Trim()), P("@c", category.SelectedValue), P("@s", serial.Text.Trim()), P("@b", brand.Text.Trim()),
        P("@m", model.Text.Trim()), P("@pd", purchaseDate.Value.Date), P("@pr", price.Value), P("@l", location.Text.Trim()), P("@st", status.Text), P("@no", notes.Text.Trim())
    };
    private void Add()
    {
        if (!ValidateAsset()) return;
        try { Db.Execute("INSERT INTO Assets (AssetName,CategoryID,SerialNumber,Brand,Model,PurchaseDate,PurchasePrice,Location,Status,Notes) VALUES (@n,@c,@s,@b,@m,@pd,@pr,@l,@st,@no)", AssetParams()); LoadData(); }
        catch (Exception ex) { ShowError(ex); }
    }
    private void UpdateRow()
    {
        var id = SelectedId("AssetID"); if (id == 0 || !ValidateAsset()) return;
        try { Db.Execute("UPDATE Assets SET AssetName=@n,CategoryID=@c,SerialNumber=@s,Brand=@b,Model=@m,PurchaseDate=@pd,PurchasePrice=@pr,Location=@l,Status=@st,Notes=@no WHERE AssetID=@id", AssetParams(id)); LoadData(); }
        catch (Exception ex) { ShowError(ex); }
    }
    private void Delete()
    {
        var id = SelectedId("AssetID"); if (id == 0) return;
        try { Db.Execute("DELETE FROM Assets WHERE AssetID=@id", P("@id", id)); LoadData(); }
        catch (Exception ex) { ShowError(ex); }
    }
}

public sealed class BorrowersPage : DataPage
{
    private readonly TextBox first = TextBox();
    private readonly TextBox last = TextBox();
    private readonly ComboBox type = Combo("Student", "Teacher", "Staff", "External");
    private readonly TextBox email = TextBox();
    private readonly TextBox phone = TextBox();
    private readonly TextBox dept = TextBox();

    public BorrowersPage()
    {
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 120, ColumnCount = 8 };
        AddField(form, "First name", first); AddField(form, "Last name", last); AddField(form, "Type", type); AddField(form, "Email", email);
        AddField(form, "Phone", phone); AddField(form, "Class/Department", dept);
        form.Controls.Add(ActionButton("Add", (_, _) => Add())); form.Controls.Add(ActionButton("Update", (_, _) => UpdateRow())); form.Controls.Add(ActionButton("Delete", (_, _) => Delete()));
        Grid.SelectionChanged += (_, _) => Fill();
        Controls.Add(Grid); Controls.Add(form); Load += (_, _) => LoadData();
    }
    private void LoadData() => Grid.DataSource = Db.GetTable("SELECT BorrowerID, FirstName, LastName, BorrowerType, Email, Phone, ClassOrDepartment FROM Borrowers ORDER BY LastName");
    private bool Valid()
    {
        if (string.IsNullOrWhiteSpace(first.Text) || string.IsNullOrWhiteSpace(last.Text)) { MessageBox.Show("First and last name are required."); return false; }
        if (!string.IsNullOrWhiteSpace(email.Text) && !Regex.IsMatch(email.Text, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) { MessageBox.Show("Email format is not valid."); return false; }
        return true;
    }
    private void Fill()
    {
        if (Grid.CurrentRow?.DataBoundItem is not DataRowView r) return;
        first.Text = r["FirstName"].ToString(); last.Text = r["LastName"].ToString(); type.Text = r["BorrowerType"].ToString();
        email.Text = r["Email"].ToString(); phone.Text = r["Phone"].ToString(); dept.Text = r["ClassOrDepartment"].ToString();
    }
    private SqlParameter[] Params(int? id = null) => new[] { P("@id", id), P("@f", first.Text.Trim()), P("@l", last.Text.Trim()), P("@t", type.Text), P("@e", email.Text.Trim()), P("@p", phone.Text.Trim()), P("@d", dept.Text.Trim()) };
    private void Add() { if (!Valid()) return; try { Db.Execute("INSERT INTO Borrowers (FirstName,LastName,BorrowerType,Email,Phone,ClassOrDepartment) VALUES (@f,@l,@t,@e,@p,@d)", Params()); LoadData(); } catch (Exception ex) { ShowError(ex); } }
    private void UpdateRow() { var id = SelectedId("BorrowerID"); if (id == 0 || !Valid()) return; try { Db.Execute("UPDATE Borrowers SET FirstName=@f,LastName=@l,BorrowerType=@t,Email=@e,Phone=@p,ClassOrDepartment=@d WHERE BorrowerID=@id", Params(id)); LoadData(); } catch (Exception ex) { ShowError(ex); } }
    private void Delete() { var id = SelectedId("BorrowerID"); if (id == 0) return; try { Db.Execute("DELETE FROM Borrowers WHERE BorrowerID=@id", P("@id", id)); LoadData(); } catch (Exception ex) { ShowError(ex); } }
}

public sealed class LoansPage : DataPage
{
    private readonly CurrentUser user;
    private readonly ComboBox asset = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox borrower = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker loanDate = DatePicker();
    private readonly DateTimePicker dueDate = DatePicker();
    private readonly TextBox notes = TextBox(300);

    public LoansPage(CurrentUser currentUser)
    {
        user = currentUser;
        dueDate.Value = DateTime.Today.AddDays(7);
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 98, ColumnCount = 8 };
        AddField(form, "Available asset", asset); AddField(form, "Borrower", borrower); AddField(form, "Loan date", loanDate); AddField(form, "Return date", dueDate); AddField(form, "Notes", notes);
        form.Controls.Add(ActionButton("Issue", (_, _) => Issue()));
        Controls.Add(Grid); Controls.Add(form); Load += (_, _) => RefreshAll();
    }
    private void RefreshAll()
    {
        asset.DisplayMember = "AssetLabel"; asset.ValueMember = "AssetID";
        asset.DataSource = Db.GetTable("SELECT AssetID, AssetName + ' - ' + SerialNumber AS AssetLabel FROM Assets WHERE Status='Available' ORDER BY AssetName");
        borrower.DisplayMember = "BorrowerLabel"; borrower.ValueMember = "BorrowerID";
        borrower.DataSource = Db.GetTable("SELECT BorrowerID, FirstName + ' ' + LastName AS BorrowerLabel FROM Borrowers ORDER BY LastName");
        Grid.DataSource = Db.GetTable("""
SELECT l.LoanID, a.AssetName, b.FirstName + ' ' + b.LastName AS Borrower, l.LoanDate, l.ExpectedReturnDate, l.ActualReturnDate, l.ReturnCondition, l.LoanStatus, l.Notes
FROM Loans l JOIN Assets a ON l.AssetID=a.AssetID JOIN Borrowers b ON l.BorrowerID=b.BorrowerID
ORDER BY l.LoanID DESC
""");
    }
    private void Issue()
    {
        if (asset.SelectedValue is null || borrower.SelectedValue is null) { MessageBox.Show("Select an available asset and borrower."); return; }
        if (dueDate.Value.Date < loanDate.Value.Date) { MessageBox.Show("Return date cannot be before loan date."); return; }
        try
        {
            Db.ExecuteTransaction(
                ("INSERT INTO Loans (AssetID,BorrowerID,IssuedByUserID,LoanDate,ExpectedReturnDate,LoanStatus,Notes) VALUES (@a,@b,@u,@ld,@rd,'Active',@n)",
                    new[] { P("@a", asset.SelectedValue), P("@b", borrower.SelectedValue), P("@u", user.UserId), P("@ld", loanDate.Value.Date), P("@rd", dueDate.Value.Date), P("@n", notes.Text.Trim()) }),
                ("UPDATE Assets SET Status='Borrowed' WHERE AssetID=@a AND Status='Available'", new[] { P("@a", asset.SelectedValue) }));
            RefreshAll();
        }
        catch (Exception ex) { ShowError(ex); }
    }
}

public sealed class ReturnsPage : DataPage
{
    private readonly ComboBox loan = new() { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox condition = Combo("Good", "Damaged", "Needs Service");
    private readonly TextBox notes = TextBox(300);

    public ReturnsPage()
    {
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 80, ColumnCount = 8 };
        AddField(form, "Active loan", loan); AddField(form, "Condition", condition); AddField(form, "Notes", notes);
        form.Controls.Add(ActionButton("Return", (_, _) => ReturnAsset()));
        Controls.Add(Grid); Controls.Add(form); Load += (_, _) => RefreshAll();
    }
    private void RefreshAll()
    {
        loan.DisplayMember = "LoanLabel"; loan.ValueMember = "LoanID";
        loan.DataSource = Db.GetTable("""
SELECT l.LoanID, CAST(l.LoanID AS NVARCHAR(20)) + ' - ' + a.AssetName + ' / ' + b.FirstName + ' ' + b.LastName AS LoanLabel
FROM Loans l JOIN Assets a ON l.AssetID=a.AssetID JOIN Borrowers b ON l.BorrowerID=b.BorrowerID
WHERE l.LoanStatus='Active' ORDER BY l.ExpectedReturnDate
""");
        Grid.DataSource = Db.GetTable("SELECT LoanID, AssetID, BorrowerID, LoanDate, ExpectedReturnDate, LoanStatus FROM Loans WHERE LoanStatus='Active' ORDER BY ExpectedReturnDate");
    }
    private void ReturnAsset()
    {
        if (loan.SelectedValue is null) { MessageBox.Show("Select an active loan."); return; }
        var status = condition.Text == "Good" ? "Available" : condition.Text == "Damaged" ? "Damaged" : "In Maintenance";
        var assetId = Convert.ToInt32(Db.Scalar("SELECT AssetID FROM Loans WHERE LoanID=@id", P("@id", loan.SelectedValue)) ?? 0);
        try
        {
            Db.ExecuteTransaction(
                ("UPDATE Loans SET ActualReturnDate=@d, ReturnCondition=@c, LoanStatus='Returned', Notes=@n WHERE LoanID=@id",
                    new[] { P("@d", DateTime.Today), P("@c", condition.Text), P("@n", notes.Text.Trim()), P("@id", loan.SelectedValue) }),
                ("UPDATE Assets SET Status=@s WHERE AssetID=@a", new[] { P("@s", status), P("@a", assetId) }));
            RefreshAll();
        }
        catch (Exception ex) { ShowError(ex); }
    }
}

public sealed class MaintenancePage : DataPage
{
    private readonly CurrentUser user;
    private readonly ComboBox asset = new() { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox problem = TextBox(420);
    private readonly ComboBox priority = Combo("Low", "Medium", "High", "Critical");
    private readonly ComboBox ticketStatus = Combo("Open", "In Progress", "Resolved");
    private readonly NumericUpDown cost = MoneyBox();
    private readonly TextBox resolution = TextBox(360);

    public MaintenancePage(CurrentUser currentUser)
    {
        user = currentUser;
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 130, ColumnCount = 8 };
        AddField(form, "Asset", asset); AddField(form, "Problem", problem); AddField(form, "Priority", priority); AddField(form, "Status", ticketStatus);
        AddField(form, "Repair cost", cost); AddField(form, "Resolution notes", resolution);
        form.Controls.Add(ActionButton("Add", (_, _) => Add()));
        form.Controls.Add(ActionButton("Update", (_, _) => UpdateRow()));
        Grid.SelectionChanged += (_, _) => Fill();
        Controls.Add(Grid); Controls.Add(form); Load += (_, _) => RefreshAll();
    }
    private void RefreshAll()
    {
        asset.DisplayMember = "AssetLabel"; asset.ValueMember = "AssetID";
        asset.DataSource = Db.GetTable("SELECT AssetID, AssetName + ' - ' + SerialNumber AS AssetLabel FROM Assets ORDER BY AssetName");
        Grid.DataSource = Db.GetTable("""
SELECT t.TicketID, t.AssetID, a.AssetName, t.ProblemDescription, t.Priority, t.TicketStatus, t.OpenDate, t.ResolvedDate, t.RepairCost, t.ResolutionNotes
FROM MaintenanceTickets t JOIN Assets a ON t.AssetID=a.AssetID
ORDER BY t.TicketID DESC
""");
        if (Grid.Columns.Contains("AssetID")) Grid.Columns["AssetID"]!.Visible = false;
    }
    private void Fill()
    {
        if (Grid.CurrentRow?.DataBoundItem is not DataRowView r) return;
        asset.SelectedValue = r["AssetID"]; problem.Text = r["ProblemDescription"].ToString(); priority.Text = r["Priority"].ToString(); ticketStatus.Text = r["TicketStatus"].ToString();
        cost.Value = r["RepairCost"] == DBNull.Value ? 0 : Convert.ToDecimal(r["RepairCost"]); resolution.Text = r["ResolutionNotes"].ToString();
    }
    private bool Valid() { if (string.IsNullOrWhiteSpace(problem.Text)) { MessageBox.Show("Problem description is required."); return false; } return true; }
    private void Add()
    {
        if (!Valid()) return;
        var assetStatus = ticketStatus.Text == "Resolved" ? "Available" : "In Maintenance";
        try
        {
            Db.ExecuteTransaction(
                ("INSERT INTO MaintenanceTickets (AssetID,ReportedByUserID,ProblemDescription,Priority,TicketStatus,OpenDate,ResolvedDate,RepairCost,ResolutionNotes) VALUES (@a,@u,@p,@pr,@s,@o,@r,@c,@n)",
                    new[] { P("@a", asset.SelectedValue), P("@u", user.UserId), P("@p", problem.Text.Trim()), P("@pr", priority.Text), P("@s", ticketStatus.Text), P("@o", DateTime.Today), P("@r", ticketStatus.Text == "Resolved" ? DateTime.Today : null), P("@c", cost.Value), P("@n", resolution.Text.Trim()) }),
                ("UPDATE Assets SET Status=@s WHERE AssetID=@a", new[] { P("@s", assetStatus), P("@a", asset.SelectedValue) }));
            RefreshAll();
        }
        catch (Exception ex) { ShowError(ex); }
    }
    private void UpdateRow()
    {
        var id = SelectedId("TicketID"); if (id == 0 || !Valid()) return;
        var assetStatus = ticketStatus.Text == "Resolved" ? "Available" : "In Maintenance";
        try
        {
            Db.ExecuteTransaction(
                ("UPDATE MaintenanceTickets SET AssetID=@a,ProblemDescription=@p,Priority=@pr,TicketStatus=@s,ResolvedDate=@r,RepairCost=@c,ResolutionNotes=@n WHERE TicketID=@id",
                    new[] { P("@a", asset.SelectedValue), P("@p", problem.Text.Trim()), P("@pr", priority.Text), P("@s", ticketStatus.Text), P("@r", ticketStatus.Text == "Resolved" ? DateTime.Today : null), P("@c", cost.Value), P("@n", resolution.Text.Trim()), P("@id", id) }),
                ("UPDATE Assets SET Status=@s WHERE AssetID=@a", new[] { P("@s", assetStatus), P("@a", asset.SelectedValue) }));
            RefreshAll();
        }
        catch (Exception ex) { ShowError(ex); }
    }
}

public sealed class ReportsPage : DataPage
{
    public ReportsPage()
    {
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };
        buttons.Controls.Add(ActionButton("Available", (_, _) => Query("SELECT AssetName, SerialNumber, Brand, Model, Location FROM Assets WHERE Status='Available'")));
        buttons.Controls.Add(ActionButton("Borrowed", (_, _) => Query("SELECT AssetName, SerialNumber, Location FROM Assets WHERE Status='Borrowed'")));
        buttons.Controls.Add(ActionButton("Damaged", (_, _) => Query("SELECT AssetName, SerialNumber, Notes FROM Assets WHERE Status='Damaged'")));
        buttons.Controls.Add(ActionButton("Maintenance", (_, _) => Query("SELECT AssetName, SerialNumber, Location FROM Assets WHERE Status='In Maintenance'")));
        buttons.Controls.Add(ActionButton("Overdue", (_, _) => Query("""
SELECT l.LoanID, a.AssetName, b.FirstName + ' ' + b.LastName AS Borrower, l.ExpectedReturnDate
FROM Loans l JOIN Assets a ON l.AssetID=a.AssetID JOIN Borrowers b ON l.BorrowerID=b.BorrowerID
WHERE l.LoanStatus='Active' AND l.ExpectedReturnDate < CAST(GETDATE() AS DATE)
""")));
        buttons.Controls.Add(ActionButton("By category", (_, _) => Query("""
SELECT c.CategoryName, COUNT(a.AssetID) AS AssetCount
FROM Categories c LEFT JOIN Assets a ON c.CategoryID=a.CategoryID
GROUP BY c.CategoryName ORDER BY c.CategoryName
""")));
        buttons.Controls.Add(ActionButton("Repair cost", (_, _) => Query("SELECT SUM(ISNULL(RepairCost,0)) AS TotalMaintenanceCost FROM MaintenanceTickets")));
        Controls.Add(Grid);
        Controls.Add(buttons);
        Load += (_, _) => Query("SELECT AssetName, SerialNumber, Status, Location FROM Assets ORDER BY Status, AssetName");
    }
    private void Query(string sql)
    {
        try { Grid.DataSource = Db.GetTable(sql); }
        catch (Exception ex) { ShowError(ex); }
    }
}
