using Microsoft.Data.Sqlite;
using SupermarketManagementSystem.Models;

namespace SupermarketManagementSystem.Services;

public class SupermarketDatabase
{
    private readonly string _databasePath;

    public SupermarketDatabase(IWebHostEnvironment environment)
    {
        var dataDirectory = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(dataDirectory);
        _databasePath = Path.Combine(dataDirectory, "supermarket.db");
    }

    public void Initialize()
    {
        using var connection = OpenConnection();
        Execute(connection, """
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS Roles (
                RoleId INTEGER PRIMARY KEY AUTOINCREMENT,
                RoleName TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS Users (
                UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                RoleId INTEGER NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (RoleId) REFERENCES Roles (RoleId)
            );

            CREATE TABLE IF NOT EXISTS Categories (
                CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
                CategoryName TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS Suppliers (
                SupplierId INTEGER PRIMARY KEY AUTOINCREMENT,
                SupplierName TEXT NOT NULL,
                Phone TEXT NOT NULL,
                Email TEXT NOT NULL,
                Address TEXT NOT NULL,
                CompanyName TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Products (
                ProductId INTEGER PRIMARY KEY AUTOINCREMENT,
                Barcode TEXT NOT NULL UNIQUE,
                ProductName TEXT NOT NULL,
                CategoryId INTEGER NOT NULL,
                PurchasePrice REAL NOT NULL,
                SellingPrice REAL NOT NULL,
                QuantityInStock REAL NOT NULL,
                Unit TEXT NOT NULL,
                ExpiryDate TEXT NOT NULL,
                SupplierId INTEGER NOT NULL,
                VAT REAL NOT NULL,
                Status TEXT NOT NULL,
                FOREIGN KEY (CategoryId) REFERENCES Categories (CategoryId),
                FOREIGN KEY (SupplierId) REFERENCES Suppliers (SupplierId)
            );

            CREATE TABLE IF NOT EXISTS Staff (
                StaffId INTEGER PRIMARY KEY AUTOINCREMENT,
                FirstName TEXT NOT NULL,
                LastName TEXT NOT NULL,
                Role TEXT NOT NULL,
                Phone TEXT NOT NULL,
                Email TEXT NOT NULL,
                Salary REAL NOT NULL,
                WorkSchedule TEXT NOT NULL,
                Status TEXT NOT NULL,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Sales (
                SaleId INTEGER PRIMARY KEY AUTOINCREMENT,
                SoldAt TEXT NOT NULL,
                CashierId INTEGER NOT NULL,
                Total REAL NOT NULL,
                VATTotal REAL NOT NULL,
                CashReceived REAL NOT NULL,
                ChangeDue REAL NOT NULL,
                PaymentMethod TEXT NOT NULL,
                Status TEXT NOT NULL,
                FOREIGN KEY (CashierId) REFERENCES Staff (StaffId)
            );

            CREATE TABLE IF NOT EXISTS SaleItems (
                SaleItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                SaleId INTEGER NOT NULL,
                ProductId INTEGER NOT NULL,
                Quantity REAL NOT NULL,
                UnitPrice REAL NOT NULL,
                VAT REAL NOT NULL,
                LineTotal REAL NOT NULL,
                FOREIGN KEY (SaleId) REFERENCES Sales (SaleId),
                FOREIGN KEY (ProductId) REFERENCES Products (ProductId)
            );

            CREATE TABLE IF NOT EXISTS Payments (
                PaymentId INTEGER PRIMARY KEY AUTOINCREMENT,
                SaleId INTEGER NOT NULL,
                Method TEXT NOT NULL,
                Amount REAL NOT NULL,
                PaidAt TEXT NOT NULL,
                FOREIGN KEY (SaleId) REFERENCES Sales (SaleId)
            );

            CREATE TABLE IF NOT EXISTS StockMovements (
                StockMovementId INTEGER PRIMARY KEY AUTOINCREMENT,
                ProductId INTEGER NOT NULL,
                MovementType TEXT NOT NULL,
                Quantity REAL NOT NULL,
                MovementDate TEXT NOT NULL,
                Notes TEXT NOT NULL,
                FOREIGN KEY (ProductId) REFERENCES Products (ProductId)
            );

            CREATE TABLE IF NOT EXISTS Expenses (
                ExpenseId INTEGER PRIMARY KEY AUTOINCREMENT,
                Description TEXT NOT NULL,
                Amount REAL NOT NULL,
                ExpenseDate TEXT NOT NULL
            );

            CREATE TRIGGER IF NOT EXISTS trg_saleitem_prevent_negative_stock
            BEFORE INSERT ON SaleItems
            FOR EACH ROW
            WHEN (SELECT QuantityInStock FROM Products WHERE ProductId = NEW.ProductId) < NEW.Quantity
            BEGIN
                SELECT RAISE(ABORT, 'Not enough stock for this product.');
            END;

            CREATE TRIGGER IF NOT EXISTS trg_saleitem_decrease_stock
            AFTER INSERT ON SaleItems
            FOR EACH ROW
            BEGIN
                UPDATE Products
                SET QuantityInStock = QuantityInStock - NEW.Quantity
                WHERE ProductId = NEW.ProductId;

                INSERT INTO StockMovements (ProductId, MovementType, Quantity, MovementDate, Notes)
                VALUES (NEW.ProductId, 'OUT', NEW.Quantity, datetime('now'), 'Sale #' || NEW.SaleId);
            END;
            """);

        Seed(connection);
    }

