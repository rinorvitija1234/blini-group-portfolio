using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.Services;
using ElectricalInstallationManagement.App.UI;

namespace ElectricalInstallationManagement.App.Forms;

public sealed class LoginForm : Form
{
    private readonly TextBox _username = AppTheme.TextBox("Username");
    private readonly TextBox _password = AppTheme.TextBox("Password");
    private readonly Label _status = new() { AutoSize = false, Height = 40, ForeColor = Color.Firebrick };
    private readonly AuthService _authService;

    public LoginForm()
    {
        _authService = new AuthService(new SqlDatabase(AppSettings.ConnectionString));

        Text = AppSettings.ApplicationName;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(520, 480);
        BackColor = AppTheme.Page;
        Font = AppTheme.NormalFont;

        var card = new Panel
        {
            Width = 420,
            Height = 360,
            BackColor = Color.White,
            Anchor = AnchorStyles.None,
            Padding = new Padding(30)
        };

        var title = new Label
        {
            Text = "Electrical Installation\nManagement System",
            Dock = DockStyle.Top,
            Height = 70,
            Font = new Font("Segoe UI Semibold", 18F),
            ForeColor = AppTheme.Text
        };

        var subtitle = new Label
        {
            Text = "Hyrje e sigurt me role per administrim, finance dhe punetore.",
            Dock = DockStyle.Top,
            Height = 45,
            ForeColor = AppTheme.Muted
        };

        _password.UseSystemPasswordChar = true;

        var login = AppTheme.PrimaryButton("Hyr ne sistem");
        login.Click += async (_, _) => await LoginAsync();
        AcceptButton = login;

        var hint = new Label
        {
            Text = "Demo: admin / Admin123!",
            Dock = DockStyle.Bottom,
            Height = 28,
            ForeColor = AppTheme.Muted
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 7,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(subtitle, 0, 1);
        layout.Controls.Add(_username, 0, 2);
        layout.Controls.Add(_password, 0, 3);
        layout.Controls.Add(login, 0, 4);
        layout.Controls.Add(_status, 0, 5);
        layout.Controls.Add(hint, 0, 6);
        card.Controls.Add(layout);
        Controls.Add(card);

        Resize += (_, _) => CenterCard(card);
        Shown += (_, _) => CenterCard(card);
    }

    private void CenterCard(Control card)
    {
        card.Left = (ClientSize.Width - card.Width) / 2;
        card.Top = (ClientSize.Height - card.Height) / 2;
    }

    private async Task LoginAsync()
    {
        try
        {
            _status.Text = "Duke kontrolluar kredencialet...";
            var user = await _authService.LoginAsync(_username.Text.Trim(), _password.Text);
            if (user is null)
            {
                _status.Text = "Username ose password eshte gabim.";
                return;
            }

            Hide();
            using var main = new MainForm(user);
            main.ShowDialog(this);
            Close();
        }
        catch (Exception ex)
        {
            _status.Text = "Nuk u lidh me databazen. Krijoje databazen me SQL scripts. " + ex.Message;
        }
    }
}
