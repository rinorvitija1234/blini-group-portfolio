namespace RestaurantPOS;

public sealed class LoginForm : Form
{
    private readonly TextBox _username = new() { Text = "admin" };
    private readonly TextBox _password = new() { Text = "admin123", UseSystemPasswordChar = true };

    public LoginForm()
    {
        Text = "Restaurant POS - Login";
        Width = 520;
        Height = 420;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(241, 244, 248);
        Font = new Font("Segoe UI", 10F);

        var card = new Panel { Width = 390, Height = 310, BackColor = Color.White, Left = 58, Top = 42, Padding = new Padding(28) };
        card.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle, Color.FromArgb(218, 225, 235), ButtonBorderStyle.Solid);
        Controls.Add(card);

        var title = new Label { Text = "Restaurant POS", Font = new Font("Segoe UI Semibold", 22, FontStyle.Bold), Dock = DockStyle.Top, Height = 46, ForeColor = Color.FromArgb(23, 32, 42) };
        var subtitle = new Label { Text = "Hyrje per stafin e restorantit", Dock = DockStyle.Top, Height = 28, ForeColor = Color.FromArgb(90, 103, 121) };
        var login = new Button { Text = "Hyr ne sistem", Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(15, 118, 110), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold) };
        login.FlatAppearance.BorderSize = 0;
        var hint = new Label { Text = "Demo: admin/admin123, manager/manager123, waiter/waiter123", Dock = DockStyle.Bottom, Height = 34, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5F) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 8 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.Controls.Add(title, 0, 0);
        panel.Controls.Add(subtitle, 0, 1);
        panel.Controls.Add(new Label { Text = "Perdoruesi", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(90, 103, 121) }, 0, 2);
        panel.Controls.Add(_username, 0, 3);
        panel.Controls.Add(new Label { Text = "Fjalekalimi", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(90, 103, 121) }, 0, 4);
        panel.Controls.Add(_password, 0, 5);
        panel.Controls.Add(login, 0, 6);
        panel.Controls.Add(hint, 0, 7);
        card.Controls.Add(panel);

        AcceptButton = login;
        login.Click += (_, _) => DoLogin();
    }

    private void DoLogin()
    {
        var user = Database.Login(_username.Text.Trim(), _password.Text);
        if (user is null)
        {
            MessageBox.Show("Login i pasakte.", "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Session.CurrentUser = user;
        Hide();
        using var main = new MainForm();
        main.ShowDialog(this);
        Close();
    }
}
