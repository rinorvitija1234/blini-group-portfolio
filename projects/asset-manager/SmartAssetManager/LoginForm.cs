using System.Data;
using Microsoft.Data.SqlClient;

namespace SmartAssetManager;

public sealed class LoginForm : Form
{
    private readonly TextBox txtUsername = new() { Width = 260 };
    private readonly TextBox txtPassword = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly Label lblMessage = new() { ForeColor = Color.Firebrick, AutoSize = true };
    private readonly CheckBox chkShowPassword = new() { Text = "Show password", AutoSize = true };
    private readonly DatabaseConnection db = new();

    public LoginForm()
    {
        Text = "Smart Asset Manager - Login";
        MinimumSize = new Size(430, 360);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        var title = new Label
        {
            Text = "Smart Asset Manager",
            Font = new Font("Segoe UI Semibold", 20F),
            AutoSize = true,
            ForeColor = Color.FromArgb(31, 53, 78)
        };
        var subtitle = new Label { Text = "Login with admin/admin123 or staff/staff123", AutoSize = true, ForeColor = Color.DimGray };
        var btnLogin = new Button { Text = "Login", Width = 260, Height = 38, BackColor = Color.FromArgb(31, 107, 166), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnLogin.Click += (_, _) => Login();
        chkShowPassword.CheckedChanged += (_, _) => txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(42), ColumnCount = 1, RowCount = 9 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(title);
        panel.Controls.Add(subtitle);
        panel.Controls.Add(new Label { Text = "Username", AutoSize = true });
        panel.Controls.Add(txtUsername);
        panel.Controls.Add(new Label { Text = "Password", AutoSize = true });
        panel.Controls.Add(txtPassword);
        panel.Controls.Add(chkShowPassword);
        panel.Controls.Add(btnLogin);
        panel.Controls.Add(lblMessage);
        Controls.Add(panel);

        AcceptButton = btnLogin;
        Shown += (_, _) => InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        try
        {
            DatabaseConnection.EnsureDatabase();
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Database setup failed: " + ex.Message;
        }
    }

    private void Login()
    {
        if (string.IsNullOrWhiteSpace(txtUsername.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
        {
            lblMessage.Text = "Username and password are required.";
            return;
        }

        try
        {
            var table = db.GetTable(
                "SELECT TOP 1 UserID, FullName, Username, Role FROM Users WHERE Username=@u AND PasswordHash=@p AND IsActive=1",
                new SqlParameter("@u", txtUsername.Text.Trim()),
                new SqlParameter("@p", txtPassword.Text));

            if (table.Rows.Count == 0)
            {
                lblMessage.Text = "Invalid username or password.";
                return;
            }

            var row = table.Rows[0];
            var user = new CurrentUser((int)row["UserID"], row["FullName"].ToString()!, row["Username"].ToString()!, row["Role"].ToString()!);
            Hide();
            using var dashboard = new DashboardForm(user);
            dashboard.ShowDialog();
            Show();
            txtPassword.Clear();
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Login error: " + ex.Message;
        }
    }
}
