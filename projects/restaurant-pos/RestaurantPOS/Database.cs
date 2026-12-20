using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace RestaurantPOS;

public static class Database
{
    public static readonly string DataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
    public static readonly string BackupDirectory = Path.Combine(AppContext.BaseDirectory, "backups");
    public static readonly string DbPath = Path.Combine(DataDirectory, "restaurant.sqlite3");
    private const decimal VatRate = 0.18m;

    public static SqliteConnection Open()
    {
        Directory.CreateDirectory(DataDirectory);
        var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys=ON";
        pragma.ExecuteNonQuery();
        return connection;
    }

    public static void Initialize()
    {
        using var db = Open();
        Execute(db, Schema);
        AutoBackupIfNeeded(db);
        if (Scalar<long>(db, "SELECT COUNT(*) FROM staff") == 0)
        {
            AddStaff(db, "admin", "Administratori", "admin", "admin123");
            AddStaff(db, "manager", "Menaxheri", "manager", "manager123");
            AddStaff(db, "waiter", "Kamarieri", "waiter", "waiter123");
        }
        if (Scalar<long>(db, "SELECT COUNT(*) FROM dining_tables") == 0)
            for (var i = 1; i <= 12; i++) Execute(db, "INSERT INTO dining_tables(name,seats) VALUES($name,4)", ("$name", $"Tavolina {i}"));
        if (Scalar<long>(db, "SELECT COUNT(*) FROM categories") == 0)
            foreach (var name in new[] { "Pije", "Ushqim", "Desert", "Kafe", "Bar" }) Execute(db, "INSERT INTO categories(name) VALUES($name)", ("$name", name));
        if (Scalar<long>(db, "SELECT COUNT(*) FROM menu_items") == 0)
        {
            var categories = Rows(db, "SELECT id,name FROM categories").ToDictionary(r => Text(r, "name"), r => Convert.ToInt64(r["id"]));
            AddMenuItem(db, categories["Pije"], "Uje", 1.00m);
            AddMenuItem(db, categories["Pije"], "Coca Cola", 1.50m);
            AddMenuItem(db, categories["Kafe"], "Espresso", 1.00m);
            AddMenuItem(db, categories["Ushqim"], "Pizza Margarita", 5.00m);
            AddMenuItem(db, categories["Ushqim"], "Burger", 4.50m);
            AddMenuItem(db, categories["Desert"], "Trilece", 2.00m);
        }
        EnsureSetting(db, "restaurant_name", "Restaurant POS");
        EnsureSetting(db, "restaurant_address", "Adresa e restorantit");
        EnsureSetting(db, "restaurant_phone", "+383 xx xxx xxx");
        EnsureSetting(db, "currency", "EUR");
        EnsureSetting(db, "receipt_printer", "");
        EnsureSetting(db, "kitchen_printer", "");
        EnsureSetting(db, "bar_printer", "");
    }

    public static StaffUser? Login(string username, string password)
    {
        using var db = Open();
        var row = Rows(db, "SELECT * FROM staff WHERE username=$u AND active=1", ("$u", username)).FirstOrDefault();
        if (row is null || !VerifyPassword(password, Text(row, "password_hash"))) return null;
        var user = new StaffUser(Convert.ToInt64(row["id"]), Text(row, "username"), Text(row, "full_name"), Text(row, "role"));
        Log(db, user.Id, "login", "staff", user.Id, username);
        return user;
    }

    public static List<Dictionary<string, object?>> Rows(SqliteConnection db, string sql, params (string, object?)[] args)
    {
        using var cmd = Command(db, sql, args);
        using var reader = cmd.ExecuteReader();
        var result = new List<Dictionary<string, object?>>();
        while (reader.Read())
        {
            var row = new Dictionary<string, object?>();
            for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            result.Add(row);
        }
        return result;
    }

    public static T Scalar<T>(SqliteConnection db, string sql, params (string, object?)[] args)
    {
        using var cmd = Command(db, sql, args);
        return (T)Convert.ChangeType(cmd.ExecuteScalar()!, typeof(T));
    }

