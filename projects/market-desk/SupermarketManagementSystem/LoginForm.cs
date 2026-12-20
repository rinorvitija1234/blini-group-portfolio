namespace SupermarketManagementSystem;

public sealed class LoginForm : Form
{
    private readonly AppDb _db;
    private readonly TextBox _username = new() { Text = "admin" };
    private readonly TextBox _password = new() { UseSystemPasswordChar = true, Text = "admin123" };

    public UserSession? Session { get; private set; }

    public LoginForm(AppDb db)
    {
        _db = db;
        Text = "Supermarket Login";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 310);

        var title = new Label
        {
            Text = "Supermarket Management System",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 70
        };

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(38, 10, 38, 20),
            RowCount = 6,
            ColumnCount = 2
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddRow(panel, 0, "Username", _username);
        AddRow(panel, 1, "Password", _password);

        var login = new Button { Text = "Login", Dock = DockStyle.Fill, Height = 38 };
        login.Click += (_, _) => DoLogin();
        AcceptButton = login;

        var hint = new Label
        {
            Text = "Demo accounts: admin/admin123, manager/manager123, cashier/cashier123",
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Color.DimGray
        };

        panel.Controls.Add(login, 1, 3);
        panel.Controls.Add(hint, 0, 5);
        panel.SetColumnSpan(hint, 2);

        Controls.Add(panel);
        Controls.Add(title);
    }

    private static void AddRow(TableLayoutPanel panel, int row, string label, Control control)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        control.Dock = DockStyle.Fill;
        panel.Controls.Add(control, 1, row);
    }

    private void DoLogin()
    {
        Session = _db.Login(_username.Text, _password.Text);
        if (Session == null)
        {
            MessageBox.Show("Invalid username or password.", "Login failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
