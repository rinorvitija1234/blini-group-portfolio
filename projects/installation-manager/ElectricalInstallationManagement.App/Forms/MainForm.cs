using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.Models;
using ElectricalInstallationManagement.App.UI;

namespace ElectricalInstallationManagement.App.Forms;

public sealed class MainForm : Form
{
    private readonly CurrentUser _user;
    private readonly SqlDatabase _database = new(AppSettings.ConnectionString);
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = AppTheme.Page, Padding = new Padding(26) };
    private readonly FlowLayoutPanel _nav = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };

    public MainForm(CurrentUser user)
    {
        _user = user;
        Text = $"{AppSettings.ApplicationName} - {_user.FullName}";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 720);
        Font = AppTheme.NormalFont;

        var sidebar = BuildSidebar();
        Controls.Add(_content);
        Controls.Add(sidebar);

        ShowDashboard();
    }

    private Control BuildSidebar()
    {
        var panel = new Panel { Width = 270, Dock = DockStyle.Left, BackColor = AppTheme.Sidebar, Padding = new Padding(16) };
        var header = new Label
        {
            Text = "EIMS\nElectrical Management",
            Dock = DockStyle.Top,
            Height = 76,
            Font = new Font("Segoe UI Semibold", 15F),
            ForeColor = Color.White
        };
        var userLabel = new Label
        {
            Text = $"{_user.FullName}\n{_user.RoleName}",
            Dock = DockStyle.Bottom,
            Height = 66,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = Color.FromArgb(31, 50, 70),
            ForeColor = Color.FromArgb(210, 220, 230)
        };

        panel.Controls.Add(_nav);
        panel.Controls.Add(userLabel);
        panel.Controls.Add(header);

        AddNavButton("Dashboard", ShowDashboard);
        foreach (var module in Modules.All.Where(CanOpen))
        {
            AddNavButton(module.Title, () => ShowModule(module));
        }
        AddNavButton("Audit Log", ShowAuditLog);
        AddNavButton("Dil", Close);
        return panel;
    }

    private bool CanOpen(ModuleDefinition module) =>
        module.AllowedRoles.Contains(_user.RoleName, StringComparer.OrdinalIgnoreCase) || _user.IsAdmin;

    private void AddNavButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            Width = 238,
            Height = 44,
            TextAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Sidebar,
            ForeColor = Color.White,
            Font = AppTheme.TitleFont,
            Cursor = Cursors.Hand,
            Padding = new Padding(12, 0, 0, 0),
            Margin = new Padding(0, 3, 0, 3)
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) =>
        {
            foreach (Control item in _nav.Controls)
            {
                item.BackColor = AppTheme.Sidebar;
            }

            button.BackColor = AppTheme.SidebarActive;
            action();
        };
        _nav.Controls.Add(button);
    }

    private void SetPage(Control control)
    {
        _content.Controls.Clear();
        _content.Controls.Add(control);
    }

    private void ShowDashboard()
    {
        SetPage(new DashboardPage(_database));
    }

    private void ShowModule(ModuleDefinition module)
    {
        SetPage(new ModulePage(_database, module, _user));
    }

    private void ShowAuditLog()
    {
        if (!_user.IsAdmin)
        {
            MessageBox.Show("Vetem admini mund te shikoje audit log.", "Qasje e kufizuar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetPage(new AuditLogPage(_database));
    }
}
