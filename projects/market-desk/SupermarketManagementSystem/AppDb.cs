using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace SupermarketManagementSystem;

public sealed class AppDb
{
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public AppDb()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DemoRetailDesk");
        Directory.CreateDirectory(folder);
        DatabasePath = Path.Combine(folder, "supermarket.db");
        _connectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString();
    }

    public void Initialize()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        ExecuteNonQuery(connection, transaction, SchemaSql);
        Seed(connection, transaction);
        transaction.Commit();
    }

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    public DataTable Query(string sql, params SqliteParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        using var reader = command.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    public object? Scalar(string sql, params SqliteParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        return command.ExecuteScalar();
    }

    public int Execute(string sql, params SqliteParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        return command.ExecuteNonQuery();
    }

    public static SqliteParameter P(string name, object? value) => new(name, value ?? DBNull.Value);

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    public UserSession? Login(string username, string password)
    {
        var table = Query(
            """
            SELECT u.UserID, u.Username, u.FullName, r.RoleName
            FROM Users u
            JOIN Roles r ON r.RoleID = u.RoleID
            WHERE u.Username = $username AND u.PasswordHash = $password AND u.IsActive = 1
            """,
            P("$username", username.Trim()),
            P("$password", HashPassword(password)));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        return new UserSession(
            Convert.ToInt32(row["UserID"]),
            Convert.ToString(row["Username"])!,
            Convert.ToString(row["FullName"])!,
            Convert.ToString(row["RoleName"])!);
    }

    public void SaveSale(
        UserSession cashier,
        IReadOnlyList<CartItem> items,
        string paymentMethod,
        decimal cashReceived,
        decimal cardAmount,
        decimal discount,
        decimal changeDue)
    {
        if (items.Count == 0)
        {
            throw new InvalidOperationException("Add at least one product to the receipt.");
        }

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        foreach (var item in items)
        {
            using var stockCommand = connection.CreateCommand();
            stockCommand.Transaction = transaction;
            stockCommand.CommandText = "SELECT QuantityInStock FROM Products WHERE ProductID = $id AND Status = 'Active'";
            stockCommand.Parameters.Add(P("$id", item.ProductId));
            var available = Convert.ToDecimal(stockCommand.ExecuteScalar() ?? 0m);
            if (available < item.Quantity)
            {
                throw new InvalidOperationException($"{item.ProductName} has only {available:0.###} in stock.");
            }
        }

        var subtotal = items.Sum(i => i.LineTotal);
        var vat = items.Sum(i => i.VatAmount);
        var total = Math.Max(0m, subtotal - discount);

        using var saleCommand = connection.CreateCommand();
        saleCommand.Transaction = transaction;
        saleCommand.CommandText =
            """
            INSERT INTO Sales (SaleDate, UserID, Subtotal, VATTotal, Discount, Total, CashReceived, ChangeDue, PaymentMethod, Status)
            VALUES ($date, $user, $subtotal, $vat, $discount, $total, $cash, $change, $method, 'Completed');
            SELECT last_insert_rowid();
            """;
        saleCommand.Parameters.AddRange([
            P("$date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
            P("$user", cashier.UserId),
            P("$subtotal", subtotal),
            P("$vat", vat),
            P("$discount", discount),
            P("$total", total),
            P("$cash", cashReceived),
            P("$change", changeDue),
            P("$method", paymentMethod)
        ]);
        var saleId = Convert.ToInt32(saleCommand.ExecuteScalar());

        foreach (var item in items)
        {
            ExecuteNonQuery(connection, transaction,
                """
                INSERT INTO SaleItems (SaleID, ProductID, Quantity, UnitPrice, VAT, LineTotal)
                VALUES ($sale, $product, $qty, $price, $vat, $line);
                UPDATE Products SET QuantityInStock = QuantityInStock - $qty WHERE ProductID = $product;
                INSERT INTO StockMovements (ProductID, MovementDate, MovementType, Quantity, Notes, UserID)
                VALUES ($product, $date, 'Sale', -$qty, $notes, $user);
                """,
                P("$sale", saleId),
                P("$product", item.ProductId),
                P("$qty", item.Quantity),
                P("$price", item.UnitPrice),
                P("$vat", item.VatRate),
                P("$line", item.LineTotal),
                P("$date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                P("$notes", $"Sale #{saleId}"),
                P("$user", cashier.UserId));
        }

        ExecuteNonQuery(connection, transaction,
            """
            INSERT INTO Payments (SaleID, PaymentMethod, Amount, CashAmount, CardAmount)
            VALUES ($sale, $method, $amount, $cash, $card)
            """,
            P("$sale", saleId),
            P("$method", paymentMethod),
            P("$amount", total),
            P("$cash", cashReceived),
            P("$card", cardAmount));

        transaction.Commit();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, SqliteTransaction transaction, string sql, params SqliteParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        command.ExecuteNonQuery();
    }

    private static void Seed(SqliteConnection connection, SqliteTransaction transaction)
    {
        ExecuteNonQuery(connection, transaction,
            """
            INSERT OR IGNORE INTO Roles (RoleID, RoleName) VALUES
            (1, 'Admin'), (2, 'Manager'), (3, 'Cashier');

            INSERT OR IGNORE INTO Users (UserID, Username, PasswordHash, FullName, RoleID, IsActive) VALUES
            (1, 'admin', $adminPassword, 'System Admin', 1, 1),
            (2, 'manager', $managerPassword, 'Store Manager', 2, 1),
            (3, 'cashier', $cashierPassword, 'Main Cashier', 3, 1);

            INSERT OR IGNORE INTO Settings (SettingKey, SettingValue) VALUES
            ('SupermarketName', 'Supermarket Management System'),
            ('Address', 'Main Street 1'),
            ('FiscalNumber', '000000000'),
            ('LowStockThreshold', '5'),
            ('NearExpiryDays', '30');
            """,
            P("$adminPassword", HashPassword("admin123")),
            P("$managerPassword", HashPassword("manager123")),
            P("$cashierPassword", HashPassword("cashier123")));

        ExecuteNonQuery(connection, transaction,
            """
            INSERT OR IGNORE INTO Categories (CategoryID, CategoryName, Description) VALUES
            (1, 'Food', 'Basic food products'),
            (2, 'Drinks', 'Water, juices and soft drinks'),
            (3, 'Hygiene', 'Personal hygiene products'),
            (4, 'Dairy', 'Milk and dairy products'),
            (5, 'Home', 'Household products');

            INSERT OR IGNORE INTO Suppliers (SupplierID, SupplierName, Phone, Email, Address, CompanyName) VALUES
            (1, 'Default Supplier', '000000025', 'demo31@example.invalid', 'Warehouse Street', 'Default Distribution');

            INSERT OR IGNORE INTO Products
            (ProductID, Barcode, ProductName, CategoryID, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierID, VAT, Status)
            VALUES
            (1, '100000000001', 'Coca-Cola 0.5L', 2, 0.45, 0.80, 50, 'piece', date('now', '+180 day'), 1, 18, 'Active'),
            (2, '100000000002', 'Bread', 1, 0.25, 0.50, 35, 'piece', date('now', '+2 day'), 1, 8, 'Active'),
            (3, '100000000003', 'Milk 1L', 4, 0.60, 1.00, 18, 'liter', date('now', '+10 day'), 1, 8, 'Active'),
            (4, '100000000004', 'Soap', 3, 0.35, 0.75, 10, 'piece', date('now', '+365 day'), 1, 18, 'Active');
            """);
    }

    private const string SchemaSql =
        """
        CREATE TABLE IF NOT EXISTS Roles (
            RoleID INTEGER PRIMARY KEY,
            RoleName TEXT NOT NULL UNIQUE
        );

        CREATE TABLE IF NOT EXISTS Users (
            UserID INTEGER PRIMARY KEY AUTOINCREMENT,
            Username TEXT NOT NULL UNIQUE,
            PasswordHash TEXT NOT NULL,
            FullName TEXT NOT NULL,
            RoleID INTEGER NOT NULL,
            IsActive INTEGER NOT NULL DEFAULT 1,
            FOREIGN KEY (RoleID) REFERENCES Roles(RoleID)
        );

        CREATE TABLE IF NOT EXISTS Categories (
            CategoryID INTEGER PRIMARY KEY AUTOINCREMENT,
            CategoryName TEXT NOT NULL UNIQUE,
            Description TEXT
        );

        CREATE TABLE IF NOT EXISTS Suppliers (
            SupplierID INTEGER PRIMARY KEY AUTOINCREMENT,
            SupplierName TEXT NOT NULL,
            Phone TEXT,
            Email TEXT,
            Address TEXT,
            CompanyName TEXT
        );

        CREATE TABLE IF NOT EXISTS Products (
            ProductID INTEGER PRIMARY KEY AUTOINCREMENT,
            Barcode TEXT NOT NULL UNIQUE,
            ProductName TEXT NOT NULL,
            CategoryID INTEGER,
            PurchasePrice REAL NOT NULL DEFAULT 0,
            SellingPrice REAL NOT NULL DEFAULT 0,
            QuantityInStock REAL NOT NULL DEFAULT 0,
            Unit TEXT NOT NULL DEFAULT 'piece',
            ExpiryDate TEXT,
            SupplierID INTEGER,
            VAT REAL NOT NULL DEFAULT 0,
            Status TEXT NOT NULL DEFAULT 'Active',
            FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID),
            FOREIGN KEY (SupplierID) REFERENCES Suppliers(SupplierID)
        );

        CREATE TABLE IF NOT EXISTS Staff (
            StaffID INTEGER PRIMARY KEY AUTOINCREMENT,
            FirstName TEXT NOT NULL,
            LastName TEXT NOT NULL,
            RoleID INTEGER NOT NULL,
            Phone TEXT,
            Email TEXT,
            Salary REAL NOT NULL DEFAULT 0,
            WorkSchedule TEXT,
            Status TEXT NOT NULL DEFAULT 'Active',
            Username TEXT,
            PasswordHash TEXT,
            FOREIGN KEY (RoleID) REFERENCES Roles(RoleID)
        );

        CREATE TABLE IF NOT EXISTS Sales (
            SaleID INTEGER PRIMARY KEY AUTOINCREMENT,
            SaleDate TEXT NOT NULL,
            UserID INTEGER NOT NULL,
            Subtotal REAL NOT NULL,
            VATTotal REAL NOT NULL,
            Discount REAL NOT NULL DEFAULT 0,
            Total REAL NOT NULL,
            CashReceived REAL NOT NULL DEFAULT 0,
            ChangeDue REAL NOT NULL DEFAULT 0,
            PaymentMethod TEXT NOT NULL,
            Status TEXT NOT NULL DEFAULT 'Completed',
            FOREIGN KEY (UserID) REFERENCES Users(UserID)
        );

        CREATE TABLE IF NOT EXISTS SaleItems (
            SaleItemID INTEGER PRIMARY KEY AUTOINCREMENT,
            SaleID INTEGER NOT NULL,
            ProductID INTEGER NOT NULL,
            Quantity REAL NOT NULL,
            UnitPrice REAL NOT NULL,
            VAT REAL NOT NULL DEFAULT 0,
            LineTotal REAL NOT NULL,
            FOREIGN KEY (SaleID) REFERENCES Sales(SaleID),
            FOREIGN KEY (ProductID) REFERENCES Products(ProductID)
        );

        CREATE TABLE IF NOT EXISTS Payments (
            PaymentID INTEGER PRIMARY KEY AUTOINCREMENT,
            SaleID INTEGER NOT NULL,
            PaymentMethod TEXT NOT NULL,
            Amount REAL NOT NULL,
            CashAmount REAL NOT NULL DEFAULT 0,
            CardAmount REAL NOT NULL DEFAULT 0,
            FOREIGN KEY (SaleID) REFERENCES Sales(SaleID)
        );

        CREATE TABLE IF NOT EXISTS StockMovements (
            StockMovementID INTEGER PRIMARY KEY AUTOINCREMENT,
            ProductID INTEGER NOT NULL,
            MovementDate TEXT NOT NULL,
            MovementType TEXT NOT NULL,
            Quantity REAL NOT NULL,
            Notes TEXT,
            UserID INTEGER,
            FOREIGN KEY (ProductID) REFERENCES Products(ProductID),
            FOREIGN KEY (UserID) REFERENCES Users(UserID)
        );

        CREATE TABLE IF NOT EXISTS Expenses (
            ExpenseID INTEGER PRIMARY KEY AUTOINCREMENT,
            ExpenseDate TEXT NOT NULL,
            Description TEXT NOT NULL,
            Amount REAL NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Settings (
            SettingKey TEXT PRIMARY KEY,
            SettingValue TEXT NOT NULL
        );
        """;
}

public sealed record UserSession(int UserId, string Username, string FullName, string RoleName)
{
    public bool IsAdmin => RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    public bool IsManager => RoleName.Equals("Manager", StringComparison.OrdinalIgnoreCase);
    public bool IsCashier => RoleName.Equals("Cashier", StringComparison.OrdinalIgnoreCase);
}

public sealed class CartItem
{
    public int ProductId { get; init; }
    public string Barcode { get; init; } = "";
    public string ProductName { get; init; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; init; }
    public decimal VatRate { get; init; }
    public decimal LineTotal => Quantity * UnitPrice;
    public decimal VatAmount => LineTotal * VatRate / (100m + VatRate);
}
