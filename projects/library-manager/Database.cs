using System.Data;
using Microsoft.Data.SqlClient;

namespace SchoolLibraryManager;

public static class Database
{
    public const string DatabaseName = "PortfolioLibraryDemo";
    public static readonly string MasterConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=True;TrustServerCertificate=True;";

    public static readonly string ConnectionString =
        @$"Server=(localdb)\MSSQLLocalDB;Database={DatabaseName};Integrated Security=True;TrustServerCertificate=True;";

    public static void Initialize()
    {
        using var master = new SqlConnection(MasterConnectionString);
        master.Open();
        using (var command = new SqlCommand(
            $"IF DB_ID('{DatabaseName}') IS NULL CREATE DATABASE {DatabaseName};", master))
        {
            command.ExecuteNonQuery();
        }

        var ready = Convert.ToInt32(ExecuteScalar("SELECT COUNT(*) FROM sys.tables WHERE name IN ('Users','Books','Members','Loans')")) == 4;
        if (ready && Convert.ToInt32(ExecuteScalar("SELECT COUNT(*) FROM Users WHERE Username = 'admin'")) > 0)
        {
            return;
        }

        ExecuteNonQuery("""
            IF OBJECT_ID('Users') IS NULL
            CREATE TABLE Users (
                UserID INT IDENTITY(1,1) PRIMARY KEY,
                FullName NVARCHAR(100) NOT NULL,
                Username NVARCHAR(50) NOT NULL UNIQUE,
                Password NVARCHAR(100) NOT NULL,
                Role NVARCHAR(20) NOT NULL
            );

            IF OBJECT_ID('Books') IS NULL
            CREATE TABLE Books (
                BookID INT IDENTITY(1,1) PRIMARY KEY,
                Title NVARCHAR(150) NOT NULL,
                Author NVARCHAR(100) NOT NULL,
                ISBN NVARCHAR(50) NOT NULL UNIQUE,
                Category NVARCHAR(80),
                Quantity INT NOT NULL,
                AvailableQty INT NOT NULL
            );

            IF OBJECT_ID('Members') IS NULL
            CREATE TABLE Members (
                MemberID INT IDENTITY(1,1) PRIMARY KEY,
                FirstName NVARCHAR(80) NOT NULL,
                LastName NVARCHAR(80) NOT NULL,
                MemberType NVARCHAR(30) NOT NULL,
                Email NVARCHAR(100),
                Phone NVARCHAR(30)
            );

            IF OBJECT_ID('Loans') IS NULL
            CREATE TABLE Loans (
                LoanID INT IDENTITY(1,1) PRIMARY KEY,
                BookID INT NOT NULL,
                MemberID INT NOT NULL,
                LoanDate DATE NOT NULL,
                ExpectedReturnDate DATE NOT NULL,
                ActualReturnDate DATE,
                LoanStatus NVARCHAR(30) NOT NULL,
                FOREIGN KEY (BookID) REFERENCES Books(BookID),
                FOREIGN KEY (MemberID) REFERENCES Members(MemberID)
            );

            IF NOT EXISTS (SELECT 1 FROM Users WHERE Username = 'admin')
                INSERT INTO Users (FullName, Username, Password, Role)
                VALUES ('System Admin', 'admin', 'admin123', 'Admin');

            IF NOT EXISTS (SELECT 1 FROM Books)
            BEGIN
                INSERT INTO Books (Title, Author, ISBN, Category, Quantity, AvailableQty) VALUES
                ('Kronike ne gur', 'Ismail Kadare', '978-99956-87-01-1', 'Roman', 6, 5),
                ('Prilli i thyer', 'Ismail Kadare', '978-99956-87-02-8', 'Roman', 4, 4),
                ('Matematika 10', 'Grup Autoresh', '978-9951-16-120-1', 'Shkollor', 10, 10),
                ('Bazat e Programimit', 'Arben Dervishi', '978-9951-16-221-5', 'Teknologji', 3, 2);
            END

            IF NOT EXISTS (SELECT 1 FROM Members)
            BEGIN
                INSERT INTO Members (FirstName, LastName, MemberType, Email, Phone) VALUES
                ('Elira', 'Hoxha', 'Student', 'demo4@example.invalid', '000000003'),
                ('Ardit', 'Krasniqi', 'Student', 'demo5@example.invalid', '000000004'),
                ('Mira', 'Berisha', 'Teacher', 'demo6@example.invalid', '000000005');
            END

            IF NOT EXISTS (SELECT 1 FROM Loans)
            BEGIN
                INSERT INTO Loans (BookID, MemberID, LoanDate, ExpectedReturnDate, ActualReturnDate, LoanStatus)
                VALUES (1, 1, DATEADD(day, -4, GETDATE()), DATEADD(day, 10, GETDATE()), NULL, 'Active'),
                       (4, 3, DATEADD(day, -20, GETDATE()), DATEADD(day, -6, GETDATE()), NULL, 'Active');
            END
            """);
    }

    public static DataTable GetDataTable(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(ConnectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static object? ExecuteScalar(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(ConnectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        connection.Open();
        return command.ExecuteScalar();
    }

    public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(ConnectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        connection.Open();
        return command.ExecuteNonQuery();
    }

    public static SqlParameter Param(string name, object? value) =>
        new(name, value ?? DBNull.Value);
}