    public static long Execute(SqliteConnection db, string sql, params (string, object?)[] args)
    {
        using var cmd = Command(db, sql, args);
        cmd.ExecuteNonQuery();
        cmd.CommandText = "SELECT last_insert_rowid()";
        cmd.Parameters.Clear();
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    public static void Log(SqliteConnection db, long staffId, string action, string entity, long? entityId, string details)
    {
        Execute(db, "INSERT INTO audit_logs(staff_id,action,entity,entity_id,details,created_at) VALUES($s,$a,$e,$id,$d,$c)",
            ("$s", staffId), ("$a", action), ("$e", entity), ("$id", entityId), ("$d", details), ("$c", DateTime.Now.ToString("s")));
    }

    public static long OpenOrder(long tableId)
    {
        using var db = Open();
        if (Scalar<long>(db, "SELECT COUNT(*) FROM orders WHERE table_id=$t AND status='open'", ("$t", tableId)) > 0)
            throw new InvalidOperationException("Kjo tavoline ka porosi te hapur.");
        var id = Execute(db, "INSERT INTO orders(table_id,waiter_id,status,opened_at) VALUES($t,$w,'open',$o)",
            ("$t", tableId), ("$w", Session.CurrentUser.Id), ("$o", DateTime.Now.ToString("s")));
        Execute(db, "UPDATE dining_tables SET status='occupied' WHERE id=$id", ("$id", tableId));
        Log(db, Session.CurrentUser.Id, "open_order", "order", id, $"table={tableId}");
        return id;
    }

    public static void AddOrderItem(long orderId, long menuItemId, int quantity)
    {
        using var db = Open();
        var item = Rows(db, "SELECT * FROM menu_items WHERE id=$id AND active=1", ("$id", menuItemId)).First();
        var itemId = Execute(db, "INSERT INTO order_items(order_id,menu_item_id,name,unit_price,quantity,vat_rate) VALUES($o,$m,$n,$p,$q,$v)",
            ("$o", orderId), ("$m", menuItemId), ("$n", item["name"]), ("$p", item["price"]), ("$q", quantity), ("$v", item["vat_rate"]));
        RecalculateOrder(db, orderId, null);
        Log(db, Session.CurrentUser.Id, "add_order_item", "order_item", itemId, item["name"]?.ToString() ?? "");
    }

    public static void UpdateOrderItem(long orderId, long itemId, int quantity)
    {
        using var db = Open();
        Execute(db, "UPDATE order_items SET quantity=$q WHERE id=$id AND order_id=$o", ("$q", quantity), ("$id", itemId), ("$o", orderId));
        RecalculateOrder(db, orderId, null);
        Log(db, Session.CurrentUser.Id, "edit_order_item", "order_item", itemId, $"quantity={quantity}");
    }

    public static void DeleteOrderItem(long orderId, long itemId)
    {
        using var db = Open();
        Execute(db, "DELETE FROM order_items WHERE id=$id AND order_id=$o", ("$id", itemId), ("$o", orderId));
        RecalculateOrder(db, orderId, null);
        Log(db, Session.CurrentUser.Id, "delete_order_item", "order_item", itemId, "");
    }

    public static void SetDiscount(long orderId, decimal discount)
    {
        using var db = Open();
        RecalculateOrder(db, orderId, discount);
        Log(db, Session.CurrentUser.Id, "discount_order", "order", orderId, discount.ToString("0.00"));
    }

    public static (string InvoiceNo, decimal Change) CloseOrder(long orderId, decimal paid)
    {
        using var db = Open();
        RecalculateOrder(db, orderId, null);
        var order = Rows(db, "SELECT * FROM orders WHERE id=$id", ("$id", orderId)).First();
        var total = Convert.ToDecimal(order["total"]);
        var tableId = Convert.ToInt64(order["table_id"]);
        var change = paid - total;
        var invoiceNo = $"INV-{DateTime.Today:yyyyMMdd}-{orderId:00000}";
        Execute(db, "UPDATE orders SET status='closed',paid_amount=$p,change_amount=$c,closed_at=$d WHERE id=$id",
            ("$p", paid), ("$c", change), ("$d", DateTime.Now.ToString("s")), ("$id", orderId));
        Execute(db, "UPDATE dining_tables SET status='free' WHERE id=$id", ("$id", tableId));
        Execute(db, "INSERT OR REPLACE INTO invoices(order_id,invoice_no,snapshot,created_at) VALUES($o,$n,$s,$c)",
            ("$o", orderId), ("$n", invoiceNo), ("$s", BuildInvoiceSnapshot(db, orderId, paid, change)), ("$c", DateTime.Now.ToString("s")));
        Log(db, Session.CurrentUser.Id, "close_order", "order", orderId, $"paid={paid};change={change}");
        return (invoiceNo, change);
    }

    public static void MoveOrder(long orderId, long newTableId)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        var order = Rows(db, "SELECT * FROM orders WHERE id=$id", ("$id", orderId)).First();
        var currentTableId = Convert.ToInt64(order["table_id"]);
        // no-op if moving to same table
        if (currentTableId == newTableId)
        {
            tx.Commit();
            return;
        }
        if (Scalar<long>(db, "SELECT COUNT(*) FROM orders WHERE table_id=$t AND status='open'", ("$t", newTableId)) > 0)
            throw new InvalidOperationException("Tavolina e re ka porosi te hapur.");
        Execute(db, "UPDATE dining_tables SET status='free' WHERE id=$id", ("$id", currentTableId));
        Execute(db, "UPDATE dining_tables SET status='occupied' WHERE id=$id", ("$id", newTableId));
        Execute(db, "UPDATE orders SET table_id=$t WHERE id=$id", ("$t", newTableId), ("$id", orderId));
        Log(db, Session.CurrentUser.Id, "move_order", "order", orderId, $"to={newTableId}");
        tx.Commit();
    }

