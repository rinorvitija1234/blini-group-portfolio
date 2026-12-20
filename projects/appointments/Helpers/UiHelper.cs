using System.Drawing;
using System.Windows.Forms;

namespace HospitalManagementSystem.Helpers
{
    public static class UiHelper
    {
        public static readonly Font DefaultFont = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Color AccentColor = Color.FromArgb(34, 121, 92);
        public static readonly Color AccentDarkColor = Color.FromArgb(23, 84, 66);
        public static readonly Color DangerColor = Color.FromArgb(176, 58, 46);
        public static readonly Color PageBackColor = Color.FromArgb(246, 248, 247);
        public static readonly Color PanelBackColor = Color.White;
        public static readonly Color BorderColor = Color.FromArgb(218, 224, 221);
        public static readonly Color TextColor = Color.FromArgb(36, 45, 42);
        public static readonly Color MutedTextColor = Color.FromArgb(95, 105, 101);

        public static Button CreateButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.Height = 36;
            button.MinimumSize = new Size(92, 36);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = AccentColor;
            button.ForeColor = Color.White;
            button.Font = new Font(DefaultFont.FontFamily, 9F, FontStyle.Bold, GraphicsUnit.Point);
            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(4, 5, 4, 5);
            return button;
        }

        public static Button CreateSecondaryButton(string text)
        {
            Button button = CreateButton(text);
            button.BackColor = Color.FromArgb(230, 236, 233);
            button.ForeColor = TextColor;
            button.FlatAppearance.BorderColor = BorderColor;
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        public static Button CreateDangerButton(string text)
        {
            Button button = CreateButton(text);
            button.BackColor = DangerColor;
            return button;
        }

        public static Label CreateHeader(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Font = new Font(DefaultFont.FontFamily, 14F, FontStyle.Bold);
            label.ForeColor = TextColor;
            label.Margin = new Padding(4, 8, 4, 8);
            return label;
        }

        public static Label CreateLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.ForeColor = TextColor;
            label.Margin = new Padding(4, 6, 4, 2);
            return label;
        }

        public static TextBox CreateTextBox()
        {
            TextBox textBox = new TextBox();
            textBox.Margin = new Padding(4);
            textBox.Width = 180;
            textBox.BorderStyle = BorderStyle.FixedSingle;
            return textBox;
        }

        public static void ApplyFormTheme(Form form)
        {
            form.BackColor = PageBackColor;
            form.Font = DefaultFont;
        }

        public static void ConfigureGrid(DataGridView grid)
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = PanelBackColor;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersDefaultCellStyle.BackColor = AccentDarkColor;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font(DefaultFont.FontFamily, 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AccentDarkColor;
            grid.ColumnHeadersHeight = 34;
            grid.DefaultCellStyle.BackColor = PanelBackColor;
            grid.DefaultCellStyle.ForeColor = TextColor;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(207, 232, 223);
            grid.DefaultCellStyle.SelectionForeColor = TextColor;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = BorderColor;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.RowTemplate.Height = 30;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        public static void HideColumns(DataGridView grid, params string[] columnNames)
        {
            for (int i = 0; i < columnNames.Length; i++)
            {
                if (grid.Columns.Contains(columnNames[i]))
                {
                    grid.Columns[columnNames[i]].Visible = false;
                }
            }
        }
    }
}
