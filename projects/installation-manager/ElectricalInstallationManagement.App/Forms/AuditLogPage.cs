using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.UI;

namespace ElectricalInstallationManagement.App.Forms;

public sealed class AuditLogPage : UserControl
{
    private readonly SqlDatabase _database;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

    public AuditLogPage(SqlDatabase database)
    {
        _database = database;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Page;
        Controls.Add(_grid);
        Controls.Add(new Label { Text = "Audit Log", Dock = DockStyle.Top, Height = 46, Font = AppTheme.HeaderFont, ForeColor = AppTheme.Text });
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        _grid.DataSource = await _database.QueryAsync("""
            SELECT TOP 300 l.CreatedAt AS Data, u.Username AS Perdoruesi, l.ActionType AS Veprimi, l.EntityName AS Tabela, l.EntityId AS Rekordi, l.Description AS Pershkrimi
            FROM AuditLogs l
            LEFT JOIN Users u ON u.UserId = l.UserId
            ORDER BY l.CreatedAt DESC
            """);
    }
}