    public static void CancelOrder(long orderId)
    {
        using var db = Open();
        var order = Rows(db, "SELECT * FROM orders WHERE id=$id", ("$id", orderId)).First();
        Execute(db, "UPDATE orders SET status='cancelled',closed_at=$d WHERE id=$id", ("$d", DateTime.Now.ToString("s")), ("$id", orderId));
        Execute(db, "UPDATE dining_tables SET status='free' WHERE id=$id", ("$id", order["table_id"]));
        Log(db, Session.CurrentUser.Id, "cancel_order", "order", orderId, "");
    }

    public static string Backup()
    {
        Directory.CreateDirectory(BackupDirectory);
        var file = Path.Combine(BackupDirectory, $"backup-{DateTime.Now:yyyyMMdd-HHmmss}.sqlite3");
        File.Copy(DbPath, file, true);
        using var db = Open();
        Log(db, Session.CurrentUser.Id, "backup", "database", null, Path.GetFileName(file));
        return file;
    }

    public static void RestoreBackup(string backupFile)
    {
        if (!File.Exists(backupFile)) throw new FileNotFoundException("Backup nuk ekziston.", backupFile);
        var safetyCopy = Path.Combine(BackupDirectory, $"before-restore-{DateTime.Now:yyyyMMdd-HHmmss}.sqlite3");
        Directory.CreateDirectory(BackupDirectory);
        if (File.Exists(DbPath)) File.Copy(DbPath, safetyCopy, true);
        SqliteConnection.ClearAllPools();
        File.Copy(backupFile, DbPath, true);
    }

    public static void AutoBackupIfNeeded(SqliteConnection db)
    {
        Directory.CreateDirectory(BackupDirectory);
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var last = Rows(db, "SELECT value FROM settings WHERE key='last_auto_backup'").FirstOrDefault()?["value"]?.ToString();
        if (last == today || !File.Exists(DbPath)) return;
        var file = Path.Combine(BackupDirectory, $"auto-{DateTime.Now:yyyyMMdd-HHmmss}.sqlite3");
        File.Copy(DbPath, file, true);
        Execute(db, "INSERT OR REPLACE INTO settings(key,value) VALUES('last_auto_backup',$v)", ("$v", today));
    }

    public static void AddMenuItem(SqliteConnection db, long categoryId, string name, decimal price)
    {
        Execute(db, "INSERT INTO menu_items(category_id,name,price,vat_rate,active) VALUES($c,$n,$p,$v,1)",
            ("$c", categoryId), ("$n", name), ("$p", price), ("$v", VatRate));
    }

    public static void UpdateMenuItem(long itemId, long categoryId, string name, decimal price, decimal vatRate, bool active)
    {
        using var db = Open();
        Execute(db, "UPDATE menu_items SET category_id=$c,name=$n,price=$p,vat_rate=$v,active=$a WHERE id=$id",
            ("$c", categoryId), ("$n", name), ("$p", price), ("$v", vatRate), ("$a", active ? 1 : 0), ("$id", itemId));
        Log(db, Session.CurrentUser.Id, "edit_menu_item", "menu_item", itemId, name);
    }

