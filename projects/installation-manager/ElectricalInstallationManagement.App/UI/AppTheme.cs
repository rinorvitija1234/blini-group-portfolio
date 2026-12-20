namespace ElectricalInstallationManagement.App.UI;

public static class AppTheme
{
    public static readonly Color Sidebar = Color.FromArgb(24, 38, 54);
    public static readonly Color SidebarActive = Color.FromArgb(35, 74, 107);
    public static readonly Color Page = Color.FromArgb(246, 248, 251);
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceAlt = Color.FromArgb(248, 250, 252);
    public static readonly Color Border = Color.FromArgb(226, 232, 240);
    public static readonly Color Accent = Color.FromArgb(0, 122, 204);
    public static readonly Color Success = Color.FromArgb(22, 163, 74);
    public static readonly Color Warning = Color.FromArgb(217, 119, 6);
    public static readonly Color Danger = Color.FromArgb(220, 38, 38);
    public static readonly Color Text = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(101, 116, 139);
    public static readonly Font HeaderFont = new("Segoe UI Semibold", 18F);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 11F);
    public static readonly Font NormalFont = new("Segoe UI", 10F);

    public static Button PrimaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            BackColor = Accent,
            ForeColor = Color.White,
            Font = TitleFont,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    public static Button SecondaryButton(string text)
    {
        var button = PrimaryButton(text);
        button.BackColor = Color.FromArgb(71, 85, 105);
        return button;
    }

    public static Button DangerButton(string text)
    {
        var button = PrimaryButton(text);
        button.BackColor = Danger;
        return button;
    }

    public static TextBox TextBox(string placeholder = "")
    {
        return new TextBox
        {
            PlaceholderText = placeholder,
            Font = NormalFont,
            Height = 34,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    public static Panel Card(int padding = 18)
    {
        var panel = new Panel
        {
            BackColor = Surface,
            Padding = new Padding(padding)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }
}
