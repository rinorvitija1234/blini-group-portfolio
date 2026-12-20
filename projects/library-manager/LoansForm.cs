using System.Data;

namespace SchoolLibraryManager;

public sealed class LoansForm : Form
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly ComboBox _books = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, Margin = new Padding(4) };
    private readonly ComboBox _members = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, Margin = new Padding(4) };
    private readonly DateTimePicker _loanDate = new() { Format = DateTimePickerFormat.Short, Width = 260, Margin = new Padding(4) };
    private readonly DateTimePicker _expectedDate = new() { Format = DateTimePickerFormat.Short, Width = 260, Margin = new Padding(4) };
    private readonly TextBox _search = Ui.TextBox("Search book or member");

    public LoansForm()
    {
        Text = "Loans";
        Size = new Size(1050, 620);
        BackColor = Ui.Surface;
        _expectedDate.Value = DateTime.Today.AddDays(14);

        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 170, ColumnCount = 2, RowCount = 4 };
        AddRow(form, 0, "Book", _books);
        AddRow(form, 1, "Member", _members);
        AddRow(form, 2, "Loan Date", _loanDate);
        AddRow(form, 3, "Expected Return", _expectedDate);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };
        buttons.Controls.Add(Ui.Button("Add Loan", AddLoan));
        buttons.Controls.Add(Ui.Button("Clear", (_, _) => Clear(), Color.FromArgb(75, 85, 99)));
        buttons.Controls.Add(_search);
        buttons.Controls.Add(Ui.Button("Search", (_, _) => LoadGrid()));

        var left = new Panel { Dock = DockStyle.Left, Width = 430, Padding = new Padding(12) };
        left.Controls.Add(buttons);
        left.Controls.Add(form);
        Controls.Add(_grid);
        Controls.Add(left);

        LoadCombos();
        LoadGrid();
    }

    private static void AddRow(TableLayoutPanel panel, int row, string label, Control input)
    {
        panel.Controls.Add(Ui.Label(label, 130), 0, row);
        panel.Controls.Add(input, 1, row);
    }

    private void LoadCombos()
    {
        _books.DataSource = Database.GetDataTable("""
            SELECT BookID, Title + ' - ' + Author + ' (' + CAST(AvailableQty AS NVARCHAR(10)) + ' available)' AS DisplayText
            FROM Books
            ORDER BY Title;
            """);
        _books.DisplayMember = "DisplayText";
        _books.ValueMember = "BookID";

        _members.DataSource = Database.GetDataTable("""
            SELECT MemberID, FirstName + ' ' + LastName + ' - ' + MemberType AS DisplayText
            FROM Members
            ORDER BY LastName, FirstName;
            """);
        _members.DisplayMember = "DisplayText";
        _members.ValueMember = "MemberID";
    }

    private void LoadGrid()
    {
        var term = $"%{_search.Text.Trim()}%";
        _grid.DataSource = Database.GetDataTable("""
            SELECT l.LoanID, b.Title, m.FirstName + ' ' + m.LastName AS Member,
                   l.LoanDate, l.ExpectedReturnDate, l.ActualReturnDate,
                   CASE WHEN l.ActualReturnDate IS NULL AND l.ExpectedReturnDate < CAST(GETDATE() AS DATE)
                        THEN 'Overdue' ELSE l.LoanStatus END AS LoanStatus
            FROM Loans l
            INNER JOIN Books b ON b.BookID = l.BookID
            INNER JOIN Members m ON m.MemberID = l.MemberID
            WHERE @term = '%%' OR b.Title LIKE @term OR b.Author LIKE @term OR m.FirstName LIKE @term OR m.LastName LIKE @term
            ORDER BY l.LoanID DESC;
            """, Database.Param("@term", term));
    }

    private void AddLoan(object? sender, EventArgs e)
    {
        if (_books.SelectedValue is not int bookId || _members.SelectedValue is not int memberId)
        {
            Ui.ShowError("Duhet te zgjedhesh librin dhe anetarin.");
            return;
        }
        if (_expectedDate.Value.Date < _loanDate.Value.Date)
        {
            Ui.ShowError("Data e kthimit nuk mund te jete para dates se huazimit.");
            return;
        }

        var available = Convert.ToInt32(Database.ExecuteScalar(
            "SELECT AvailableQty FROM Books WHERE BookID=@id",
            Database.Param("@id", bookId)));
        if (available <= 0)
        {
            Ui.ShowError("Huazimi nuk lejohet sepse libri nuk ka kopje ne dispozicion.");
            return;
        }

        Database.ExecuteNonQuery("""
            BEGIN TRANSACTION;
            INSERT INTO Loans (BookID, MemberID, LoanDate, ExpectedReturnDate, ActualReturnDate, LoanStatus)
            VALUES (@book, @member, @loanDate, @expectedDate, NULL, 'Active');
            UPDATE Books SET AvailableQty = AvailableQty - 1 WHERE BookID=@book;
            COMMIT TRANSACTION;
            """,
            Database.Param("@book", bookId),
            Database.Param("@member", memberId),
            Database.Param("@loanDate", _loanDate.Value.Date),
            Database.Param("@expectedDate", _expectedDate.Value.Date));

        Ui.ShowSuccess("Huazimi u regjistrua me sukses.");
        Clear();
        LoadCombos();
        LoadGrid();
    }

    private void Clear()
    {
        if (_books.Items.Count > 0) _books.SelectedIndex = 0;
        if (_members.Items.Count > 0) _members.SelectedIndex = 0;
        _loanDate.Value = DateTime.Today;
        _expectedDate.Value = DateTime.Today.AddDays(14);
    }
}