    public static void DeleteMenuItem(long itemId)
    {
        using var db = Open();
        Execute(db, "UPDATE menu_items SET active=0 WHERE id=$id", ("$id", itemId));
        Log(db, Session.CurrentUser.Id, "delete_menu_item", "menu_item", itemId, "");
    }

    public static void CreateCategory(string name)
    {
        using var db = Open();
        Execute(db, "INSERT INTO categories(name) VALUES($n)", ("$n", name));
        Log(db, Session.CurrentUser.Id, "create_category", "category", null, name);
    }

    public static Dictionary<string, string> Settings()
    {
        using var db = Open();
        return Rows(db, "SELECT key,value FROM settings").ToDictionary(r => Text(r, "key"), r => Text(r, "value"));
    }

    public static void SaveSettings(Dictionary<string, string> settings)
    {
        using var db = Open();
        foreach (var item in settings)
            Execute(db, "INSERT OR REPLACE INTO settings(key,value) VALUES($k,$v)", ("$k", item.Key), ("$v", item.Value));
        Log(db, Session.CurrentUser.Id, "save_settings", "settings", null, string.Join(",", settings.Keys));
    }

    public static void CreateStaff(string username, string fullName, string role, string password)
    {
        using var db = Open();
        AddStaff(db, username, fullName, role, password);
        Log(db, Session.CurrentUser.Id, "create_staff", "staff", null, username);
    }

    public static void SetStaffActive(long staffId, bool active)
    {
        using var db = Open();
        Execute(db, "UPDATE staff SET active=$a WHERE id=$id", ("$a", active ? 1 : 0), ("$id", staffId));
        Log(db, Session.CurrentUser.Id, active ? "activate_staff" : "deactivate_staff", "staff", staffId, "");
    }

    private static void AddStaff(SqliteConnection db, string username, string fullName, string role, string password)
    {
        Execute(db, "INSERT INTO staff(username,full_name,role,password_hash,created_at) VALUES($u,$f,$r,$p,$c)",
            ("$u", username), ("$f", fullName), ("$r", role), ("$p", HashPassword(password)), ("$c", DateTime.Now.ToString("s")));
    }

    private static void EnsureSetting(SqliteConnection db, string key, string value)
    {
        Execute(db, "INSERT OR IGNORE INTO settings(key,value) VALUES($k,$v)", ("$k", key), ("$v", value));
    }

    private static string BuildInvoiceSnapshot(SqliteConnection db, long orderId, decimal paid, decimal change)
    {
        var order = Rows(db, "SELECT * FROM orders WHERE id=$id", ("$id", orderId)).First();
        var items = Rows(db, "SELECT name,unit_price,quantity,discount,ROUND((unit_price*quantity)-discount,2) total FROM order_items WHERE order_id=$id", ("$id", orderId));
        var builder = new StringBuilder();
        builder.AppendLine($"order_id={orderId}");
        builder.AppendLine($"subtotal={order["subtotal"]}");
        builder.AppendLine($"discount={order["discount"]}");
        builder.AppendLine($"vat={order["vat"]}");
        builder.AppendLine($"total={order["total"]}");
        builder.AppendLine($"paid={paid}");
        builder.AppendLine($"change={change}");
        builder.AppendLine("items:");
        foreach (var item in items)
            builder.AppendLine($"{item["quantity"]} x {item["name"]} @ {item["unit_price"]} = {item["total"]}");
        return builder.ToString();
    }

    private static void RecalculateOrder(SqliteConnection db, long orderId, decimal? discount)
    {
        var currentDiscount = Scalar<decimal>(db, "SELECT discount FROM orders WHERE id=$id", ("$id", orderId));
        var finalDiscount = Math.Max(0, discount ?? currentDiscount);
        var subtotal = Scalar<decimal>(db, "SELECT COALESCE(SUM((unit_price*quantity)-discount),0) FROM order_items WHERE order_id=$id", ("$id", orderId));
        var taxable = Math.Max(0, subtotal - finalDiscount);
        var vat = Math.Round(taxable * VatRate, 2);
        var total = Math.Round(taxable + vat, 2);
        Execute(db, "UPDATE orders SET subtotal=$s,discount=$d,vat=$v,total=$t WHERE id=$id",
            ("$s", subtotal), ("$d", finalDiscount), ("$v", vat), ("$t", total), ("$id", orderId));
    }

