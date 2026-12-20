namespace SchoolLibraryManager;

public sealed class ReportsForm : Form
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly ComboBox _reportType = Ui.ComboBox("All Books", "Available Books", "Active Loans", "Overdue Loans", "Returned Loans", "Members");

    public ReportsForm()
    {
        Text = "Reports";
        Size = new Size(1050, 620);
        BackColor = Ui.Surface;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(12) };
        top.Controls.Add(Ui.Label("Report", 65));
        top.Controls.Add(_reportType);
        top.Controls.Add(Ui.Button("Show", (_, _) => LoadReport()));

        Controls.Add(_grid);
        Controls.Add(top);
        _reportType.SelectedIndexChanged += (_, _) => LoadReport();
        LoadReport();
    }

    private void LoadReport()
    {
        _grid.DataSource = _reportType.Text switch
        {
            "Available Books" => Database.GetDataTable("""
                SELECT Title, Author, ISBN, Category, Quantity, AvailableQty
                FROM Books
                WHERE AvailableQty > 0
                ORDER BY Title;
                """),
            "Active Loans" => Loans("WHERE l.ActualReturnDate IS NULL"),
            "Overdue Loans" => Loans("WHERE l.ActualReturnDate IS NULL AND l.ExpectedReturnDate < CAST(GETDATE() AS DATE)"),
            "Returned Loans" => Loans("WHERE l.ActualReturnDate IS NOT NULL"),
            "Members" => Database.GetDataTable("""
                SELECT MemberID, FirstName, LastName, MemberType, Email, Phone
                FROM Members
                ORDER BY LastName, FirstName;
                """),
            _ => Database.GetDataTable("""
                SELECT BookID, Title, Author, ISBN, Category, Quantity, AvailableQty
                FROM Books
                ORDER BY Title;
                """)
        };
    }

    private static System.Data.DataTable Loans(string whereClause) =>
        Database.GetDataTable($"""
            SELECT l.LoanID, b.Title, b.Author, m.FirstName + ' ' + m.LastName AS Member,
                   l.LoanDate, l.ExpectedReturnDate, l.ActualReturnDate,
                   CASE WHEN l.ActualReturnDate IS NULL AND l.ExpectedReturnDate < CAST(GETDATE() AS DATE)
                        THEN 'Overdue' ELSE l.LoanStatus END AS Status
            FROM Loans l
            INNER JOIN Books b ON b.BookID = l.BookID
            INNER JOIN Members m ON m.MemberID = l.MemberID
            {whereClause}
            ORDER BY l.ExpectedReturnDate;
            """);
}