    public SupermarketViewModel BuildDashboard(string? message = null)
    {
        return new SupermarketViewModel
        {
            DatabasePath = _databasePath,
            Message = message,
            Metrics = new List<MetricCard>
            {
                new() { Label = "Products", Value = Scalar("SELECT COUNT(*) FROM Products;") },
                new() { Label = "Stock Value", Value = Money(ScalarDecimal("SELECT IFNULL(SUM(QuantityInStock * PurchasePrice), 0) FROM Products;")) },
                new() { Label = "Today Sales", Value = Money(ScalarDecimal("SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE date(SoldAt) = date('now');")) },
                new() { Label = "Low Stock", Value = Scalar("SELECT COUNT(*) FROM Products WHERE QuantityInStock <= 10;") }
            },
            Products = QueryProducts(),
            Categories = QueryCategories(),
            Suppliers = QuerySuppliers(),
            Staff = QueryStaff(),
            StockAlerts = QueryStockAlerts(),
            Reports = QueryReports(),
            RecentSales = QueryRecentSales()
        };
    }

    public void AddProduct(string barcode, string productName, int categoryId, decimal purchasePrice, decimal sellingPrice, decimal quantity, string unit, string expiryDate, int supplierId, decimal vat, string status)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Products (Barcode, ProductName, CategoryId, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierId, VAT, Status)
            VALUES ($barcode, $name, $categoryId, $purchasePrice, $sellingPrice, $quantity, $unit, $expiryDate, $supplierId, $vat, $status);
            """;
        Add(command, "$barcode", barcode);
        Add(command, "$name", productName);
        Add(command, "$categoryId", categoryId);
        Add(command, "$purchasePrice", purchasePrice);
        Add(command, "$sellingPrice", sellingPrice);
        Add(command, "$quantity", quantity);
        Add(command, "$unit", unit);
        Add(command, "$expiryDate", expiryDate);
        Add(command, "$supplierId", supplierId);
        Add(command, "$vat", vat);
        Add(command, "$status", status);
        command.ExecuteNonQuery();
    }

    public void AddCategory(string categoryName)
    {
        Execute("INSERT OR IGNORE INTO Categories (CategoryName) VALUES ($name);", ("$name", categoryName));
    }

    public void AddSupplier(string supplierName, string phone, string email, string address, string companyName)
    {
        Execute("""
            INSERT INTO Suppliers (SupplierName, Phone, Email, Address, CompanyName)
            VALUES ($name, $phone, $email, $address, $company);
            """, ("$name", supplierName), ("$phone", phone), ("$email", email), ("$address", address), ("$company", companyName));
    }

    public void AddStaff(string firstName, string lastName, string role, string phone, string email, decimal salary, string schedule, string status, string username, string password)
    {
        Execute("""
            INSERT INTO Staff (FirstName, LastName, Role, Phone, Email, Salary, WorkSchedule, Status, Username, PasswordHash)
            VALUES ($firstName, $lastName, $role, $phone, $email, $salary, $schedule, $status, $username, $password);
            """, ("$firstName", firstName), ("$lastName", lastName), ("$role", role), ("$phone", phone), ("$email", email),
            ("$salary", salary), ("$schedule", schedule), ("$status", status), ("$username", username), ("$password", password));
    }

    public int RecordSale(string productSearch, decimal quantity, decimal cashReceived, string paymentMethod)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        var product = FindProduct(connection, transaction, productSearch);
        if (product is null)
        {
            throw new InvalidOperationException("Product not found.");
        }

        var lineTotal = product.Value.Price * quantity;
        var vatTotal = lineTotal * product.Value.Vat / 100m;
        var changeDue = paymentMethod == "Cash" ? cashReceived - lineTotal : 0m;
        if (paymentMethod == "Cash" && changeDue < 0)
        {
            throw new InvalidOperationException("Cash received is lower than sale total.");
        }

        using var saleCommand = connection.CreateCommand();
        saleCommand.Transaction = transaction;
        saleCommand.CommandText = """
            INSERT INTO Sales (SoldAt, CashierId, Total, VATTotal, CashReceived, ChangeDue, PaymentMethod, Status)
            VALUES (datetime('now'), 1, $total, $vatTotal, $cashReceived, $changeDue, $paymentMethod, 'Completed');
            SELECT last_insert_rowid();
            """;
        Add(saleCommand, "$total", lineTotal);
        Add(saleCommand, "$vatTotal", vatTotal);
        Add(saleCommand, "$cashReceived", cashReceived);
        Add(saleCommand, "$changeDue", changeDue);
        Add(saleCommand, "$paymentMethod", paymentMethod);
        var saleId = Convert.ToInt32(saleCommand.ExecuteScalar());

        using var itemCommand = connection.CreateCommand();
        itemCommand.Transaction = transaction;
        itemCommand.CommandText = """
            INSERT INTO SaleItems (SaleId, ProductId, Quantity, UnitPrice, VAT, LineTotal)
            VALUES ($saleId, $productId, $quantity, $unitPrice, $vat, $lineTotal);
            """;
        Add(itemCommand, "$saleId", saleId);
        Add(itemCommand, "$productId", product.Value.ProductId);
        Add(itemCommand, "$quantity", quantity);
        Add(itemCommand, "$unitPrice", product.Value.Price);
        Add(itemCommand, "$vat", product.Value.Vat);
        Add(itemCommand, "$lineTotal", lineTotal);
        itemCommand.ExecuteNonQuery();

        Execute(connection, transaction, """
            INSERT INTO Payments (SaleId, Method, Amount, PaidAt)
            VALUES ($saleId, $method, $amount, datetime('now'));
            """, ("$saleId", saleId), ("$method", paymentMethod), ("$amount", lineTotal));

        transaction.Commit();
        return saleId;
    }

    private void Seed(SqliteConnection connection)
    {
        if (Convert.ToInt32(Scalar(connection, "SELECT COUNT(*) FROM Products;")) > 0)
        {
            return;
        }

        Execute(connection, """
            INSERT OR IGNORE INTO Roles (RoleName) VALUES ('Admin'), ('Manager'), ('Cashier');