    private static SqliteCommand Command(SqliteConnection db, string sql, params (string, object?)[] args)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    private static string HashPassword(string password)
    {
        var salt = new byte[16];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
        byte[] hash;
        using (var pbkdf = new Rfc2898DeriveBytes(password, salt, 120_000, HashAlgorithmName.SHA256))
            hash = pbkdf.GetBytes(32);
        return $"{ToHex(salt)}${ToHex(hash)}";
    }

    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('$');
        var salt = FromHex(parts[0]);
        var expected = FromHex(parts[1]);
        byte[] actual;
        using (var pbkdf = new Rfc2898DeriveBytes(password, salt, 120_000, HashAlgorithmName.SHA256))
            actual = pbkdf.GetBytes(32);
        return FixedTimeEquals(actual, expected);
    }

    private static string ToHex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "");

    private static string Text(Dictionary<string, object?> row, string key) => row[key]?.ToString() ?? "";

    private static byte[] FromHex(string hex)
    {
        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private static bool FixedTimeEquals(byte[] left, byte[] right)
    {
        if (left.Length != right.Length) return false;
        var diff = 0;
        for (var i = 0; i < left.Length; i++) diff |= left[i] ^ right[i];
        return diff == 0;
    }

    private const string Schema = """
CREATE TABLE IF NOT EXISTS staff(id INTEGER PRIMARY KEY AUTOINCREMENT, username TEXT UNIQUE NOT NULL, full_name TEXT NOT NULL, role TEXT NOT NULL, password_hash TEXT NOT NULL, active INTEGER NOT NULL DEFAULT 1, created_at TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS dining_tables(id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT UNIQUE NOT NULL, seats INTEGER NOT NULL DEFAULT 4, status TEXT NOT NULL DEFAULT 'free');
CREATE TABLE IF NOT EXISTS categories(id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT UNIQUE NOT NULL);
CREATE TABLE IF NOT EXISTS menu_items(id INTEGER PRIMARY KEY AUTOINCREMENT, category_id INTEGER NOT NULL REFERENCES categories(id), name TEXT NOT NULL, price REAL NOT NULL, vat_rate REAL NOT NULL DEFAULT 0.18, active INTEGER NOT NULL DEFAULT 1);
CREATE TABLE IF NOT EXISTS orders(id INTEGER PRIMARY KEY AUTOINCREMENT, table_id INTEGER NOT NULL REFERENCES dining_tables(id), waiter_id INTEGER NOT NULL REFERENCES staff(id), status TEXT NOT NULL, subtotal REAL NOT NULL DEFAULT 0, discount REAL NOT NULL DEFAULT 0, vat REAL NOT NULL DEFAULT 0, total REAL NOT NULL DEFAULT 0, paid_amount REAL, change_amount REAL, opened_at TEXT NOT NULL, closed_at TEXT);
CREATE TABLE IF NOT EXISTS order_items(id INTEGER PRIMARY KEY AUTOINCREMENT, order_id INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE, menu_item_id INTEGER NOT NULL REFERENCES menu_items(id), name TEXT NOT NULL, unit_price REAL NOT NULL, quantity INTEGER NOT NULL, discount REAL NOT NULL DEFAULT 0, vat_rate REAL NOT NULL DEFAULT 0.18, note TEXT NOT NULL DEFAULT '', destination TEXT NOT NULL DEFAULT 'kitchen');
CREATE TABLE IF NOT EXISTS invoices(id INTEGER PRIMARY KEY AUTOINCREMENT, order_id INTEGER UNIQUE NOT NULL REFERENCES orders(id), invoice_no TEXT UNIQUE NOT NULL, snapshot TEXT NOT NULL, created_at TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS audit_logs(id INTEGER PRIMARY KEY AUTOINCREMENT, staff_id INTEGER REFERENCES staff(id), action TEXT NOT NULL, entity TEXT NOT NULL, entity_id INTEGER, details TEXT NOT NULL, created_at TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);
""";
}
