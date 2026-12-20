using Microsoft.Data.Sqlite;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace SupermarketManagementSystem;

public static class Database
{
    private static readonly string ProjectRoot = ResolveProjectRoot();
    private static readonly string AppFolder = Path.Combine(ProjectRoot, "Data");


    public static readonly string DbPath = ResolveDatabasePath();
    private static string ConnectionString => $"Data Source={DbPath}";

    public static void Initialize()
    {
        Directory.CreateDirectory(AppFolder);


        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = Schema;
        command.ExecuteNonQuery();
        MigrateSchema(connection);

        Execute("INSERT OR IGNORE INTO Roles(RoleID, RoleName) VALUES (1,'Admin'),(2,'Manager'),(3,'Cashier');");
        Execute("""
            INSERT OR IGNORE INTO Staff(FirstName, LastName, Role, Phone, Email, Salary, WorkSchedule, Status, Username, PasswordHash)
            VALUES
            ('System','Admin','Admin','','',0,'Full time','Aktiv','admin',@adminHash),
            ('Demo','Manager','Manager','','',0,'Morning','Aktiv','manager',@managerHash),
            ('Demo','Cashier','Cashier','','',0,'Morning','Aktiv','cashier',@cashierHash);
            """,
            ("@adminHash", HashPassword("admin123")),
            ("@managerHash", HashPassword("manager123")),
            ("@cashierHash", HashPassword("cashier123")));
        Execute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES ('SupermarketName','Supermarket Demo'),('Address','Prishtine'),('FiscalNumber','000000000');");
        Execute("INSERT OR IGNORE INTO Categories(CategoryID, CategoryName) VALUES (1,'Ushqime'),(2,'Pije'),(3,'Higjiene'),(4,'Peme dhe perime'),(5,'Bulmet');");
        Execute("INSERT OR IGNORE INTO Suppliers(SupplierID, SupplierName, Phone, Email, Address, CompanyName) VALUES (1,'Furnitori Kryesor','','','', 'Demo Supply');");
        Execute("""
            INSERT OR IGNORE INTO Products(ProductID, Barcode, ProductName, CategoryID, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierID, VAT, Status)
            VALUES
            (1,'100001','Coca-Cola 0.5L',2,0.45,0.75,50,'cope',date('now','+180 day'),1,18,'Aktiv'),
            (2,'100002','Buke e bardhe',1,0.25,0.50,30,'cope',date('now','+2 day'),1,8,'Aktiv'),
            (3,'100003','Qumesht 1L',5,0.55,0.90,20,'liter',date('now','+10 day'),1,8,'Aktiv');
            """);
    }

    public static SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public static CurrentUser? Authenticate(string username, string password)
    {
        var table = Query("""
            SELECT StaffID, Username, FirstName || ' ' || LastName AS FullName, Role
            FROM Staff
            WHERE Username = @username AND PasswordHash = @hash AND Status IN ('Aktiv', 'Active')
            LIMIT 1;
            """, ("@username", username), ("@hash", HashPassword(password)));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        return new CurrentUser(Convert.ToInt32(row["StaffID"]), row["Username"].ToString()!, row["FullName"].ToString()!, row["Role"].ToString()!);
    }

    public static DataTable Query(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        using var reader = command.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    public static int Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteNonQuery();
    }

    public static object? Scalar(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteScalar();
    }

    public static Product? FindProduct(string term)
    {
        var table = Query("""
            SELECT p.ProductID, p.Barcode, p.ProductName, c.CategoryName AS Category, p.PurchasePrice, p.SellingPrice,
                   p.QuantityInStock, p.Unit, p.ExpiryDate, s.SupplierName AS Supplier, p.VAT, p.Status
            FROM Products p
            LEFT JOIN Categories c ON c.CategoryID = p.CategoryID
            LEFT JOIN Suppliers s ON s.SupplierID = p.SupplierID
            WHERE p.Status = 'Aktiv' AND (p.Barcode = @term OR p.ProductName LIKE '%' || @term || '%')
            ORDER BY CASE WHEN p.Barcode = @term THEN 0 ELSE 1 END, p.ProductName
            LIMIT 1;
            """, ("@term", term));
        return table.Rows.Count == 0 ? null : MapProduct(table.Rows[0]);
    }

    public static Product MapProduct(DataRow row) => new()
    {
        ProductID = Convert.ToInt32(row["ProductID"]),
        Barcode = row["Barcode"].ToString() ?? "",
        ProductName = row["ProductName"].ToString() ?? "",
        Category = row["Category"].ToString() ?? "",
        PurchasePrice = Convert.ToDecimal(row["PurchasePrice"]),
        SellingPrice = Convert.ToDecimal(row["SellingPrice"]),
        QuantityInStock = Convert.ToDecimal(row["QuantityInStock"]),
        Unit = row["Unit"].ToString() ?? "",
        ExpiryDate = row["ExpiryDate"] == DBNull.Value ? null : Convert.ToDateTime(row["ExpiryDate"]),
        Supplier = row["Supplier"].ToString() ?? "",
        VAT = Convert.ToDecimal(row["VAT"]),
        Status = row["Status"].ToString() ?? "Aktiv"
    };

