using System.Data;
using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.UI;

namespace ElectricalInstallationManagement.App.Forms;

public sealed class RecordEditorForm : Form
{
    private readonly SqlDatabase _database;
    private readonly ModuleDefinition _module;
    private readonly Dictionary<string, Control> _inputs = [];
    public Dictionary<string, object?> Values { get; } = [];

    public RecordEditorForm(SqlDatabase database, ModuleDefinition module, DataRow? row)
    {
        _database = database;
        _module = module;
        Text = row is null ? $"Shto - {module.Title}" : $"Edito - {module.Title}";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(680, 620);
        BackColor = AppTheme.Page;
        Font = AppTheme.NormalFont;

        var titlePanel = AppTheme.Card(0);
        titlePanel.Dock = DockStyle.Top;
        titlePanel.Height = 82;
        titlePanel.Padding = new Padding(22, 10, 22, 8);
        var title = new Label { Text = Text, Dock = DockStyle.Top, Height = 36, Font = AppTheme.HeaderFont, ForeColor = AppTheme.Text };
        var subtitle = new Label { Text = "Ploteso fushat dhe ruaji direkt ne SQL Server.", Dock = DockStyle.Fill, ForeColor = AppTheme.Muted };
        titlePanel.Controls.Add(subtitle);
        titlePanel.Controls.Add(title);

        var outer = AppTheme.Card(18);
        outer.Dock = DockStyle.Fill;
        outer.Margin = new Padding(18);

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 2, AutoScroll = true, BackColor = AppTheme.Surface };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var rowIndex = 0;
        foreach (var field in module.Fields)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            panel.RowCount = rowIndex + 1;
            panel.Controls.Add(new Label { Text = field.Label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = AppTheme.Text, Font = AppTheme.TitleFont }, 0, rowIndex);
            var input = CreateInput(field, row);
            _inputs[field.Name] = input;
            panel.Controls.Add(input, 1, rowIndex);
            rowIndex++;
        }
        outer.Controls.Add(panel);

        var save = AppTheme.PrimaryButton("Ruaj ne SQL");
        var cancel = AppTheme.SecondaryButton("Anulo");
        save.Width = 130;
        cancel.Width = 100;
        save.Click += (_, _) => Save();
        cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 68, Padding = new Padding(18, 14, 18, 14), FlowDirection = FlowDirection.RightToLeft, BackColor = AppTheme.Page };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        Controls.Add(outer);
        Controls.Add(buttons);
        Controls.Add(titlePanel);
    }

    private Control CreateInput(FieldDefinition field, DataRow? row)
    {
        if (field.LookupSql is not null)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = AppTheme.NormalFont, Height = 34 };
            var data = _database.QueryAsync(field.LookupSql).GetAwaiter().GetResult();
            combo.DataSource = data;
            combo.ValueMember = "Id";
            combo.DisplayMember = "Name";
            if (row is not null && row.Table.Columns.Contains(field.Name) && row[field.Name] != DBNull.Value)
            {
                combo.SelectedValue = row[field.Name];
            }
            return combo;
        }

        if (field.Type is SqlDbType.Date)
        {
            var picker = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, ShowCheckBox = !field.Required, Font = AppTheme.NormalFont };
            if (row is not null && row.Table.Columns.Contains(field.Name) && row[field.Name] != DBNull.Value)
            {
                picker.Value = Convert.ToDateTime(row[field.Name]);
                picker.Checked = true;
            }
            else
            {
                picker.Checked = field.Required;
            }
            return picker;
        }

        var text = AppTheme.TextBox(field.Label);
        text.Dock = DockStyle.Fill;
        if (row is not null && row.Table.Columns.Contains(field.Name) && row[field.Name] != DBNull.Value)
        {
            text.Text = Convert.ToString(row[field.Name]);
        }
        return text;
    }

    private void Save()
    {
        Values.Clear();
        foreach (var field in _module.Fields)
        {
            var value = ReadValue(field, _inputs[field.Name]);
            if (field.Required && (value is null || string.IsNullOrWhiteSpace(Convert.ToString(value))))
            {
                MessageBox.Show($"Fusha '{field.Label}' eshte e detyrueshme.", "Validim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Values[field.Name] = value;
        }

        DialogResult = DialogResult.OK;
    }

    private static object? ReadValue(FieldDefinition field, Control input)
    {
        if (input is ComboBox combo)
        {
            return combo.SelectedValue;
        }

        if (input is DateTimePicker picker)
        {
            return picker.Checked ? picker.Value.Date : null;
        }

        var raw = ((TextBox)input).Text.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return field.Type switch
        {
            SqlDbType.Int => int.Parse(raw),
            SqlDbType.Decimal => decimal.Parse(raw),
            SqlDbType.Bit => raw is "1" or "true" or "True" or "po" or "Po",
            SqlDbType.Time => TimeSpan.Parse(raw),
            _ => raw
        };
    }
}
