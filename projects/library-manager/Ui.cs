namespace SchoolLibraryManager;

public static class Ui
{
    public static readonly Color Primary = Color.FromArgb(37, 99, 235);
    public static readonly Color Ink = Color.FromArgb(31, 41, 55);
    public static readonly Color Surface = Color.FromArgb(248, 250, 252);

    public static Button Button(string text, EventHandler onClick, Color? color = null)
    {
        var button = new Button
        {
            Text = text,
            Height = 36,
            Width = 105,
            FlatStyle = FlatStyle.Flat,
            BackColor = color ?? Primary,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Margin = new Padding(4)
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += onClick;
        return button;
    }

    public static TextBox TextBox(string placeholder = "")
    {
        return new TextBox
        {
            PlaceholderText = placeholder,
            Width = 210,
            Margin = new Padding(4)
        };
    }

    public static ComboBox ComboBox(params string[] values)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 210,
            Margin = new Padding(4)
        };
        combo.Items.AddRange(values);
        if (combo.Items.Count > 0)
        {
            combo.SelectedIndex = 0;
        }
        return combo;
    }

    public static Label Label(string text, int width = 110)
    {
        return new Label
        {
            Text = text,
            Width = width,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(4)
        };
    }

    public static DataGridView Grid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    public static void ShowError(string message) =>
        MessageBox.Show(message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static void ShowSuccess(string message) =>
        MessageBox.Show(message, "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
