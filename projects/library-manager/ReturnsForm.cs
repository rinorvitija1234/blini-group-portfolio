namespace SchoolLibraryManager;

public sealed class ReturnsForm : Form
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly DateTimePicker _actualReturnDate = new() { Format = DateTimePickerFormat.Short, Width = 210, Margin = new Padding(4) };
    private int _selectedLoanId;
    private int _selectedBookId;

    public ReturnsForm()
    {
        Text = "Returns";
        Size = new Size(980, 600);
        BackColor = Ui.Surface;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(12) };
        top.Controls.Add(Ui.Label("Actual Return", 95));
        top.Controls.Add(_actualReturnDate);
        top.Controls.Add(Ui.Button("Return Book", ReturnBook));
        top.Controls.Add(Ui.Button("Refresh", (_, _) => LoadGrid(), Color.FromArgb(75, 85, 99)));

        Controls.Add(_grid);
        Controls.Add(top);
        _grid.SelectionChanged += (_, _) => PickRow();
        LoadGrid();
    }

    private void LoadGrid()
    {
        _grid.DataSource = Database.GetDataTable("""
            SELECT l.LoanID, l.BookID, b.Title, m.FirstName + ' ' + m.LastName AS Member,
                   l.LoanDate, l.ExpectedReturnDate,
                   CASE WHEN l.ExpectedReturnDate < CAST(GETDATE() AS DATE) THEN 'Overdue' ELSE 'Active' END AS Status
            FROM Loans l
            INNER JOIN Books b ON b.BookID = l.BookID
            INNER JOIN Members m ON m.MemberID = l.MemberID
            WHERE l.ActualReturnDate IS NULL
            ORDER BY l.ExpectedReturnDate;
            """);
        if (_grid.Columns.Contains("BookID"))
        {
            _grid.Columns["BookID"].Visible = false;
        }
    }

    private void PickRow()
    {
        if (_grid.CurrentRow?.DataBoundItem is not System.Data.DataRowView row) return;
        _selectedLoanId = Convert.ToInt32(row["LoanID"]);
        _selectedBookId = Convert.ToInt32(row["BookID"]);
    }

    private void ReturnBook(object? sender, EventArgs e)
    {
        if (_selectedLoanId == 0)
        {
            Ui.ShowError("Zgjedh nje huazim aktiv.");
            return;
        }

        var table = Database.GetDataTable(
            "SELECT LoanDate, ActualReturnDate FROM Loans WHERE LoanID=@id",
            Database.Param("@id", _selectedLoanId));
        if (table.Rows.Count == 0 || table.Rows[0]["ActualReturnDate"] != DBNull.Value)
        {
            Ui.ShowError("Nuk lejohet kthimi i nje libri qe tashme eshte kthyer.");
            return;
        }
        if (_actualReturnDate.Value.Date < Convert.ToDateTime(table.Rows[0]["LoanDate"]).Date)
        {
            Ui.ShowError("Data e kthimit nuk mund te jete para dates se huazimit.");
            return;
        }

        Database.ExecuteNonQuery("""
            BEGIN TRANSACTION;
            UPDATE Loans SET ActualReturnDate=@returnDate, LoanStatus='Returned' WHERE LoanID=@loan;
            UPDATE Books SET AvailableQty = AvailableQty + 1 WHERE BookID=@book;
            COMMIT TRANSACTION;
            """,
            Database.Param("@returnDate", _actualReturnDate.Value.Date),
            Database.Param("@loan", _selectedLoanId),
            Database.Param("@book", _selectedBookId));

        Ui.ShowSuccess("Kthimi u regjistrua me sukses.");
        _selectedLoanId = 0;
        _selectedBookId = 0;
        LoadGrid();
    }
}