    public static int SaveSale(CurrentUser user, IReadOnlyList<CartItem> items, string paymentMethod, decimal paidAmount, decimal changeAmount)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var total = items.Sum(i => i.LineTotal);
            var vat = items.Sum(i => i.LineTotal * i.VAT / (100 + i.VAT));

            using var saleCommand = CreateCommand(connection, """
                INSERT INTO Sales(ReceiptNumber, SaleDate, SoldAt, CashierID, TotalAmount, Total, VATAmount, VATTotal, PaidAmount, CashReceived, ChangeAmount, ChangeDue, PaymentMethod, Status)
                VALUES (@receipt, datetime('now','localtime'), datetime('now','localtime'), @cashier, @total, @total, @vat, @vat, @paid, @paid, @change, @change, @method, 'Completed');
                SELECT last_insert_rowid();
                """,
                ("@receipt", $"INV-{DateTime.Now:yyyyMMdd-HHmmss}"),
                ("@cashier", user.UserId),
                ("@total", total),
                ("@vat", vat),
                ("@paid", paidAmount),
                ("@change", changeAmount),
                ("@method", paymentMethod));
            saleCommand.Transaction = transaction;
            var saleId = Convert.ToInt32(saleCommand.ExecuteScalar());

            foreach (var item in items)
            {
                using var itemCommand = CreateCommand(connection, """
                    INSERT INTO SaleItems(SaleID, ProductID, Quantity, UnitPrice, VAT, LineTotal)
                    VALUES (@sale, @product, @quantity, @price, @vat, @line);
                    """,
                    ("@sale", saleId), ("@product", item.ProductID), ("@quantity", item.Quantity),
                    ("@price", item.UnitPrice), ("@vat", item.VAT), ("@line", item.LineTotal));
                itemCommand.Transaction = transaction;
                itemCommand.ExecuteNonQuery();

                using var stockCommand = CreateCommand(connection, """
                    UPDATE Products SET QuantityInStock = QuantityInStock - @quantity WHERE ProductID = @product;
                    INSERT INTO StockMovements(ProductID, MovementDate, MovementType, Quantity, Notes, UserID)
                    VALUES (@product, datetime('now','localtime'), 'OUT', @quantity, 'Sale #' || @sale, @user);
                    """,
                    ("@quantity", item.Quantity), ("@product", item.ProductID), ("@sale", saleId), ("@user", user.UserId));
                stockCommand.Transaction = transaction;
                stockCommand.ExecuteNonQuery();
            }

            using var paymentCommand = CreateCommand(connection, """
                INSERT INTO Payments(SaleID, PaymentMethod, Method, Amount, PaidAt)
                VALUES (@sale, @method, @method, @amount, datetime('now','localtime'));
                """, ("@sale", saleId), ("@method", paymentMethod), ("@amount", total));
            paymentCommand.Transaction = transaction;
            paymentCommand.ExecuteNonQuery();

            transaction.Commit();
            return saleId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public static void BackupDatabase(string destinationFolder)
    {
        Directory.CreateDirectory(destinationFolder);
        File.Copy(DbPath, Path.Combine(destinationFolder, $"supermarket-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db"), overwrite: false);
    }

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    private static SqliteCommand CreateCommand(SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return command;
    }

    private static int Execute(SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteNonQuery();
    }

    private static string ResolveDatabasePath()
    {


        return Path.Combine(AppFolder, "supermarket.db");
    }

    private static void MigrateSchema(SqliteConnection connection)
    {
        EnsureColumn(connection, "Categories", "Status", "TEXT NOT NULL DEFAULT 'Aktiv'");
        EnsureColumn(connection, "Sales", "ReceiptNumber", "TEXT");
        EnsureColumn(connection, "Sales", "SaleDate", "TEXT");
        EnsureColumn(connection, "Sales", "SoldAt", "TEXT");
        EnsureColumn(connection, "Sales", "TotalAmount", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "Total", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "VATAmount", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "VATTotal", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "PaidAmount", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "CashReceived", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "ChangeAmount", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "ChangeDue", "REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Sales", "PaymentMethod", "TEXT");
        EnsureColumn(connection, "Payments", "PaymentMethod", "TEXT");
        EnsureColumn(connection, "Payments", "Method", "TEXT");
        EnsureColumn(connection, "Payments", "PaidAt", "TEXT");
        EnsureColumn(connection, "StockMovements", "UserID", "INTEGER");

        Execute(connection, "UPDATE Categories SET Status = 'Aktiv' WHERE Status IS NULL OR Status = '';");
        Execute(connection, "UPDATE Sales SET SaleDate = COALESCE(SaleDate, SoldAt, datetime('now','localtime')), ReceiptNumber = COALESCE(ReceiptNumber, 'INV-' || SaleID) WHERE SaleDate IS NULL OR ReceiptNumber IS NULL;");
        Execute(connection, "UPDATE Payments SET PaymentMethod = COALESCE(PaymentMethod, Method, 'Cash'), Method = COALESCE(Method, PaymentMethod, 'Cash'), PaidAt = COALESCE(PaidAt, datetime('now','localtime')) WHERE PaymentMethod IS NULL OR Method IS NULL OR PaidAt IS NULL;");
    }

