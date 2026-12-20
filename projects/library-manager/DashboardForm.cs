namespace SchoolLibraryManager;

public sealed class DashboardForm : Form
{
    private readonly Panel _workspace = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly Dictionary<string, Form> _pages = new();
    private readonly Color _nav = Color.FromArgb(19, 61, 106);
    private readonly Color _nav2 = Color.FromArgb(24, 69, 116);
    private readonly Color _active = Color.FromArgb(61, 130, 240);
    private readonly Color _line = Color.FromArgb(210, 220, 235);
    private readonly Font _titleFont = new("Segoe UI", 20F, FontStyle.Bold);
    private readonly Font _sectionFont = new("Segoe UI", 13F, FontStyle.Bold);

    public DashboardForm(string fullName)
    {
        Text = "School Library Manager";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1040, 650);
        MinimumSize = new Size(1040, 650);
        BackColor = Color.FromArgb(241, 245, 249);

        var shell = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            BackColor = Color.FromArgb(241, 245, 249)
        };

        var frame = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        shell.Controls.Add(frame);

        var top = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = _nav };
        top.Controls.Add(new Label
        {
            Text = "School Library Manager",
            Dock = DockStyle.Left,
            Width = 430,
            Padding = new Padding(26, 0, 0, 2),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            ForeColor = Color.White
        });
        top.Controls.Add(new Label
        {
            Text = "Admin Dashboard",
            Dock = DockStyle.Right,
            Width = 210,
            Padding = new Padding(0, 0, 20, 1),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 10F),
            ForeColor = Color.White
        });

        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 193,
            Padding = new Padding(20, 23, 20, 0),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = _nav2
        };
        sidebar.Controls.Add(NavItem("\u25CF Dashboard", true, (_, _) => RenderDashboard()));
        sidebar.Controls.Add(NavItem("\u25CF Books", false, (_, _) => ShowInside("books", () => new BooksForm())));
        sidebar.Controls.Add(NavItem("\u25CF Members", false, (_, _) => ShowInside("members", () => new MembersForm())));
        sidebar.Controls.Add(NavItem("\u25CF Loans", false, (_, _) => ShowInside("loans", () => new LoansForm())));
        sidebar.Controls.Add(NavItem("\u25CF Returns", false, (_, _) => ShowInside("returns", () => new ReturnsForm())));
        sidebar.Controls.Add(NavItem("\u25CF Reports", false, (_, _) => ShowInside("reports", () => new ReportsForm())));
        sidebar.Controls.Add(NavItem("\u25CF Users", false, (_, _) => Ui.ShowSuccess("Users ruhen ne tabelen Users. Login default: admin / admin123.")));
        sidebar.Controls.Add(NavItem("\u25CF Logout", false, (_, _) => Close()));

        frame.Controls.Add(_workspace);
        frame.Controls.Add(sidebar);
        frame.Controls.Add(top);
        Controls.Add(shell);
        RenderDashboard();
    }

    private void ShowInside(string key, Func<Form> createForm)
    {
        Cursor = Cursors.WaitCursor;
        _workspace.SuspendLayout();
        _workspace.Controls.Clear();

        if (!_pages.TryGetValue(key, out var form))
        {
            form = createForm();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            form.BackColor = Color.White;
            _pages[key] = form;
        }

        _workspace.Controls.Add(form);
        form.Show();
        form.BringToFront();
        _workspace.ResumeLayout();
        Cursor = Cursors.Default;
    }

    private Control NavItem(string text, bool selected, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            Width = 154,
            Height = 37,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(5, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            BackColor = selected ? _active : _nav2,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, selected ? FontStyle.Bold : FontStyle.Regular)
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += click;
        return button;
    }

    private void RenderDashboard()
    {
        _workspace.Controls.Clear();

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(26, 26, 26, 0),
            BackColor = Color.White,
            AutoScroll = false
        };
        _workspace.Controls.Add(body);

        var cards = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 105,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White
        };
        cards.Controls.Add(StatCard("Total Books", "1,240"));
        cards.Controls.Add(StatCard("Available", "980"));
        cards.Controls.Add(StatCard("Borrowed", "210"));
        cards.Controls.Add(StatCard("Overdue", "17"));
        body.Controls.Add(cards);

        var loans = SectionPanel(242);
        loans.Dock = DockStyle.Top;
        loans.Controls.Add(new Label
        {
            Text = "Active Loans",
            Location = new Point(16, 15),
            AutoSize = true,
            Font = _sectionFont,
            ForeColor = _nav
        });
        loans.Controls.Add(LoansTable());
        body.Controls.Add(loans);
        loans.BringToFront();

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 112,
            ColumnCount = 2,
            BackColor = Color.White
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        bottom.Controls.Add(ReportsBox(), 0, 0);
        bottom.Controls.Add(ActionsBox(), 1, 0);
        body.Controls.Add(bottom);
        bottom.BringToFront();
    }

    private Panel StatCard(string caption, string value)
    {
        var card = SectionPanel(88);
        card.Width = 180;
        card.Margin = new Padding(0, 0, 20, 0);
        card.Controls.Add(new Label
        {
            Text = caption,
            Location = new Point(18, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(66, 79, 102)
        });
        card.Controls.Add(new Label
        {
            Text = value,
            Location = new Point(18, 44),
            AutoSize = true,
            Font = _titleFont,
            ForeColor = _nav
        });
        return card;
    }

    private Panel SectionPanel(int height)
    {
        var panel = new Panel
        {
            Height = height,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(_line, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    private Control LoansTable()
    {
        var table = new TableLayoutPanel
        {
            Location = new Point(16, 49),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(706, 164),
            ColumnCount = 6,
            RowCount = 5,
            BackColor = Color.White
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7F));

        string[] headers = ["ID", "Member", "Book", "Loan Date", "Return Date", "Status"];
        for (var i = 0; i < headers.Length; i++)
        {
            table.Controls.Add(Cell(headers[i], true), i, 0);
        }

        string[,] rows =
        {
            { "1", "Arta Krasniqi", "Clean Code", "12.05.2026", "19.05.2026", "Active" },
            { "2", "Elion Berisha", "C# Basics", "13.05.2026", "20.05.2026", "Active" },
            { "3", "Lira Gashi", "Database Design", "07.05.2026", "14.05.2026", "Overdue" },
            { "4", "Dion Hoxha", "Intro to Algorithms", "15.05.2026", "22.05.2026", "Active" }
        };

        for (var r = 0; r < rows.GetLength(0); r++)
        {
            for (var c = 0; c < rows.GetLength(1); c++)
            {
                table.Controls.Add(Cell(rows[r, c], false, rows[r, c] == "Overdue"), c, r + 1);
            }
        }

        return table;
    }

    private static Label Cell(string text, bool header, bool danger = false)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(4, 0, 0, 0),
            BackColor = header ? Color.FromArgb(237, 243, 251) : Color.White,
            ForeColor = danger ? Color.Red : Color.FromArgb(45, 58, 78),
            Font = new Font("Segoe UI", header ? 8F : 7.5F, header ? FontStyle.Bold : FontStyle.Regular)
        };
    }

    private Panel ReportsBox()
    {
        var box = SectionPanel(84);
        box.Dock = DockStyle.Fill;
        box.Margin = new Padding(0, 0, 14, 0);
        box.Controls.Add(new Label
        {
            Text = "Reports",
            Location = new Point(16, 13),
            AutoSize = true,
            Font = _sectionFont,
            ForeColor = _nav
        });
        box.Controls.Add(new Label
        {
            Text = "1. Books by category\r\n2. Most borrowed books\r\n3. Overdue loans\r\n4. Members activity",
            Location = new Point(24, 43),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = Color.FromArgb(45, 58, 78)
        });
        return box;
    }

    private Panel ActionsBox()
    {
        var box = SectionPanel(84);
        box.Dock = DockStyle.Fill;
        box.Margin = new Padding(14, 0, 0, 0);
        box.Controls.Add(new Label
        {
            Text = "Quick Actions",
            Location = new Point(16, 13),
            AutoSize = true,
            Font = _sectionFont,
            ForeColor = _nav
        });

        var flow = new FlowLayoutPanel
        {
            Location = new Point(16, 48),
            Size = new Size(360, 32),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        flow.Controls.Add(ActionButton("Add New Book", (_, _) => ShowInside("books", () => new BooksForm())));
        flow.Controls.Add(ActionButton("Register Loan", (_, _) => ShowInside("loans", () => new LoansForm())));
        flow.Controls.Add(ActionButton("Return Book", (_, _) => ShowInside("returns", () => new ReturnsForm())));
        box.Controls.Add(flow);
        return box;
    }

    private Button ActionButton(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            Width = 104,
            Height = 32,
            Margin = new Padding(0, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(219, 235, 255),
            ForeColor = Color.FromArgb(33, 67, 170),
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold)
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(114, 169, 255);
        button.Click += click;
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var page in _pages.Values)
            {
                page.Dispose();
            }
            _pages.Clear();
        }
        base.Dispose(disposing);
    }
}
