using Microsoft.Data.SqlClient;

namespace SchoolLibraryManager;

public sealed class BooksForm : Form
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _title = Ui.TextBox("Title");
    private readonly TextBox _author = Ui.TextBox("Author");
    private readonly TextBox _isbn = Ui.TextBox("ISBN");
    private readonly TextBox _category = Ui.TextBox("Category");
    private readonly NumericUpDown _quantity = new() { Minimum = 1, Maximum = 10000, Width = 210, Margin = new Padding(4) };
    private readonly NumericUpDown _available = new() { Minimum = 0, Maximum = 10000, Width = 210, Margin = new Padding(4) };
    private readonly TextBox _search = Ui.TextBox("Search title, author or ISBN");
    private int _selectedId;

    public BooksForm()
    {
        Text = "Books";
        Size = new Size(1050, 640);
        BackColor = Ui.Surface;

        var form = BuildFormPanel();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };
        buttons.Controls.Add(Ui.Button("Add", Add));
        buttons.Controls.Add(Ui.Button("Update", Update));
        buttons.Controls.Add(Ui.Button("Delete", Delete, Color.FromArgb(220, 38, 38)));
        buttons.Controls.Add(Ui.Button("Clear", (_, _) => Clear(), Color.FromArgb(75, 85, 99)));
        buttons.Controls.Add(_search);
        buttons.Controls.Add(Ui.Button("Search", (_, _) => LoadGrid()));

        var left = new Panel { Dock = DockStyle.Left, Width = 360, Padding = new Padding(12) };
        left.Controls.Add(buttons);
        left.Controls.Add(form);
        Controls.Add(_grid);
        Controls.Add(left);

        _grid.SelectionChanged += (_, _) => PickRow();
        LoadGrid();
    }

    private TableLayoutPanel BuildFormPanel()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Top, Height = 245, ColumnCount = 2, RowCount = 6 };
        AddRow(panel, 0, "Title", _title);
        AddRow(panel, 1, "Author", _author);
        AddRow(panel, 2, "ISBN", _isbn);
        AddRow(panel, 3, "Category", _category);
        AddRow(panel, 4, "Quantity", _quantity);
        AddRow(panel, 5, "Available", _available);
        return panel;
    }

    private static void AddRow(TableLayoutPanel panel, int row, string label, Control input)
    {
        panel.Controls.Add(Ui.Label(label), 0, row);
        panel.Controls.Add(input, 1, row);
    }

    private void LoadGrid()
    {
        var term = $"%{_search.Text.Trim()}%";
        _grid.DataSource = Database.GetDataTable("""
            SELECT BookID, Title, Author, ISBN, Category, Quantity, AvailableQty
            FROM Books
            WHERE @term = '%%' OR Title LIKE @term OR Author LIKE @term OR ISBN LIKE @term
            ORDER BY Title;
            """, Database.Param("@term", term));
    }

    private bool ValidateInput(bool checkIsbn)
    {
        if (string.IsNullOrWhiteSpace(_title.Text) || string.IsNullOrWhiteSpace(_author.Text) || string.IsNullOrWhiteSpace(_isbn.Text))
        {
            Ui.ShowError("Title, Author dhe ISBN jane te detyrueshme.");
            return false;
        }
        if (_available.Value > _quantity.Value)
        {
            Ui.ShowError("AvailableQty nuk mund te jete me e madhe se Quantity.");
            return false;
        }
        if (checkIsbn)
        {
            var exists = Convert.ToInt32(Database.ExecuteScalar(
                "SELECT COUNT(*) FROM Books WHERE ISBN=@isbn AND BookID<>@id",
                Database.Param("@isbn", _isbn.Text.Trim()),
                Database.Param("@id", _selectedId)));
            if (exists > 0)
            {
                Ui.ShowError("ISBN ekziston tashme ne databaze.");
                return false;
            }
        }
        return true;
    }

    private void Add(object? sender, EventArgs e)
    {
        if (!ValidateInput(true)) return;
        Database.ExecuteNonQuery("""
            INSERT INTO Books (Title, Author, ISBN, Category, Quantity, AvailableQty)
            VALUES (@title, @author, @isbn, @category, @quantity, @available);
            """, Params());
        Ui.ShowSuccess("Libri u shtua me sukses.");
        Clear();
        LoadGrid();
    }

    private void Update(object? sender, EventArgs e)
    {
        if (_selectedId == 0) { Ui.ShowError("Zgjedh nje liber per ndryshim."); return; }
        if (!ValidateInput(true)) return;
        Database.ExecuteNonQuery("""
            UPDATE Books SET Title=@title, Author=@author, ISBN=@isbn, Category=@category,
                             Quantity=@quantity, AvailableQty=@available
            WHERE BookID=@id;
            """, Params(Database.Param("@id", _selectedId)));
        Ui.ShowSuccess("Libri u ndryshua me sukses.");
        Clear();
        LoadGrid();
    }

    private void Delete(object? sender, EventArgs e)
    {
        if (_selectedId == 0) { Ui.ShowError("Zgjedh nje liber per fshirje."); return; }
        var activeLoans = Convert.ToInt32(Database.ExecuteScalar(
            "SELECT COUNT(*) FROM Loans WHERE BookID=@id AND ActualReturnDate IS NULL",
            Database.Param("@id", _selectedId)));
        if (activeLoans > 0)
        {
            Ui.ShowError("Fshirja nuk lejohet sepse libri ka huazime aktive.");
            return;
        }
        Database.ExecuteNonQuery("DELETE FROM Loans WHERE BookID=@id; DELETE FROM Books WHERE BookID=@id;", Database.Param("@id", _selectedId));
        Ui.ShowSuccess("Libri u fshi me sukses.");
        Clear();
        LoadGrid();
    }

    private SqlParameter[] Params(params SqlParameter[] extra)
    {
        return
        [
            Database.Param("@title", _title.Text.Trim()),
            Database.Param("@author", _author.Text.Trim()),
            Database.Param("@isbn", _isbn.Text.Trim()),
            Database.Param("@category", _category.Text.Trim()),
            Database.Param("@quantity", (int)_quantity.Value),
            Database.Param("@available", (int)_available.Value),
            ..extra
        ];
    }

    private void PickRow()
    {
        if (_grid.CurrentRow?.DataBoundItem is not System.Data.DataRowView row) return;
        _selectedId = Convert.ToInt32(row["BookID"]);
        _title.Text = row["Title"].ToString();
        _author.Text = row["Author"].ToString();
        _isbn.Text = row["ISBN"].ToString();
        _category.Text = row["Category"].ToString();
        _quantity.Value = Convert.ToDecimal(row["Quantity"]);
        _available.Value = Convert.ToDecimal(row["AvailableQty"]);
    }

    private void Clear()
    {
        _selectedId = 0;
        _title.Clear();
        _author.Clear();
        _isbn.Clear();
        _category.Clear();
        _quantity.Value = 1;
        _available.Value = 0;
    }
}
