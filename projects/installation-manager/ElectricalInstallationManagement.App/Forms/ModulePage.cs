using System.Data;
using Microsoft.Data.SqlClient;
using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.Models;
using ElectricalInstallationManagement.App.UI;

namespace ElectricalInstallationManagement.App.Forms;

public sealed class ModulePage : UserControl
{
    private readonly SqlDatabase _database;
    private readonly ModuleDefinition _module;
    private readonly CurrentUser _user;
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        MultiSelect = false,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false
    };
    private readonly TextBox _search = AppTheme.TextBox("Kerko...");
    private readonly Label _countLabel = new() { AutoSize = false, Height = 24, ForeColor = AppTheme.Muted, TextAlign = ContentAlignment.MiddleRight };
    private DataTable _source = new();

    public ModulePage(SqlDatabase database, ModuleDefinition module, CurrentUser user)
    {
        _database = database;
        _module = module;
        _user = user;
        Dock = DockStyle.Fill;
        BackColor = AppTheme.Page;

        var titlePanel = AppTheme.Card(0);
        titlePanel.Dock = DockStyle.Top;
        titlePanel.Height = 78;
        titlePanel.Padding = new Padding(18, 10, 18, 10);

        var title = new Label { Text = module.Title, Dock = DockStyle.Left, Width = 360, Font = AppTheme.HeaderFont, ForeColor = AppTheme.Text, TextAlign = ContentAlignment.MiddleLeft };
        var subtitle = new Label { Text = "Te dhenat ruhen direkt ne SQL Server dhe cdo ndryshim regjistrohet ne audit log.", Dock = DockStyle.Fill, ForeColor = AppTheme.Muted, TextAlign = ContentAlignment.MiddleLeft };
        titlePanel.Controls.Add(subtitle);
        titlePanel.Controls.Add(title);

        var toolbar = AppTheme.Card(12);
        toolbar.Dock = DockStyle.Top;
        toolbar.Height = 68;
        var toolbarFlow = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 650, WrapContents = false, FlowDirection = FlowDirection.LeftToRight };
        var add = AppTheme.PrimaryButton("Shto");
        var edit = AppTheme.SecondaryButton("Edito");
        var delete = AppTheme.DangerButton("Fshij");
        var refresh = AppTheme.SecondaryButton("Rifresko");
        foreach (var button in new[] { add, edit, delete, refresh })
        {
            button.Width = 96;
            button.Margin = new Padding(8, 3, 0, 3);
        }

        add.Click += async (_, _) => await AddAsync();
        edit.Click += async (_, _) => await EditAsync();
        delete.Click += async (_, _) => await DeleteAsync();
        refresh.Click += async (_, _) => await LoadAsync();
        _search.Width = 260;
        _search.Margin = new Padding(0, 5, 8, 0);
        _search.TextChanged += (_, _) => ApplySearch();

        toolbarFlow.Controls.AddRange([_search, add, edit, delete, refresh]);
        _countLabel.Dock = DockStyle.Right;
        _countLabel.Width = 210;
        toolbar.Controls.Add(_countLabel);
        toolbar.Controls.Add(toolbarFlow);

        var gridCard = AppTheme.Card(0);
        gridCard.Dock = DockStyle.Fill;
        gridCard.Padding = new Padding(1);
        gridCard.Controls.Add(_grid);

        StyleGrid();
        Controls.Add(gridCard);
        Controls.Add(toolbar);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 14, BackColor = AppTheme.Page });
        Controls.Add(titlePanel);
        _ = LoadAsync();
    }

    private void StyleGrid()
    {
        _grid.BackgroundColor = AppTheme.Surface;
        _grid.BorderStyle = BorderStyle.None;
        _grid.GridColor = AppTheme.Border;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _grid.ColumnHeadersHeight = 42;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.Text;
        _grid.ColumnHeadersDefaultCellStyle.Font = AppTheme.TitleFont;
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        _grid.DefaultCellStyle.BackColor = AppTheme.Surface;
        _grid.DefaultCellStyle.ForeColor = AppTheme.Text;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        _grid.DefaultCellStyle.SelectionForeColor = AppTheme.Text;
        _grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        _grid.RowTemplate.Height = 40;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
        _grid.CellFormatting += FormatStatusCells;
    }

    private async Task LoadAsync()
    {
        _source = await _database.QueryAsync(_module.ListSql);
        _grid.DataSource = _source;
        _countLabel.Text = $"{_source.Rows.Count} rekorde";
        if (_grid.Columns.Contains(_module.IdColumn))
        {
            _grid.Columns[_module.IdColumn]!.Visible = false;
        }

        foreach (DataGridViewColumn column in _grid.Columns)
        {
            column.MinimumWidth = 90;
            if (column.ValueType == typeof(decimal))
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                column.DefaultCellStyle.Format = "N2";
            }
            else if (column.ValueType == typeof(int))
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            else if (column.ValueType == typeof(DateTime))
            {
                column.DefaultCellStyle.Format = "dd.MM.yyyy";
            }
        }
    }

    private void ApplySearch()
    {
        if (_source.Rows.Count == 0)
        {
            return;
        }

        var text = _search.Text.Replace("'", "''").Trim();
        _source.DefaultView.RowFilter = string.IsNullOrWhiteSpace(text)
            ? ""
            : string.Join(" OR ", _source.Columns.Cast<DataColumn>()
                .Where(c => c.DataType == typeof(string))
                .Select(c => $"CONVERT([{c.ColumnName}], System.String) LIKE '%{text}%'"));
        _countLabel.Text = $"{_source.DefaultView.Count} nga {_source.Rows.Count} rekorde";
    }

    private void FormatStatusCells(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.Value is null)
        {
            return;
        }

        var columnName = _grid.Columns[e.ColumnIndex].HeaderText;
        if (!columnName.Contains("Status", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var value = Convert.ToString(e.Value) ?? "";
        var style = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Style;
        if (value.Contains("Pa paguar", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Anuluar", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Refuzuar", StringComparison.OrdinalIgnoreCase))
        {
            style.ForeColor = AppTheme.Danger;
            style.Font = AppTheme.TitleFont;
        }
        else if (value.Contains("Paguar", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Perfunduar", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Pranuar", StringComparison.OrdinalIgnoreCase))
        {
            style.ForeColor = AppTheme.Success;
            style.Font = AppTheme.TitleFont;
        }
        else if (value.Contains("pritje", StringComparison.OrdinalIgnoreCase)
            || value.Contains("punuar", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Pjeserisht", StringComparison.OrdinalIgnoreCase))
        {
            style.ForeColor = AppTheme.Warning;
            style.Font = AppTheme.TitleFont;
        }
    }

    private async Task AddAsync()
    {
        using var editor = new RecordEditorForm(_database, _module, null);
        if (editor.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var fields = _module.Fields.Select(f => f.Name).ToArray();
        var sql = $"INSERT INTO {_module.TableName} ({string.Join(", ", fields)}) VALUES ({string.Join(", ", fields.Select(f => "@" + f))});";
        await _database.ExecuteAsync(sql, BuildParameters(editor.Values).ToArray());
        await WriteAuditAsync("INSERT", null, $"U shtua rekord ne {_module.Title}");
        await LoadAsync();
    }

    private async Task EditAsync()
    {
        var id = SelectedId();
        if (id is null)
        {
            return;
        }

        var current = await _database.QueryAsync($"SELECT * FROM {_module.TableName} WHERE {_module.IdColumn} = @id", SqlDatabase.Param("@id", id.Value));
        if (current.Rows.Count == 0)
        {
            return;
        }

        using var editor = new RecordEditorForm(_database, _module, current.Rows[0]);
        if (editor.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var sets = _module.Fields.Select(f => $"{f.Name} = @{f.Name}");
        var parameters = BuildParameters(editor.Values).Append(SqlDatabase.Param("@id", id.Value)).ToArray();
        await _database.ExecuteAsync($"UPDATE {_module.TableName} SET {string.Join(", ", sets)} WHERE {_module.IdColumn} = @id", parameters);
        await WriteAuditAsync("UPDATE", id.Value, $"U ndryshua rekord ne {_module.Title}");
        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        var id = SelectedId();
        if (id is null)
        {
            return;
        }

        var confirm = MessageBox.Show("A je i sigurt qe do ta fshish kete rekord?", "Konfirmo fshirjen", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        await _database.ExecuteAsync($"DELETE FROM {_module.TableName} WHERE {_module.IdColumn} = @id", SqlDatabase.Param("@id", id.Value));
        await WriteAuditAsync("DELETE", id.Value, $"U fshi rekord ne {_module.Title}");
        await LoadAsync();
    }

    private int? SelectedId()
    {
        if (_grid.CurrentRow?.Cells[_module.IdColumn]?.Value is null)
        {
            MessageBox.Show("Zgjedh nje rekord ne tabele.", "Nuk ka rekord te zgjedhur", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        return Convert.ToInt32(_grid.CurrentRow.Cells[_module.IdColumn].Value);
    }

    private IEnumerable<SqlParameter> BuildParameters(Dictionary<string, object?> values)
    {
        foreach (var field in _module.Fields)
        {
            yield return SqlDatabase.Param("@" + field.Name, values[field.Name]);
        }
    }

    private Task WriteAuditAsync(string action, int? entityId, string description)
    {
        return _database.ExecuteAsync("""
            INSERT INTO AuditLogs (UserId, ActionType, EntityName, EntityId, Description)
            VALUES (@userId, @action, @entityName, @entityId, @description)
            """,
            SqlDatabase.Param("@userId", _user.Id),
            SqlDatabase.Param("@action", action),
            SqlDatabase.Param("@entityName", _module.TableName),
            SqlDatabase.Param("@entityId", entityId),
            SqlDatabase.Param("@description", description));
    }
}
