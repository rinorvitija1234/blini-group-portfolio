using Microsoft.Data.SqlClient;

namespace SchoolLibraryManager;

public sealed class MembersForm : Form
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _firstName = Ui.TextBox("First name");
    private readonly TextBox _lastName = Ui.TextBox("Last name");
    private readonly ComboBox _memberType = Ui.ComboBox("Student", "Teacher", "Staff");
    private readonly TextBox _email = Ui.TextBox("Email");
    private readonly TextBox _phone = Ui.TextBox("Phone");
    private readonly TextBox _search = Ui.TextBox("Search member");
    private int _selectedId;

    public MembersForm()
    {
        Text = "Members";
        Size = new Size(980, 600);
        BackColor = Ui.Surface;

        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 210, ColumnCount = 2, RowCount = 5 };
        AddRow(form, 0, "First Name", _firstName);
        AddRow(form, 1, "Last Name", _lastName);
        AddRow(form, 2, "Type", _memberType);
        AddRow(form, 3, "Email", _email);
        AddRow(form, 4, "Phone", _phone);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };
        buttons.Controls.Add(Ui.Button("Add", Add));
        buttons.Controls.Add(Ui.Button("Update", Update));
        buttons.Controls.Add(Ui.Button("Delete", Delete, Color.FromArgb(220, 38, 38)));
        buttons.Controls.Add(Ui.Button("Clear", (_, _) => Clear(), Color.FromArgb(75, 85, 99)));
        buttons.Controls.Add(_search);
        buttons.Controls.Add(Ui.Button("Search", (_, _) => LoadGrid()));

        var left = new Panel { Dock = DockStyle.Left, Width = 350, Padding = new Padding(12) };
        left.Controls.Add(buttons);
        left.Controls.Add(form);
        Controls.Add(_grid);
        Controls.Add(left);
        _grid.SelectionChanged += (_, _) => PickRow();
        LoadGrid();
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
            SELECT MemberID, FirstName, LastName, MemberType, Email, Phone
            FROM Members
            WHERE @term = '%%' OR FirstName LIKE @term OR LastName LIKE @term OR Email LIKE @term
            ORDER BY LastName, FirstName;
            """, Database.Param("@term", term));
    }

    private bool ValidateInput()
    {
        if (!string.IsNullOrWhiteSpace(_firstName.Text) && !string.IsNullOrWhiteSpace(_lastName.Text))
        {
            return true;
        }
        Ui.ShowError("Emri dhe mbiemri jane te detyrueshem.");
        return false;
    }

    private void Add(object? sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        Database.ExecuteNonQuery("""
            INSERT INTO Members (FirstName, LastName, MemberType, Email, Phone)
            VALUES (@first, @last, @type, @mail, @phone);
            """, Params());
        Ui.ShowSuccess("Anetari u shtua me sukses.");
        Clear();
        LoadGrid();
    }

    private void Update(object? sender, EventArgs e)
    {
        if (_selectedId == 0) { Ui.ShowError("Zgjedh nje anetar per ndryshim."); return; }
        if (!ValidateInput()) return;
        Database.ExecuteNonQuery("""
            UPDATE Members SET FirstName=@first, LastName=@last, MemberType=@type, Email=@mail, Phone=@phone
            WHERE MemberID=@id;
            """, Params(Database.Param("@id", _selectedId)));
        Ui.ShowSuccess("Anetari u ndryshua me sukses.");
        Clear();
        LoadGrid();
    }

    private void Delete(object? sender, EventArgs e)
    {
        if (_selectedId == 0) { Ui.ShowError("Zgjedh nje anetar per fshirje."); return; }
        var activeLoans = Convert.ToInt32(Database.ExecuteScalar(
            "SELECT COUNT(*) FROM Loans WHERE MemberID=@id AND ActualReturnDate IS NULL",
            Database.Param("@id", _selectedId)));
        if (activeLoans > 0)
        {
            Ui.ShowError("Fshirja nuk lejohet sepse anetari ka huazime aktive.");
            return;
        }
        Database.ExecuteNonQuery("DELETE FROM Loans WHERE MemberID=@id; DELETE FROM Members WHERE MemberID=@id;", Database.Param("@id", _selectedId));
        Ui.ShowSuccess("Anetari u fshi me sukses.");
        Clear();
        LoadGrid();
    }

    private SqlParameter[] Params(params SqlParameter[] extra) =>
    [
        Database.Param("@first", _firstName.Text.Trim()),
        Database.Param("@last", _lastName.Text.Trim()),
        Database.Param("@type", _memberType.Text),
        Database.Param("@mail", _email.Text.Trim()),
        Database.Param("@phone", _phone.Text.Trim()),
        ..extra
    ];

    private void PickRow()
    {
        if (_grid.CurrentRow?.DataBoundItem is not System.Data.DataRowView row) return;
        _selectedId = Convert.ToInt32(row["MemberID"]);
        _firstName.Text = row["FirstName"].ToString();
        _lastName.Text = row["LastName"].ToString();
        _memberType.Text = row["MemberType"].ToString();
        _email.Text = row["Email"].ToString();
        _phone.Text = row["Phone"].ToString();
    }

    private void Clear()
    {
        _selectedId = 0;
        _firstName.Clear();
        _lastName.Clear();
        _memberType.SelectedIndex = 0;
        _email.Clear();
        _phone.Clear();
    }
}