            INSERT OR IGNORE INTO Users (Username, PasswordHash, RoleId) VALUES
                ('admin', 'admin123', 1),
                ('manager', 'manager123', 2),
                ('cashier', 'cashier123', 3);

            INSERT OR IGNORE INTO Categories (CategoryName) VALUES
                ('Ushqime'), ('Pije'), ('Higjiene'), ('Peme dhe perime'), ('Bulmet'), ('Produkte shtepiake');

            INSERT INTO Suppliers (SupplierName, Phone, Email, Address, CompanyName) VALUES
                ('Arta Supply', '000000022', 'demo32@example.invalid', 'Prishtine', 'Arta Supply LLC'),
                ('Fresh Market', '000000032', 'demo33@example.invalid', 'Prizren', 'Fresh Market SHPK');

            INSERT INTO Staff (FirstName, LastName, Role, Phone, Email, Salary, WorkSchedule, Status, Username, PasswordHash) VALUES
                ('Demo', 'Manager', 'Admin', '000000033', 'demo34@example.invalid', 900, '08:00-16:00', 'Active', 'admin.staff', 'admin123'),
                ('Elira', 'Berisha', 'Cashier', '000000034', 'demo35@example.invalid', 450, '12:00-20:00', 'Active', 'elira', 'cashier123');

