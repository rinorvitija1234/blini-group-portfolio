using Microsoft.Data.SqlClient;

namespace SchoolLibraryManager;

public sealed class LoginForm : Form
{
    private readonly TextBox _username = Ui.TextBox("Username");
    private readonly TextBox _password = Ui.TextBox("Password");

    public LoginForm()
    {
        Text = "School Library Manager - Login";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(420, 310);
        BackColor = Ui.Surface;
        MaximizeBox = false;

        _password.UseSystemPasswordChar = true;

        var title = new Label
        {
            Text = "School Library Manager",
            Dock = DockStyle.Top,
            Height = 70,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = Ui.Ink
        };

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(45, 15, 45, 35),
            RowCount = 5,
            ColumnCount = 1
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _username.Dock = DockStyle.Fill;
        _password.Dock = DockStyle.Fill;
        panel.Controls.Add(_username, 0, 0);
        panel.Controls.Add(_password, 0, 1);
        panel.Controls.Add(Ui.Button("Login", Login), 0, 3);

        Controls.Add(panel);
        Controls.Add(title);
        AcceptButton = (Button)panel.GetControlFromPosition(0, 3)!;
    }

    private void Login(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            Ui.ShowError("Username dhe password duhet te plotesohen.");
            return;
        }

        var table = Database.GetDataTable(
            "SELECT TOP 1 FullName, Role FROM Users WHERE Username=@u AND Password=@p",
            Database.Param("@u", _username.Text.Trim()),
            Database.Param("@p", _password.Text));

        if (table.Rows.Count == 0)
        {
            Ui.ShowError("Te dhenat e login nuk jane te sakta.");
            return;
        }

        Hide();
        var dashboard = new DashboardForm(table.Rows[0]["FullName"].ToString() ?? "User");
        dashboard.FormClosed += (_, _) => Close();
        dashboard.Show();
    }
}