    private static void EnsureColumn(SqliteConnection connection, string tableName, string columnName, string definition)
    {
        using var info = CreateCommand(connection, $"PRAGMA table_info({tableName});");
        using var reader = info.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        Execute(connection, $"ALTER TABLE {tableName} ADD COLUMN {columnName} {definition};");
    }

    private static string ResolveProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketManagementSystem.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        var current = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(current, "SupermarketManagementSystem.csproj")))
        {
            return current;
        }

        return AppContext.BaseDirectory;
    }

    private const string Schema = """
        CREATE TABLE IF NOT EXISTS Roles(RoleID INTEGER PRIMARY KEY, RoleName TEXT NOT NULL UNIQUE);
        CREATE TABLE IF NOT EXISTS Staff(
            StaffID INTEGER PRIMARY KEY AUTOINCREMENT,
            FirstName TEXT NOT NULL,
            LastName TEXT NOT NULL,
            Role TEXT NOT NULL,
            Phone TEXT,
            Email TEXT,
            Salary REAL NOT NULL DEFAULT 0,
            WorkSchedule TEXT,
            Status TEXT NOT NULL DEFAULT 'Aktiv',
            Username TEXT NOT NULL UNIQUE,
            PasswordHash TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Categories(CategoryID INTEGER PRIMARY KEY AUTOINCREMENT, CategoryName TEXT NOT NULL UNIQUE, Status TEXT NOT NULL DEFAULT 'Aktiv');
        CREATE TABLE IF NOT EXISTS Suppliers(SupplierID INTEGER PRIMARY KEY AUTOINCREMENT, SupplierName TEXT NOT NULL, Phone TEXT, Email TEXT, Address TEXT, CompanyName TEXT);
        CREATE TABLE IF NOT EXISTS Products(
            ProductID INTEGER PRIMARY KEY AUTOINCREMENT,
            Barcode TEXT NOT NULL UNIQUE,
            ProductName TEXT NOT NULL,
            CategoryID INTEGER,
            PurchasePrice REAL NOT NULL DEFAULT 0,
            SellingPrice REAL NOT NULL DEFAULT 0,
            QuantityInStock REAL NOT NULL DEFAULT 0,
            Unit TEXT NOT NULL DEFAULT 'cope',
            ExpiryDate TEXT,
            SupplierID INTEGER,
            VAT REAL NOT NULL DEFAULT 18,
            Status TEXT NOT NULL DEFAULT 'Aktiv',
            FOREIGN KEY(CategoryID) REFERENCES Categories(CategoryID),
            FOREIGN KEY(SupplierID) REFERENCES Suppliers(SupplierID)
        );
        CREATE TABLE IF NOT EXISTS Sales(
            SaleID INTEGER PRIMARY KEY AUTOINCREMENT,
            ReceiptNumber TEXT NOT NULL UNIQUE,
            SaleDate TEXT NOT NULL,
            CashierID INTEGER NOT NULL,
            TotalAmount REAL NOT NULL,
            VATAmount REAL NOT NULL,
            PaidAmount REAL NOT NULL,
            ChangeAmount REAL NOT NULL,
            Status TEXT NOT NULL,
            FOREIGN KEY(CashierID) REFERENCES Staff(StaffID)
        );
        CREATE TABLE IF NOT EXISTS SaleItems(
            SaleItemID INTEGER PRIMARY KEY AUTOINCREMENT,
            SaleID INTEGER NOT NULL,
            ProductID INTEGER NOT NULL,
            Quantity REAL NOT NULL,
            UnitPrice REAL NOT NULL,
            VAT REAL NOT NULL,
            LineTotal REAL NOT NULL,
            FOREIGN KEY(SaleID) REFERENCES Sales(SaleID),
            FOREIGN KEY(ProductID) REFERENCES Products(ProductID)
        );
        CREATE TABLE IF NOT EXISTS Payments(PaymentID INTEGER PRIMARY KEY AUTOINCREMENT, SaleID INTEGER NOT NULL, PaymentMethod TEXT NOT NULL, Amount REAL NOT NULL);
        CREATE TABLE IF NOT EXISTS StockMovements(MovementID INTEGER PRIMARY KEY AUTOINCREMENT, ProductID INTEGER NOT NULL, MovementDate TEXT NOT NULL, MovementType TEXT NOT NULL, Quantity REAL NOT NULL, Notes TEXT, UserID INTEGER);
        CREATE TABLE IF NOT EXISTS Expenses(ExpenseID INTEGER PRIMARY KEY AUTOINCREMENT, ExpenseDate TEXT NOT NULL, Description TEXT NOT NULL, Amount REAL NOT NULL);
        CREATE TABLE IF NOT EXISTS Settings(Key TEXT PRIMARY KEY, Value TEXT NOT NULL);
        """;
}