            INSERT INTO Products (Barcode, ProductName, CategoryId, PurchasePrice, SellingPrice, QuantityInStock, Unit, ExpiryDate, SupplierId, VAT, Status) VALUES
                ('390000000001', 'Coca-Cola 1.5L', 2, 0.75, 1.10, 50, 'liter', date('now', '+120 day'), 1, 18, 'Active'),
                ('390000000002', 'Qumesht 1L', 5, 0.55, 0.85, 18, 'liter', date('now', '+8 day'), 2, 8, 'Active'),
                ('390000000003', 'Buke e fresket', 1, 0.25, 0.45, 9, 'cope', date('now', '+1 day'), 2, 8, 'Active'),
                ('390000000004', 'Detergjent 2kg', 6, 2.80, 4.20, 14, 'pakete', date('now', '+365 day'), 1, 18, 'Active'),
                ('390000000005', 'Jogurt 500g', 5, 0.35, 0.65, 0, 'cope', date('now', '-2 day'), 2, 8, 'Active');
            """);
    }

    private IReadOnlyList<ProductRow> QueryProducts()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p.ProductId, p.Barcode, p.ProductName, c.CategoryName, p.PurchasePrice, p.SellingPrice,
                   p.QuantityInStock, p.Unit, p.ExpiryDate, s.SupplierName, p.VAT, p.Status
            FROM Products p
            JOIN Categories c ON c.CategoryId = p.CategoryId
            JOIN Suppliers s ON s.SupplierId = p.SupplierId
            ORDER BY p.ProductName;
            """;
        using var reader = command.ExecuteReader();
        var rows = new List<ProductRow>();
        while (reader.Read())
        {
            rows.Add(new ProductRow
            {
                ProductId = reader.GetInt32(0),
                Barcode = reader.GetString(1),
                ProductName = reader.GetString(2),
                Category = reader.GetString(3),
                PurchasePrice = reader.GetDecimal(4),
                SellingPrice = reader.GetDecimal(5),
                QuantityInStock = reader.GetDecimal(6),
                Unit = reader.GetString(7),
                ExpiryDate = reader.GetString(8),
                Supplier = reader.GetString(9),
                Vat = reader.GetDecimal(10),
                Status = reader.GetString(11)
            });
        }

        return rows;
    }

    private IReadOnlyList<CategoryRow> QueryCategories()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT CategoryId, CategoryName FROM Categories ORDER BY CategoryName;";
        using var reader = command.ExecuteReader();
        var rows = new List<CategoryRow>();
        while (reader.Read())
        {
            rows.Add(new CategoryRow { CategoryId = reader.GetInt32(0), CategoryName = reader.GetString(1) });
        }

        return rows;
    }

    private IReadOnlyList<SupplierRow> QuerySuppliers()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT SupplierId, SupplierName, Phone, Email, Address, CompanyName FROM Suppliers ORDER BY SupplierName;";
        using var reader = command.ExecuteReader();
        var rows = new List<SupplierRow>();
        while (reader.Read())
        {
            rows.Add(new SupplierRow
            {
                SupplierId = reader.GetInt32(0),
                SupplierName = reader.GetString(1),
                Phone = reader.GetString(2),
                Email = reader.GetString(3),
                Address = reader.GetString(4),
                CompanyName = reader.GetString(5)
            });
        }

        return rows;
    }

    private IReadOnlyList<StaffRow> QueryStaff()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT StaffId, FirstName || ' ' || LastName, Role, Phone, Email, Salary, WorkSchedule, Status FROM Staff ORDER BY StaffId;";
        using var reader = command.ExecuteReader();
        var rows = new List<StaffRow>();
        while (reader.Read())
        {
            rows.Add(new StaffRow
            {
                StaffId = reader.GetInt32(0),
                FullName = reader.GetString(1),
                Role = reader.GetString(2),
                Phone = reader.GetString(3),
                Email = reader.GetString(4),
                Salary = reader.GetDecimal(5),
                WorkSchedule = reader.GetString(6),
                Status = reader.GetString(7)
            });
        }

        return rows;
    }

    private IReadOnlyList<StockAlertRow> QueryStockAlerts()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ProductName,
                   CASE
                       WHEN QuantityInStock <= 0 THEN 'Out of stock'
                       WHEN date(ExpiryDate) < date('now') THEN 'Expired'
                       WHEN date(ExpiryDate) <= date('now', '+7 day') THEN 'Near expiry'
                       WHEN QuantityInStock <= 10 THEN 'Low stock'
                       ELSE 'OK'
                   END AS AlertType,
                   'Stock: ' || QuantityInStock || ' ' || Unit || ', expiry: ' || ExpiryDate AS Details
            FROM Products
            WHERE QuantityInStock <= 10 OR date(ExpiryDate) <= date('now', '+7 day')
            ORDER BY AlertType, ProductName;
            """;
        using var reader = command.ExecuteReader();
        var rows = new List<StockAlertRow>();
        while (reader.Read())
        {
            rows.Add(new StockAlertRow { ProductName = reader.GetString(0), AlertType = reader.GetString(1), Details = reader.GetString(2) });
        }

        return rows;
    }

    private IReadOnlyList<ReportRow> QueryReports()
    {
        return new List<ReportRow>
        {
            new() { ReportName = "Daily sales", Value = Money(ScalarDecimal("SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE date(SoldAt) = date('now');")), Details = "Total sales for today." },
            new() { ReportName = "Monthly sales", Value = Money(ScalarDecimal("SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE strftime('%Y-%m', SoldAt) = strftime('%Y-%m', 'now');")), Details = "Current month revenue." },
            new() { ReportName = "Profit", Value = Money(ScalarDecimal("SELECT IFNULL(SUM((si.UnitPrice - p.PurchasePrice) * si.Quantity), 0) FROM SaleItems si JOIN Products p ON p.ProductId = si.ProductId;")), Details = "Profit from completed sale items." },
            new() { ReportName = "Best seller", Value = Scalar("SELECT IFNULL((SELECT p.ProductName FROM SaleItems si JOIN Products p ON p.ProductId = si.ProductId GROUP BY p.ProductId ORDER BY SUM(si.Quantity) DESC LIMIT 1), 'No sales yet');"), Details = "Product with the highest quantity sold." },
            new() { ReportName = "Cash payments", Value = Money(ScalarDecimal("SELECT IFNULL(SUM(Amount), 0) FROM Payments WHERE Method = 'Cash';")), Details = "Cash payment total." },
            new() { ReportName = "Card payments", Value = Money(ScalarDecimal("SELECT IFNULL(SUM(Amount), 0) FROM Payments WHERE Method = 'Card';")), Details = "Card payment total." }
        };
    }

    private IReadOnlyList<SaleRow> QueryRecentSales()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT sa.SaleId, sa.SoldAt, st.FirstName || ' ' || st.LastName, sa.Total, sa.PaymentMethod
            FROM Sales sa
            JOIN Staff st ON st.StaffId = sa.CashierId
            ORDER BY sa.SaleId DESC
            LIMIT 8;
            """;
        using var reader = command.ExecuteReader();
        var rows = new List<SaleRow>();
        while (reader.Read())
        {
            rows.Add(new SaleRow
            {
                SaleId = reader.GetInt32(0),
                SoldAt = reader.GetString(1),
                Cashier = reader.GetString(2),
                Total = reader.GetDecimal(3),
                PaymentMethod = reader.GetString(4)
            });
        }

        return rows;
    }

    private (int ProductId, decimal Price, decimal Vat)? FindProduct(SqliteConnection connection, SqliteTransaction transaction, string productSearch)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT ProductId, SellingPrice, VAT
            FROM Products
            WHERE Status = 'Active' AND (Barcode = $search OR ProductName LIKE '%' || $search || '%')
            ORDER BY CASE WHEN Barcode = $search THEN 0 ELSE 1 END
            LIMIT 1;
            """;
        Add(command, "$search", productSearch);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return (reader.GetInt32(0), reader.GetDecimal(1), reader.GetDecimal(2));
    }

    private string Scalar(string sql)
    {
        using var connection = OpenConnection();
        return Convert.ToString(Scalar(connection, sql)) ?? "0";
    }

    private static object? Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private decimal ScalarDecimal(string sql)
    {
        using var connection = OpenConnection();
        return Convert.ToDecimal(Scalar(connection, sql));
    }

    private static string Money(decimal value) => value.ToString("0.00") + " EUR";

    private void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = OpenConnection();
        Execute(connection, sql, parameters);
    }

    private static void Execute(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            Add(command, parameter.Name, parameter.Value);
        }

        command.ExecuteNonQuery();
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            Add(command, parameter.Name, parameter.Value);
        }

        command.ExecuteNonQuery();
    }

    private static void Add(SqliteCommand command, string name, object value)
    {
        command.Parameters.AddWithValue(name, value);
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={_databasePath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
        return connection;
    }
}
